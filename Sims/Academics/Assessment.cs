namespace Sims.Academics;

public enum AssignmentStatus { Draft, Published }

public sealed record Assignment(Guid Id, Guid SectionId, string Title, string Description, Guid? BriefFileId,
    DateTimeOffset DueAtUtc, decimal MaxScore, AssignmentStatus Status, string CreatedBy,
    DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

public sealed record Submission(Guid Id, Guid AssignmentId, string StudentId, Guid FileId, DateTimeOffset SubmittedAtUtc, int Version);

public sealed record Grade(Guid Id, Guid SubmissionId, int SubmissionVersion, decimal Score, string Feedback,
    string GradedBy, DateTimeOffset GradedAtUtc, int Version);

public sealed record GradeChange(Guid Id, Guid GradeId, decimal? PreviousScore, decimal NewScore, string PreviousFeedback,
    string NewFeedback, string ChangedBy, DateTimeOffset ChangedAtUtc, string Reason, int Version);

public sealed record PrivateFile(Guid Id, string OriginalName, string ContentType, long Size, string Sha256,
    string UploadedBy, DateTimeOffset CreatedAtUtc)
{
    public string StorageKey => Id.ToString("N");
}

public sealed record AssessmentActor(string AccountId, string? StudentId, bool IsAdministrator, string? FacultyId = null);

public sealed record AssessmentRow(Assignment Assignment, Section Section, string Subject, Submission? Submission, Grade? Grade);

public sealed record AssessmentSubmission(Student Student, Submission? Submission, Grade? Grade, PrivateFile? File);

public sealed record AssignmentDetails(AssessmentRow Row, PrivateFile? Brief, IReadOnlyList<AssessmentSubmission> Students,
    bool IsStudent, bool IsAdministrator, bool IsOnRoster);

public sealed record AssessmentGradeRow(Assignment Assignment, Section Section, Student Student, Submission Submission, Grade Grade);
public sealed record SubmissionReviewRow(Assignment Assignment, Section Section, Student Student, Submission Submission, Grade? Grade);
public sealed record AssessmentOverview(int Open, int AwaitingGrade, int Graded, IReadOnlyList<AssessmentRow> Upcoming,
    IReadOnlyList<AssessmentGradeRow> RecentGrades);
