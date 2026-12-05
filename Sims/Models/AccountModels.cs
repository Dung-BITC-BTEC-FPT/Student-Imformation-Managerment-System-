using System.ComponentModel.DataAnnotations;
using Sims.Academics;

namespace Sims.Models;

public sealed class PasswordChangeInput
{
    [Required, StringLength(256), DataType(DataType.Password), Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = "";

    [Required, StringLength(256, MinimumLength = 12), DataType(DataType.Password), Display(Name = "New password")]
    public string NewPassword { get; set; } = "";

    [Required, StringLength(256), DataType(DataType.Password), Compare(nameof(NewPassword)), Display(Name = "Confirm new password")]
    public string ConfirmPassword { get; set; } = "";

    public bool IsTemporary { get; set; }
}

public sealed class UserAccountInput
{
    [Required, StringLength(120), Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required, EmailAddress, StringLength(256), Display(Name = "Email address")]
    public string Email { get; set; } = "";

    [Required, Display(Name = "Role")]
    public string Role { get; set; } = "";

    [RegularExpression(@"[A-Za-z0-9_-]{2,24}"), Display(Name = "Student ID (Student accounts only)")]
    public string? StudentId { get; set; }
    [RegularExpression(@"[A-Za-z0-9_-]{2,24}"), Display(Name = "Faculty ID (Faculty accounts only)")]
    public string? FacultyId { get; set; }
}

public sealed record AccountSettings(string Email, string FullName, bool MustChangePassword);
public sealed record AccountToDelete(string Id, string Email);
public sealed record ManagedAccount(string Id, string Email, string Name, string Role, string? StudentId,
    bool IsActive, bool MustChangePassword, string? FullName, string? FacultyId = null);
public sealed record AccountList(Page<ManagedAccount> Page, string? Query, string? Role, bool? IsActive);
public sealed class FacultyInput
{
    [RegularExpression("[A-Za-z0-9_-]{2,24}"), Display(Name = "Faculty ID")]
    public string? Id { get; set; }
    [Required, StringLength(120), Display(Name = "Full name")]
    public string Name { get; set; } = "";
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";
    [EnumDataType(typeof(ProfileGender))]
    public ProfileGender Gender { get; set; }
    [Display(Name = "Active profile")]
    public bool IsActive { get; set; } = true;
    public bool Editing { get; set; }
    public FacultyProfile Record() => new(Id?.ToUpperInvariant() ?? "", Name.Trim(), Email.Trim(), Gender, IsActive);
}
public sealed record FacultyProfileRow(FacultyProfile Profile, ManagedAccount? Account, IReadOnlyList<string> Subjects, IReadOnlyList<string> Programs);
public sealed record FacultyDirectory(Page<FacultyProfileRow> Page, string? Query, bool? IsActive, ProfileGender? Gender, string? Course,
    string? Term, IReadOnlyList<Term> Terms, IReadOnlyDictionary<string, string> Courses, bool Unlinked);
public sealed record FacultyDetails(FacultyProfile Profile, ManagedAccount? Account, IReadOnlyList<SectionEntry> Teaching);
public sealed record FacultyImportPage(BatchReview? Review);
public sealed record UnlinkedStudentList(Page<Student> Page, string? Query);
public sealed record NewAccountCredential(string Email, string Password);
public sealed record BulkAccountReview(BatchReview Review, IReadOnlyList<NewAccountCredential> Credentials);
public sealed record AccountImportResult(IReadOnlyList<NewAccountCredential> Credentials, IReadOnlyList<ImportIssue> Issues);
