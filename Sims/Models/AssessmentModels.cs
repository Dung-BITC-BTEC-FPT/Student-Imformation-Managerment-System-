using System.ComponentModel.DataAnnotations;
using Sims.Academics;

namespace Sims.Models;

public sealed class AssignmentForm
{
    public Guid? Id { get; set; }
    public Guid SectionId { get; set; }
    [Required, StringLength(150)]
    public string Title { get; set; } = "";
    [Required, StringLength(5000)]
    public string Description { get; set; } = "";
    [Required, Display(Name = "Deadline (UTC+7)")]
    public DateTime? Deadline { get; set; }
    [Display(Name = "Maximum score")]
    public decimal MaxScore { get; set; } = 100;
    [Display(Name = "Assignment brief (optional)")]
    public IFormFile? Brief { get; set; }
    public DateTimeOffset? ExpectedUpdate { get; set; }
    public IReadOnlyList<SectionEntry> Sections { get; set; } = [];
}

public sealed record AssessmentList(IReadOnlyList<AssessmentRow> Items, IReadOnlyList<AssessmentRow> Available, string? Term, Guid? Group,
    string? Course, string? Query, bool IsStudent, bool IsFaculty, DateTimeOffset Now, string? Status = null, bool GradesOnly = false,
    int Page = 1, bool HasNext = false);
public sealed record AssessmentDetailsPage(AssignmentDetails Details, DateTimeOffset Now);
public sealed record AssessmentGrades(IReadOnlyList<AssessmentGradeRow> Items, IReadOnlyList<AssessmentRow> Available, string? Term,
    Guid? Group, string? Course, Guid? AssignmentId, string? Query, int Page, bool HasNext);
public sealed record SubmissionReview(Page<SubmissionReviewRow> Page, IReadOnlyList<AssessmentRow> Available, string? Term, Guid? Group,
    string? Course, Guid? AssignmentId, string? Query, bool? Graded);
public sealed record GradeHistoryPage(AssessmentGradeRow Grade, IReadOnlyList<GradeChange> History);

public sealed class AssessmentGradeForm
{
    public Guid AssignmentId { get; set; }
    public Guid SubmissionId { get; set; }
    public int SubmissionVersion { get; set; }
    public int GradeVersion { get; set; }
    [Required]
    public decimal? Score { get; set; }
    [StringLength(4000)]
    public string? Feedback { get; set; }
    [StringLength(500)]
    public string? Reason { get; set; }
    public string AssignmentTitle { get; set; } = "";
    public string StudentName { get; set; } = "";
    public decimal Maximum { get; set; }
}

public static class BusinessTime
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    public static string Display(DateTimeOffset time) => time.ToOffset(VietnamOffset).ToString("dd MMM yyyy, HH:mm");
    public static DateTime Local(DateTimeOffset time) => time.ToOffset(VietnamOffset).DateTime;
    public static DateTimeOffset Utc(DateTime time) => new DateTimeOffset(DateTime.SpecifyKind(time, DateTimeKind.Unspecified), VietnamOffset).ToUniversalTime();
}
