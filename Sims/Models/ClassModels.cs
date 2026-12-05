using System.ComponentModel.DataAnnotations;
using Sims.Academics;

namespace Sims.Models;

public sealed class ClassInput
{
    [Required, RegularExpression("[A-Za-z0-9_-]{2,24}")]
    [Display(Name = "Class code")]
    public string Code { get; set; } = "";
    [Required, StringLength(100), Display(Name = "Class name")]
    public string Name { get; set; } = "";
    [Required, Display(Name = "Academic program")]
    public string ProgramCode { get; set; } = "";
    [Required, Display(Name = "Starting semester")]
    public string TermCode { get; set; } = "";
    public string[] StudentIds { get; set; } = [];
}

public sealed record ClassDirectory(IReadOnlyList<ClassWorkspaceSummary> Items, IReadOnlyList<Term> Terms,
    IReadOnlyList<AcademicProgram> Programs, string? Term, string? Program, string? Query);
public sealed record ClassPage(ClassWorkspaceSummary Workspace, Page<Student> Roster, string Tab, string? Query,
    string TermCode, IReadOnlyList<Term> Terms);
public sealed record TransferStudentPage(StudentClass Source, Student Student, IReadOnlyList<StudentClass> Destinations, IReadOnlyList<Term> Terms);
public sealed record StudentPicker(string? Program, string? Term, IReadOnlyList<Student> Selected);

public sealed record SetupIndicator(int Step, Guid? ClassId = null, string? Term = null);
public sealed record SetupProgress(bool Information, bool Students, bool Subjects, bool Timetable, bool TeacherReview)
{
    public int? NextStep => !Information ? 1 : !Students ? 2 : !Subjects || TeacherReview ? 3 : !Timetable ? 4 : null;
    public string Status => TeacherReview ? "Needs review" : NextStep.HasValue ? "Setup incomplete" : "Setup complete";
}
public sealed record WorkspaceSubject(Section Section, string Course, FacultyOption? Teacher, IReadOnlyList<ClassMeeting> Lessons);
public sealed record ClassWorkspaceSummary(StudentClass Group, string Program, string Term, int StudentCount,
    IReadOnlyList<WorkspaceSubject> Subjects, int TeacherCount, int ScheduledSubjects, SetupProgress Progress);
