using System.ComponentModel.DataAnnotations;
using Sims.Academics;

namespace Sims.Models;

public sealed class LoginInput
{
    [Required(ErrorMessage = "Enter an email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(256)]
    [Display(Name = "Email address")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Enter a password.")]
    [StringLength(256)]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public sealed class StudentInput
{
    [Required(ErrorMessage = "Enter a student ID.")]
    [RegularExpression(@"[A-Za-z0-9_-]{2,24}", ErrorMessage = "Use 2 to 24 letters, numbers, hyphens, or underscores.")]
    [Display(Name = "Student ID")]
    public string Id { get; set; } = "";

    [Required(ErrorMessage = "Enter a full name.")]
    [StringLength(120, ErrorMessage = "Use at most 120 characters for the full name.")]
    [Display(Name = "Full name")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Enter an email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(256)]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [EnumDataType(typeof(ProfileGender))]
    public ProfileGender Gender { get; set; }

    [Required(ErrorMessage = "Enter a date of birth.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date of birth")]
    public DateOnly? BirthDate { get; set; }

    [Required(ErrorMessage = "Select an academic program.")]
    [Display(Name = "Academic program")]
    public string ProgramCode { get; set; } = "";

    [StringLength(2000, ErrorMessage = "Use at most 2,000 characters for the academic record.")]
    [Display(Name = "Academic record")]
    public string? AcademicRecord { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public bool IsEditing { get; set; }
    public IReadOnlyList<AcademicProgram> Programs { get; set; } = [];

    public Student ToRecord() => new(Id.ToUpperInvariant(), Name.Trim(), Email.Trim(), BirthDate!.Value,
        ProgramCode.ToUpperInvariant(), AcademicRecord?.Trim() ?? "", IsActive, Gender);
}

public sealed class CourseInput
{
    [Required(ErrorMessage = "Enter a course code.")]
    [RegularExpression(@"[A-Za-z0-9_-]{2,24}", ErrorMessage = "Use 2 to 24 letters, numbers, hyphens, or underscores.")]
    [Display(Name = "Course code")]
    public string Code { get; set; } = "";

    [Required(ErrorMessage = "Enter a course name.")]
    [StringLength(160, ErrorMessage = "Use at most 160 characters for the course name.")]
    [Display(Name = "Course name")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Select an academic program.")]
    [Display(Name = "Academic program")]
    public string ProgramCode { get; set; } = "";

    [Display(Name = "Open for assignment")]
    public bool IsActive { get; set; } = true;

    public bool IsEditing { get; set; }
    public IReadOnlyList<AcademicProgram> Programs { get; set; } = [];
}

public sealed class ProgramInput
{
    [Required, RegularExpression(@"[A-Za-z0-9_-]{2,24}"), Display(Name = "Program code")]
    public string Code { get; set; } = "";

    [Required, StringLength(120), Display(Name = "Program name")]
    public string Name { get; set; } = "";

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public bool IsEditing { get; set; }
}

public sealed record ManagementFilters(IReadOnlyDictionary<string, string> Programs, string? Program,
    bool? IsActive, string ActiveLabel, string InactiveLabel);
public sealed record StudentList(Page<Student> Page, string? Query, ManagementFilters Filters, IReadOnlyList<StudentClass> Classes,
    IReadOnlyDictionary<string, StudentClass> CurrentClasses, Guid? Group, ProfileGender? Gender);
public sealed record CourseList(Page<Course> Page, string? Query, ManagementFilters Filters);
public sealed record CourseDetails(Course Course, string ProgramName);
public sealed record StudentDetails(Student Student, string ProgramName, Page<SectionEntry> Assignments,
    bool CanAssign, IReadOnlyList<ClassMembership> Classes, StudentClass? CurrentClass, string? LinkedEmail = null);
public sealed record Pager(int Page, string? Previous, string? Next);
public sealed record BatchReview(Guid BatchId, int Total, int Accepted, IReadOnlyList<ImportIssue> Issues, bool Confirmed)
{
    internal static BatchReview From<T>(ImportBatch<T> batch, bool confirmed) =>
        new(batch.Id, batch.Total, batch.Rows.Count, batch.Issues, confirmed);
}
