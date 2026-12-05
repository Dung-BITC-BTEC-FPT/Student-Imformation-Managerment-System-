using Sims.Academics;
using static Sims.Infrastructure.CsvQueries;
using static Sims.Academics.ScheduleConflictValidator;

namespace Sims.Infrastructure;

internal sealed class CsvSectionRepository(CsvAcademicStore store, CsvAcademicQueries queries, IClassRecords classRecords, IAcademicRecords academics) : ISectionRecords
{
    public int CountSections() => store.Sections.Read().Count();

    public bool HasFacultySections(string facultyId) => store.Sections.Read().Any(section => section.FacultyId == facultyId);

    public Section? FindSection(Guid id) => queries.ReadSections().FirstOrDefault(section => section.Id == id);

    public Page<SectionEntry> SectionsFor(Term term, int page, string? facultyId = null, string? studentId = null, Guid? classId = null, string? query = null)
    {
        var ids = studentId is null ? null : queries.ClassIdsForStudent(studentId, term);
        var text = query?.Trim() ?? "";
        var matchingCourses = text.Length == 0 ? null : store.Courses.Read().Where(item => Contains(item.Title, text))
            .Select(item => item.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var result = Paginate(queries.ReadSections().Where(section => Same(section.TermCode, term.Code)
            && (facultyId is null || facultyId == section.FacultyId) && (ids is null || ids.Contains(section.ClassId))
            && (classId is null || classId == section.ClassId) && (matchingCourses is null
                || Contains(section.Code, text) || Contains(section.CourseCode, text) || matchingCourses.Contains(section.CourseCode))), page);
        return new(queries.WithCourseNames(result.Items), result.Number, result.HasNext);
    }

    public void AddSection(Section section) => AddSections(section.ClassId, [section]);

    public void AddSections(Guid classId, IReadOnlyList<Section> items)
    {
        using var writeLock = store.Writes.Acquire();
        var group = queries.RequireClass(classId);
        var firstTerm = queries.RequireTerm(group.StartTermCode);
        queries.EnsureProgram(group.ProgramCode, requireActive: true);
        if (group.Status == ClassStatus.Completed)
            throw new AcademicRuleException("A completed class cannot receive new teaching assignments.");
        if (items.Count == 0)
            throw new AcademicRuleException("Select at least one course and faculty member.");
        var existing = queries.ReadSections().ToArray();
        var codes = existing.Select(row => (Normalize(row.TermCode), Normalize(row.Code))).ToHashSet();
        var courseCodes = existing.Where(row => row.ClassId == classId)
            .Select(row => (Normalize(row.TermCode), Normalize(row.CourseCode))).ToHashSet();
        var ids = existing.Select(row => row.Id).ToHashSet();
        var added = new List<Section>();
        foreach (var item in items)
        {
            var course = academics.FindCourse(item.CourseCode);
            var term = queries.RequireTerm(string.IsNullOrEmpty(item.TermCode) ? group.StartTermCode : item.TermCode);
            if (term.StartDate < firstTerm.StartDate)
                throw new AcademicRuleException("Teaching cannot be assigned before the class starts.");
            if (item.ClassId != classId || course is null || !course.IsActive || !Same(course.ProgramCode, group.ProgramCode)
                || string.IsNullOrWhiteSpace(item.FacultyId))
                throw new AcademicRuleException("Choose open courses in the class's program and a faculty member for each course.");
            if (!courseCodes.Add((Normalize(term.Code), Normalize(course.Code))))
                throw new AcademicRuleException("This subject already has a section in this class and semester.");
            if (item.Id == Guid.Empty || !ids.Add(item.Id) || !codes.Add((Normalize(term.Code), Normalize(item.Code))))
                throw new AcademicRuleException("This section code already exists in the selected term.");
            added.Add(item with { TermCode = term.Code, CourseCode = course.Code });
        }
        store.Sections.Replace(existing.Concat(added));
    }

    public void SetSectionFaculty(Guid id, string facultyId)
    {
        using var writeLock = store.Writes.Acquire();
        var section = queries.RequireSection(id);
        if (section.FacultyId == facultyId)
            return;

        var candidate = section with { FacultyId = facultyId };
        var term = queries.RequireTerm(section.TermCode);
        var facultySections = queries.ReadSections().Where(other =>
            other.Id != section.Id && other.FacultyId == facultyId).ToArray();
        var calendar = queries.OverlappingMeetings(term, facultySections);
        foreach (var meeting in store.Meetings.Read().Where(item => item.SectionId == id))
        {
            if (calendar.Any(item => Overlaps(term, meeting, item.Term, item.Meeting)))
                throw new AcademicRuleException("The faculty member is already teaching at this time.");
        }

        store.Sections.Replace(store.Sections.Read().Select(other => other.Id == id ? candidate : other));
    }

    public void RenameSection(Guid id, string code)
    {
        using var writeLock = store.Writes.Acquire();
        var section = queries.RequireSection(id);
        if (queries.ReadSections().Any(item => item.Id != id && Same(item.TermCode, section.TermCode) && Same(item.Code, code)))
            throw new AcademicRuleException("This section code already exists in the selected term.");
        store.Sections.Replace(store.Sections.Read().Select(item => item.Id == id ? item with { Code = code } : item));
    }

    public Page<Student> SectionRoster(Guid sectionId, int page)
    {
        var section = FindSection(sectionId);
        return section is null ? new([], Math.Max(1, page), false) : classRecords.ClassRoster(section.ClassId, page, term: section.TermCode);
    }

    public bool IsEnrolled(Guid sectionId, string studentId) => FindSection(sectionId) is { } section
        && queries.RosterIds(section).Contains(studentId, StringComparer.OrdinalIgnoreCase);

    public (int Sections, int Students) TeachingSummary(string facultyId)
    {
        var sectionsForFaculty = queries.ReadSections().Where(section => section.FacultyId == facultyId).ToArray();
        var count = sectionsForFaculty.SelectMany(queries.RosterIds).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        return (sectionsForFaculty.Length, count);
    }

    public IReadOnlyList<Section> ClassSections(Guid id) => queries.ReadSections().Where(item => item.ClassId == id).ToArray();

    public IReadOnlyList<Section> SectionsForClasses(IReadOnlySet<Guid> classIds) =>
        classIds.Count == 0 ? [] : queries.ReadSections().Where(item => classIds.Contains(item.ClassId)).ToArray();

    public IReadOnlyList<StudentClass> FacultyClasses(string facultyId, string? term = null)
    {
        var ids = queries.ReadSections().Where(item => item.FacultyId == facultyId && (term is null || Same(item.TermCode, term)))
            .Select(item => item.ClassId).ToHashSet();
        return classRecords.Classes(term).Where(item => ids.Contains(item.Id)).ToArray();
    }

    public IReadOnlyList<(string FacultyId, Guid ClassId, string ProgramCode)> FacultyAssignments(IReadOnlySet<string> facultyIds)
    {
        if (facultyIds.Count == 0)
            return [];
        var assignments = store.Sections.Read().Where(item => facultyIds.Contains(item.FacultyId)).ToArray();
        if (assignments.Length == 0)
            return [];

        var programByClass = store.Classes.Read().ToDictionary(item => item.Id, item => item.ProgramCode);
        return assignments.Select(item => (item.FacultyId, item.ClassId,
            programByClass.TryGetValue(item.ClassId, out var program) ? program
                : throw new InvalidDataException($"sections.csv: section {item.Id} references missing class {item.ClassId}."))).ToArray();
    }

    public Page<Student> FacultyStudents(string facultyId, Guid? classId, Guid? sectionId, string? query, int page,
        IReadOnlySet<Guid>? termClasses = null, string? term = null)
    {
        var assigned = queries.ReadSections().Where(item => item.FacultyId == facultyId && (classId is null || item.ClassId == classId)
            && (sectionId is null || item.Id == sectionId) && (termClasses is null || termClasses.Contains(item.ClassId))
            && (term is null || Same(item.TermCode, term)))
            .ToArray();
        var students = assigned.SelectMany(queries.RosterIds)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Paginate(queries.SearchStudents(query).Where(item => students.Contains(item.Id)), page);
    }

    public bool CanTeachStudent(string facultyId, string studentId)
    {
        return queries.ReadSections().Where(item => item.FacultyId == facultyId)
            .Any(item => queries.RosterIds(item).Contains(studentId, StringComparer.OrdinalIgnoreCase));
    }

    public Page<SectionEntry> CoursesForStudent(string studentId, int page)
    {
        var found = Paginate(queries.ReadSections().Where(item => queries.RosterIds(item).Contains(studentId, StringComparer.OrdinalIgnoreCase)), page);
        return new(queries.WithCourseNames(found.Items), found.Number, found.HasNext);
    }

    public void DeleteSection(Guid id)
    {
        using var writeLock = store.Writes.Acquire();
        queries.RequireSection(id);
        if (store.Results.Read().Any(item => item.SectionId == id))
            throw new AcademicRuleException("This class section has academic results and cannot be deleted.");
        if (store.Assessments.Assignments.Read().Any(item => item.SectionId == id))
            throw new AcademicRuleException("This teaching assignment has coursework and cannot be deleted.");
        if (store.Meetings.Read().Any(item => item.SectionId == id))
            throw new AcademicRuleException("Remove this section's weekly meetings before deleting it.");

        store.Sections.Replace(store.Sections.Read().Where(item => item.Id != id));
    }
}
