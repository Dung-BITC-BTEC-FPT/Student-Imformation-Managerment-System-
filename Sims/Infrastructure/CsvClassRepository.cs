using Sims.Academics;
using static Sims.Infrastructure.CsvQueries;
using static Sims.Academics.ScheduleConflictValidator;

namespace Sims.Infrastructure;

internal sealed class CsvClassRepository(CsvAcademicStore store, CsvAcademicQueries queries) : IClassRecords
{
    public IReadOnlyList<StudentClass> Classes(string? term = null, string? program = null, string? query = null)
    {
        var dates = store.Terms.Read().ToDictionary(item => item.Code, item => item.StartDate, StringComparer.OrdinalIgnoreCase);
        return store.Classes.Read().Where(item => (string.IsNullOrEmpty(term) || dates.TryGetValue(term, out var selected)
                && dates.TryGetValue(item.StartTermCode, out var start) && start <= selected)
            && (string.IsNullOrEmpty(program) || Same(item.ProgramCode, program))
            && (string.IsNullOrWhiteSpace(query) || Contains(item.Code, query.Trim()) || Contains(item.Name, query.Trim())))
            .OrderBy(item => item.Code, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public StudentClass? FindClass(Guid id) => store.Classes.Read().FirstOrDefault(item => item.Id == id);

    public IReadOnlyList<StudentClass> ClassesForStudent(string studentId)
    {
        var ids = queries.ClassIdsForStudent(studentId);
        return Classes().Where(item => ids.Contains(item.Id)).ToArray();
    }

    public StudentClass? ClassForStudent(string studentId, string term)
    {
        var ids = queries.ClassIdsForStudent(studentId, queries.RequireTerm(term));
        return ids.Count == 1 ? FindClass(ids.Single()) : null;
    }

    public IReadOnlyDictionary<string, StudentClass> ClassesForStudents(IEnumerable<string> studentIds, string term)
    {
        var ids = studentIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (ids.Count == 0) return new Dictionary<string, StudentClass>(StringComparer.OrdinalIgnoreCase);
        var groups = Classes().ToDictionary(item => item.Id);
        return queries.MembershipsFor(queries.RequireTerm(term)).Where(item => ids.Contains(item.StudentId) && groups.ContainsKey(item.ClassId))
            .GroupBy(item => item.StudentId, StringComparer.OrdinalIgnoreCase).Where(items => items.Count() == 1)
            .ToDictionary(items => items.Key, items => groups[items.Single().ClassId], StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<ClassMembership> MembershipHistory(string studentId)
    {
        var groups = Classes().ToDictionary(item => item.Id);
        var dates = store.Terms.Read().ToDictionary(item => item.Code, item => item.StartDate, StringComparer.OrdinalIgnoreCase);
        return queries.ReadMemberships().Where(item => Same(item.StudentId, studentId) && groups.ContainsKey(item.ClassId))
            .OrderByDescending(item => dates.GetValueOrDefault(item.StartTermCode))
            .Select(item => new ClassMembership(groups[item.ClassId], item.StartTermCode, item.EndTermCodeExclusive)).ToArray();
    }

    public int ClassSize(Guid id) => CurrentMemberships().Count(item => item.ClassId == id);

    public IReadOnlyDictionary<Guid, int> ClassSizes(IReadOnlySet<Guid> classIds, string? term = null) =>
        (string.IsNullOrEmpty(term) ? CurrentMemberships() : queries.MembershipsFor(queries.RequireTerm(term)))
            .Where(item => classIds.Contains(item.ClassId)).GroupBy(item => item.ClassId)
            .ToDictionary(group => group.Key, group => group.Count());

    public IReadOnlySet<string> StudentsInClasses(IReadOnlySet<Guid> classIds, string? term = null) =>
        (string.IsNullOrEmpty(term) ? CurrentMemberships() : queries.MembershipsFor(queries.RequireTerm(term))).Where(item => classIds.Contains(item.ClassId))
            .Select(item => item.StudentId).ToHashSet(StringComparer.OrdinalIgnoreCase);

    public Page<Student> ClassRoster(Guid id, int page, string? query = null, string? term = null)
    {
        var memberships = string.IsNullOrEmpty(term) ? CurrentMemberships() : queries.MembershipsFor(queries.RequireTerm(term));
        var ids = memberships.Where(item => item.ClassId == id).Select(item => item.StudentId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Paginate(queries.SearchStudents(query).Where(item => ids.Contains(item.Id)), page);
    }

    public Page<Student> EligibleStudents(string program, string term, string? query, int page)
    {
        var termDate = queries.RequireTerm(term);
        var dates = store.Terms.Read().ToDictionary(item => item.Code, item => item.StartDate, StringComparer.OrdinalIgnoreCase);
        var unavailable = queries.ReadMemberships().Where(item => item.EndTermCodeExclusive.Length == 0
            || dates.GetValueOrDefault(item.EndTermCodeExclusive) > termDate.StartDate).Select(item => item.StudentId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Paginate(queries.SearchStudents(query).Where(item => item.IsActive && Same(item.ProgramCode, program)
            && !unavailable.Contains(item.Id)), page);
    }

    public void SaveClass(StudentClass record, bool editing, IReadOnlyList<string> studentIds)
    {
        using var writeLock = store.Writes.Acquire();
        CsvClassJournal.Recover(store);
        var current = FindClass(record.Id);
        if (editing != (current is not null) || record.Id == Guid.Empty)
            throw new AcademicRuleException("The class is no longer available for this operation.");
        if (string.IsNullOrWhiteSpace(record.Code) || string.IsNullOrWhiteSpace(record.Name))
            throw new AcademicRuleException("Enter a class code and name.");
        var term = queries.RequireTerm(record.TermCode);
        var program = store.Programs.Read().FirstOrDefault(item => Same(item.Code, record.ProgramCode));
        var changesContext = current is null || !Same(current.ProgramCode, record.ProgramCode) || !Same(current.TermCode, record.TermCode);
        if (program is null || changesContext && !program.IsActive)
            throw new AcademicRuleException("Choose an active academic program.");
        if (current is not null && changesContext && (store.ClassEnrollments.Read().Any(item => item.ClassId == record.Id)
            || store.Sections.Read().Any(item => item.ClassId == record.Id)))
            throw new AcademicRuleException("The program or term cannot change after students or sections are linked.");
        if ((current is null || !Same(current.Code, record.Code))
            && store.Classes.Read().Any(item => item.Id != record.Id && Same(item.Code, record.Code)))
            throw new AcademicRuleException("This class code already exists.");
        record = record with { ProgramCode = program.Code, TermCode = term.Code, Status = current?.Status ?? ClassStatus.Active };
        if (editing)
        {
            if (studentIds.Count > 0)
                throw new AcademicRuleException("Add students from the class roster.");
            store.Classes.Replace(store.Classes.Read().Select(item => item.Id == record.Id ? record : item));
            return;
        }

        var roster = ValidateClassStudents(record, studentIds);
        if (roster.Length == 0)
        {
            store.Classes.Replace(store.Classes.Read().Append(record));
            return;
        }

        using (var journal = new FileStream(CsvClassJournal.PathFor(store), FileMode.CreateNew, FileAccess.Write))
        {
            journal.Write(record.Id.ToByteArray());
            journal.Flush(flushToDisk: true);
        }
        try
        {
            store.ClassEnrollments.Replace(queries.ReadMemberships().Concat(roster));
            store.Classes.Replace(store.Classes.Read().Append(record));
        }
        finally { CsvClassJournal.Recover(store); }
    }

    public void AddClassStudents(Guid id, IReadOnlyList<string> studentIds, string? term = null)
    {
        using var writeLock = store.Writes.Acquire();
        CsvClassJournal.Recover(store);
        var added = ValidateClassStudents(queries.RequireClass(id), studentIds, term);
        if (added.Length == 0)
            throw new AcademicRuleException("Select at least one student.");
        store.ClassEnrollments.Replace(queries.ReadMemberships().Concat(added));
    }

    private ClassEnrollment[] ValidateClassStudents(StudentClass group, IReadOnlyList<string> studentIds, string? effectiveTerm = null)
    {
        if (group.Status == ClassStatus.Completed)
            throw new AcademicRuleException("A completed class cannot accept new students.");
        var ids = studentIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (ids.Count != studentIds.Count)
            throw new AcademicRuleException("A student was selected more than once.");
        if (ids.Count == 0)
            return [];
        var selected = store.Students.Read().Where(item => ids.Contains(item.Id)).ToArray();
        if (selected.Length != ids.Count || selected.Any(item => !item.IsActive || !Same(item.ProgramCode, group.ProgramCode)))
            throw new AcademicRuleException("Choose active students from the class's program.");

        var term = queries.RequireTerm(string.IsNullOrEmpty(effectiveTerm) ? group.StartTermCode : effectiveTerm);
        if (term.StartDate < queries.RequireTerm(group.StartTermCode).StartDate)
            throw new AcademicRuleException("Membership cannot start before the class starts.");
        var dates = store.Terms.Read().ToDictionary(item => item.Code, item => item.StartDate, StringComparer.OrdinalIgnoreCase);
        var memberships = queries.ReadMemberships().Where(item => ids.Contains(item.StudentId)
            && (item.EndTermCodeExclusive.Length == 0 || dates.GetValueOrDefault(item.EndTermCodeExclusive) > term.StartDate))
            .Select(item => item.ClassId).ToHashSet();
        if (memberships.Count > 0)
            throw new AcademicRuleException("A selected student already belongs to a class during this membership period. Use Transfer Student.");
        CheckMembershipSchedule(group.Id, term, ids);
        return selected.Select(item => new ClassEnrollment(group.Id, item.Id, term.Code)).ToArray();
    }

    public void RemoveClassStudent(Guid id, string studentId)
    {
        using var writeLock = store.Writes.Acquire();
        queries.RequireClass(id);
        bool Matches(ClassEnrollment item) => item.ClassId == id && Same(item.StudentId, studentId) && item.EndTermCodeExclusive.Length == 0;
        var memberships = queries.ReadMemberships();
        if (!memberships.Any(Matches))
            throw new AcademicRuleException("The student is not enrolled in this class.");
        var sectionIds = SectionsForClass(id).Select(item => item.Id).ToHashSet();
        if (store.Results.Read().Any(item => sectionIds.Contains(item.SectionId) && Same(item.StudentId, studentId)))
            throw new AcademicRuleException("The student's academic result must be preserved.");
        if (HasSubmission(sectionIds, studentId))
            throw new AcademicRuleException("This student has submissions. Transfer the student at a later semester to preserve history.");
        if (HasAttendance(sectionIds, studentId))
            throw new AcademicRuleException("This student has attendance history. Transfer the student at a later semester to preserve it.");
        store.ClassEnrollments.Replace(memberships.Where(item => !Matches(item)));
    }

    public void TransferStudent(Guid sourceClass, Guid destinationClass, string studentId, string effectiveTerm)
    {
        using var gate = store.Writes.Acquire();
        var source = queries.RequireClass(sourceClass);
        var destination = queries.RequireClass(destinationClass);
        var term = queries.RequireTerm(effectiveTerm);
        if (source.Id == destination.Id || destination.Status == ClassStatus.Completed
            || !Same(source.ProgramCode, destination.ProgramCode) || queries.RequireTerm(destination.StartTermCode).StartDate > term.StartDate
            || !store.Students.Read().Any(item => Same(item.Id, studentId) && item.IsActive))
            throw new AcademicRuleException("Choose an active destination class in the same program for this semester.");
        var memberships = queries.ReadMemberships();
        var current = memberships.SingleOrDefault(item => item.ClassId == sourceClass
            && Same(item.StudentId, studentId) && item.EndTermCodeExclusive.Length == 0);
        if (current is null || queries.RequireTerm(current.StartTermCode).StartDate >= term.StartDate)
            throw new AcademicRuleException("Choose an effective semester after the student's current enrollment began.");
        if (memberships.Any(item => item != current && Same(item.StudentId, studentId)
            && (item.EndTermCodeExclusive.Length == 0 || queries.RequireTerm(item.EndTermCodeExclusive).StartDate > term.StartDate)))
            throw new AcademicRuleException("The transfer would overlap another class membership.");
        var terms = store.Terms.Read().ToDictionary(item => item.Code, item => item.StartDate, StringComparer.OrdinalIgnoreCase);
        var remaining = queries.ReadSections().Where(item => item.ClassId == sourceClass && terms[item.TermCode] >= term.StartDate)
            .Select(item => item.Id).ToHashSet();
        if (store.Results.Read().Any(item => remaining.Contains(item.SectionId) && Same(item.StudentId, studentId))
            || HasSubmission(remaining, studentId) || HasAttendance(remaining, studentId))
            throw new AcademicRuleException("Choose a later semester to preserve the student's existing results, submissions, and attendance in the correct class.");
        CheckMembershipSchedule(destination.Id, term, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { studentId });
        store.ClassEnrollments.Replace(memberships.Select(item => item == current ? item with { EndTermCodeExclusive = term.Code } : item)
            .Append(new(destinationClass, current.StudentId, term.Code)));
    }

    public void CompleteClass(Guid id)
    {
        using var gate = store.Writes.Acquire();
        queries.RequireClass(id);
        store.Classes.Replace(store.Classes.Read().Select(item => item.Id == id ? item with { Status = ClassStatus.Completed } : item));
    }

    private bool HasSubmission(IReadOnlySet<Guid> sectionIds, string studentId)
    {
        var assignments = store.Assessments.Assignments.Read().Where(item => sectionIds.Contains(item.SectionId)).Select(item => item.Id).ToHashSet();
        return store.Assessments.Submissions.Read().Any(item => assignments.Contains(item.AssignmentId) && Same(item.StudentId, studentId));
    }

    private bool HasAttendance(IReadOnlySet<Guid> sectionIds, string studentId)
    {
        var meetings = store.Meetings.Read().Where(item => sectionIds.Contains(item.SectionId)).Select(item => item.Id).ToHashSet();
        return meetings.Count > 0 && store.Attendance.Read().Any(item => meetings.Contains(item.MeetingId) && Same(item.StudentId, studentId));
    }

    private void CheckMembershipSchedule(Guid classId, Term term, IReadOnlySet<string> students)
    {
        var history = queries.ReadMemberships().Where(item => item.ClassId != classId && students.Contains(item.StudentId))
            .Select(item => item.ClassId).ToHashSet();
        if (history.Count == 0) return;
        var sections = queries.ReadSections().ToArray();
        var calendar = queries.OverlappingMeetings(term, sections);
        var sameClass = calendar.Where(item => item.Section.ClassId == classId && Same(item.Section.TermCode, term.Code));
        var others = calendar.Where(item => history.Contains(item.Section.ClassId) && !Same(item.Section.TermCode, term.Code)).ToArray();
        if (sameClass.Any(item => others.Any(other => queries.RosterIds(other.Section).Any(students.Contains)
            && Overlaps(item.Term, item.Meeting, other.Term, other.Meeting))))
            throw new AcademicRuleException("This class conflicts with the student's timetable in an overlapping semester.");
    }

    private IEnumerable<ClassEnrollment> CurrentMemberships() => queries.ReadMemberships().Where(item => item.EndTermCodeExclusive.Length == 0);

    public void DeleteClass(Guid id)
    {
        using var writeLock = store.Writes.Acquire();
        queries.RequireClass(id);
        if (store.ClassEnrollments.Read().Any(item => item.ClassId == id) || store.Sections.Read().Any(item => item.ClassId == id))
            throw new AcademicRuleException("Remove the class's student enrollments and sections before deleting it.");
        store.Classes.Replace(store.Classes.Read().Where(item => item.Id != id));
    }

    private IEnumerable<Section> SectionsForClass(Guid id) => store.Sections.Read().Where(item => item.ClassId == id);
}
