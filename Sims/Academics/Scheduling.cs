namespace Sims.Academics;

public enum SemesterSeason { Spring = 1, Summer, Fall }
public enum ClassStatus { Active, Completed }
public sealed record Term(string Code, string Name, DateOnly StartDate, DateOnly EndDate,
    int? AcademicYear = null, SemesterSeason? Season = null, DateOnly? TeachingEndDate = null)
{
    public DateOnly LastTeachingDate => TeachingEndDate ?? EndDate;
    public string Status(DateOnly date) => date < StartDate ? "Upcoming" : date <= LastTeachingDate ? "Teaching"
        : date <= EndDate ? "Semester Break" : "Completed";
}
public sealed record StudentClass(Guid Id, string Code, string Name, string ProgramCode, string TermCode, ClassStatus Status = ClassStatus.Active)
{
    public string StartTermCode => TermCode;
}
public sealed record ClassEnrollment(Guid ClassId, string StudentId, string StartTermCode = "", string EndTermCodeExclusive = "");
public sealed record ClassMembership(StudentClass Class, string StartTermCode, string EndTermCodeExclusive);
public sealed record Section(Guid Id, string Code, string TermCode, string CourseCode, string FacultyId, Guid ClassId = default,
    string ClassCode = "");
public sealed record ClassMeeting(Guid Id, Guid SectionId, DayOfWeek Day, TimeOnly Start, TimeOnly End, string Room);
public sealed record SectionEnrollment(Guid SectionId, string StudentId);
public sealed record SectionEntry(Section Section, string CourseName);
public sealed record TimetableEntry(SectionEntry Section, ClassMeeting Meeting);

public interface IClassRecords
{
    IReadOnlyList<StudentClass> Classes(string? term = null, string? program = null, string? query = null);
    StudentClass? FindClass(Guid id);
    IReadOnlyList<StudentClass> ClassesForStudent(string studentId);
    StudentClass? ClassForStudent(string studentId, string term);
    IReadOnlyDictionary<string, StudentClass> ClassesForStudents(IEnumerable<string> studentIds, string term);
    IReadOnlyList<ClassMembership> MembershipHistory(string studentId);
    int ClassSize(Guid id);
    IReadOnlyDictionary<Guid, int> ClassSizes(IReadOnlySet<Guid> classIds, string? term = null);
    IReadOnlySet<string> StudentsInClasses(IReadOnlySet<Guid> classIds, string? term = null);
    Page<Student> ClassRoster(Guid id, int page, string? query = null, string? term = null);
    Page<Student> EligibleStudents(string program, string term, string? query, int page);
    void SaveClass(StudentClass record, bool editing, IReadOnlyList<string> studentIds);
    void AddClassStudents(Guid id, IReadOnlyList<string> studentIds, string? term = null);
    void RemoveClassStudent(Guid id, string studentId);
    void TransferStudent(Guid sourceClass, Guid destinationClass, string studentId, string effectiveTerm);
    void CompleteClass(Guid id);
    void DeleteClass(Guid id);
}

public interface ITermRecords
{
    IReadOnlyList<Term> Terms();
    Term? FindTerm(string code);
    void AddTerm(Term term);
    void UpdateTerm(Term term);
    void DeleteTerm(string code);
}

public interface ISectionRecords
{
    int CountSections();
    Section? FindSection(Guid id);
    bool HasFacultySections(string facultyId);
    Page<SectionEntry> SectionsFor(Term term, int page, string? facultyId = null, string? studentId = null, Guid? classId = null, string? query = null);
    void AddSection(Section section);
    void SetSectionFaculty(Guid id, string facultyId);
    void RenameSection(Guid id, string code);
    void DeleteSection(Guid id);
    Page<Student> SectionRoster(Guid sectionId, int page);
    bool IsEnrolled(Guid sectionId, string studentId);
    (int Sections, int Students) TeachingSummary(string facultyId);
    IReadOnlyList<Section> ClassSections(Guid id);
    IReadOnlyList<Section> SectionsForClasses(IReadOnlySet<Guid> classIds);
    IReadOnlyList<StudentClass> FacultyClasses(string facultyId, string? term = null);
    IReadOnlyList<(string FacultyId, Guid ClassId, string ProgramCode)> FacultyAssignments(IReadOnlySet<string> facultyIds);
    Page<Student> FacultyStudents(string facultyId, Guid? classId, Guid? sectionId, string? query, int page,
        IReadOnlySet<Guid>? termClasses = null, string? term = null);
    bool CanTeachStudent(string facultyId, string studentId);
    void AddSections(Guid classId, IReadOnlyList<Section> items);
    Page<SectionEntry> CoursesForStudent(string studentId, int page);
}

public interface IScheduleRecords
{
    IReadOnlyList<ClassMeeting> MeetingsFor(Guid sectionId);
    IReadOnlyList<ClassMeeting> MeetingsForSections(IReadOnlySet<Guid> sectionIds);
    void SaveMeeting(ClassMeeting meeting, bool editing = false);
    void RemoveMeeting(Guid sectionId, Guid meetingId);
    IReadOnlyList<TimetableEntry> Timetable(Term term, string? studentId = null, string? facultyId = null);
}
