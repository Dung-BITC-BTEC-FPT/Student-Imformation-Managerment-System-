using Sims.Academics;
using static Sims.Infrastructure.CsvQueries;

namespace Sims.Infrastructure;

internal sealed class CsvAcademicQueries(CsvAcademicStore store)
{
    internal IEnumerable<Student> SearchStudents(string? query)
    {
        var value = query?.Trim() ?? "";
        return store.Students.Read().Where(student => Contains(student.Id, value) || Contains(student.Name, value) || Contains(student.Email, value));
    }

    internal IEnumerable<Section> ReadSections()
    {
        var byId = store.Classes.Read().ToDictionary(item => item.Id);
        return store.Sections.Read().Select(section =>
        {
            if (!byId.TryGetValue(section.ClassId, out var group))
                throw new InvalidDataException($"sections.csv: section {section.Id} references missing class {section.ClassId}.");
            return section with { TermCode = section.TermCode.Length == 0 ? group.StartTermCode : section.TermCode, ClassCode = group.Code };
        });
    }

    internal SectionEntry[] WithCourseNames(IReadOnlyCollection<Section> selected)
    {
        if (selected.Count == 0)
            return [];

        var codes = selected.Select(section => section.CourseCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var names = store.Courses.Read().Where(course => codes.Contains(course.Code))
            .ToDictionary(course => course.Code, course => course.Title, StringComparer.OrdinalIgnoreCase);
        return selected.Select(section => new SectionEntry(section,
            names.TryGetValue(section.CourseCode, out var name) ? name
                : throw new InvalidDataException($"sections.csv: section {section.Id} references missing course {section.CourseCode}."))).ToArray();
    }

    internal StudentClass RequireClass(Guid id) => store.Classes.Read().FirstOrDefault(item => item.Id == id) ?? throw new AcademicRuleException("The class was not found.");

    internal Term RequireTerm(string code) => store.Terms.Read().FirstOrDefault(item => Same(item.Code, code)) ?? throw new AcademicRuleException("The term was not found.");

    internal Section RequireSection(Guid id) => ReadSections().FirstOrDefault(item => item.Id == id) ?? throw new AcademicRuleException("The section was not found.");

    internal IEnumerable<string> RosterIds(Section section) => MembershipsFor(RequireTerm(section.TermCode))
        .Where(item => item.ClassId == section.ClassId).Select(item => item.StudentId);

    internal IEnumerable<ClassEnrollment> MembershipsFor(Term term)
    {
        var byCode = store.Terms.Read().ToDictionary(item => item.Code, StringComparer.OrdinalIgnoreCase);
        return ReadMemberships().Where(item => ActiveInTerm(item, term, byCode));
    }

    internal IReadOnlyDictionary<string, HashSet<Guid>> ClassIdsForStudentByTerm(string studentId)
    {
        var terms = store.Terms.Read().ToDictionary(item => item.Code, StringComparer.OrdinalIgnoreCase);
        var memberships = ReadMemberships().Where(item => Same(item.StudentId, studentId)).ToArray();
        return terms.Values.ToDictionary(term => term.Code,
            term => memberships.Where(item => ActiveInTerm(item, term, terms)).Select(item => item.ClassId).ToHashSet(),
            StringComparer.OrdinalIgnoreCase);
    }

    internal IReadOnlySet<string> RosterIdsForSections(IEnumerable<Section> sections)
    {
        var termClasses = sections.ToLookup(item => item.TermCode, item => item.ClassId, StringComparer.OrdinalIgnoreCase);
        var students = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (termClasses.Count == 0)
            return students;

        var terms = store.Terms.Read().ToDictionary(item => item.Code, StringComparer.OrdinalIgnoreCase);
        var memberships = ReadMemberships().ToLookup(item => item.ClassId);
        foreach (var classes in termClasses)
        {
            if (!terms.TryGetValue(classes.Key, out var term))
                throw new AcademicRuleException("The term was not found.");
            foreach (var member in classes.Distinct().SelectMany(classId => memberships[classId]))
            {
                if (ActiveInTerm(member, term, terms))
                    students.Add(member.StudentId);
            }
        }
        return students;
    }

    internal ClassEnrollment[] ReadMemberships()
    {
        var raw = store.ClassEnrollments.Read().ToArray();
        if (raw.All(item => item.StartTermCode.Length != 0))
            return raw;

        var groups = store.Classes.Read().ToDictionary(item => item.Id);
        var dates = store.Terms.Read().ToDictionary(item => item.Code, item => item.StartDate, StringComparer.OrdinalIgnoreCase);
        var rows = raw.Select(item => item.StartTermCode.Length == 0 && groups.TryGetValue(item.ClassId, out var group)
            ? item with { StartTermCode = group.StartTermCode } : item).ToArray();
        var byStudent = rows.ToLookup(item => item.StudentId, StringComparer.OrdinalIgnoreCase);
        return rows.Select((item, index) =>
        {
            if (raw[index].StartTermCode.Length != 0 || !dates.TryGetValue(item.StartTermCode, out var start)) return item;
            var next = byStudent[item.StudentId].Where(other => other.ClassId != item.ClassId
                && dates.TryGetValue(other.StartTermCode, out var nextStart) && nextStart > start)
                .OrderBy(other => dates[other.StartTermCode]).FirstOrDefault();
            return next is null ? item : item with { EndTermCodeExclusive = next.StartTermCode };
        }).ToArray();
    }

    internal SectionMeeting[] OverlappingMeetings(
        Term term, IEnumerable<Section> matchingSections)
    {
        var matchingTerms = store.Terms.Read().Where(other => other.StartDate <= term.LastTeachingDate && term.StartDate <= other.LastTeachingDate)
            .ToDictionary(other => other.Code, StringComparer.OrdinalIgnoreCase);
        var byId = matchingSections.Where(section => matchingTerms.ContainsKey(section.TermCode))
            .ToDictionary(section => section.Id);
        return store.Meetings.Read().Where(meeting => byId.ContainsKey(meeting.SectionId))
            .Select(meeting => new SectionMeeting(matchingTerms[byId[meeting.SectionId].TermCode], byId[meeting.SectionId], meeting)).ToArray();
    }

    internal bool HasSharedStudents(Section section, IEnumerable<Section> otherSections)
    {
        var others = otherSections.DistinctBy(item => (item.ClassId, item.TermCode)).ToArray();
        if (others.Length == 0) return false;
        var roster = RosterIds(section).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return roster.Count != 0 && others.Any(other => RosterIds(other).Any(roster.Contains));
    }

    internal void EnsureProgram(string code, bool requireActive)
    {
        var program = store.Programs.Read().FirstOrDefault(item => Same(item.Code, code));
        if (program is null || (requireActive && !program.IsActive))
            throw new AcademicRuleException(requireActive ? "Choose an active academic program." : "Invalid academic program.");
    }

    internal HashSet<Guid> ClassIdsForStudent(string studentId, Term? term = null) => (term is null ? ReadMemberships() : MembershipsFor(term))
        .Where(item => Same(item.StudentId, studentId)).Select(item => item.ClassId).ToHashSet();

    private static bool ActiveInTerm(ClassEnrollment membership, Term term, IReadOnlyDictionary<string, Term> terms) =>
        terms.TryGetValue(membership.StartTermCode, out var start) && start.StartDate <= term.StartDate
        && (membership.EndTermCodeExclusive.Length == 0
            || terms.TryGetValue(membership.EndTermCodeExclusive, out var end) && term.StartDate < end.StartDate);
}
