using System.Globalization;
using Sims.Academics;

namespace Sims.Infrastructure;

internal sealed class CsvAssessmentTables(string directory)
{
    internal CsvTable<Assignment> Assignments { get; } = new(Path.Combine(directory, "assignments.csv"),
        ["Id", "SectionId", "Title", "Description", "BriefFileId", "DueAtUtc", "MaxScore", "Status", "CreatedBy", "CreatedAtUtc", "UpdatedAtUtc"],
        row => new(Guid.Parse(row[0]), Guid.Parse(row[1]), row[2], row[3], row[4].Length == 0 ? null : Guid.Parse(row[4]),
            ParseTime(row[5]), ParseScore(row[6]), Enum.Parse<AssignmentStatus>(row[7]), row[8], ParseTime(row[9]), ParseTime(row[10])),
        item => [item.Id.ToString(), item.SectionId.ToString(), item.Title, item.Description, item.BriefFileId?.ToString() ?? "",
            FormatTime(item.DueAtUtc), FormatNumber(item.MaxScore), item.Status.ToString(), item.CreatedBy, FormatTime(item.CreatedAtUtc), FormatTime(item.UpdatedAtUtc)]);

    internal CsvTable<Submission> Submissions { get; } = new(Path.Combine(directory, "submissions.csv"),
        ["Id", "AssignmentId", "StudentId", "FileId", "SubmittedAtUtc", "Version"],
        row => new(Guid.Parse(row[0]), Guid.Parse(row[1]), row[2], Guid.Parse(row[3]), ParseTime(row[4]), ParseInt(row[5])),
        item => [item.Id.ToString(), item.AssignmentId.ToString(), item.StudentId, item.FileId.ToString(), FormatTime(item.SubmittedAtUtc), FormatNumber(item.Version)]);

    internal CsvTable<Grade> Grades { get; } = new(Path.Combine(directory, "grades.csv"),
        ["Id", "SubmissionId", "SubmissionVersion", "Score", "Feedback", "GradedBy", "GradedAtUtc", "Version"],
        row => new(Guid.Parse(row[0]), Guid.Parse(row[1]), ParseInt(row[2]), ParseScore(row[3]), row[4], row[5], ParseTime(row[6]), ParseInt(row[7])),
        item => [item.Id.ToString(), item.SubmissionId.ToString(), FormatNumber(item.SubmissionVersion), FormatNumber(item.Score),
            item.Feedback, item.GradedBy, FormatTime(item.GradedAtUtc), FormatNumber(item.Version)]);

    internal CsvTable<GradeChange> History { get; } = new(Path.Combine(directory, "grade-history.csv"),
        ["Id", "GradeId", "PreviousScore", "NewScore", "PreviousFeedback", "NewFeedback", "ChangedBy", "ChangedAtUtc", "Reason", "Version"],
        row => new(Guid.Parse(row[0]), Guid.Parse(row[1]), row[2].Length == 0 ? null : ParseScore(row[2]),
            ParseScore(row[3]), row[4], row[5], row[6], ParseTime(row[7]), row[8], ParseInt(row[9])),
        item => [item.Id.ToString(), item.GradeId.ToString(), item.PreviousScore is { } score ? FormatNumber(score) : "",
            FormatNumber(item.NewScore), item.PreviousFeedback, item.NewFeedback, item.ChangedBy, FormatTime(item.ChangedAtUtc), item.Reason, FormatNumber(item.Version)]);

    internal CsvTable<PrivateFile> Files { get; } = new(Path.Combine(directory, "files.csv"),
        ["Id", "StorageKey", "OriginalFileName", "ContentType", "SizeBytes", "Sha256", "UploadedBy", "UploadedAtUtc"],
        row =>
        {
            var id = Guid.Parse(row[0]);
            if (id.ToString("N") != row[1]) throw new FormatException("Invalid storage key.");
            return new(id, row[2], row[3], long.Parse(row[4], CultureInfo.InvariantCulture), row[5], row[6], ParseTime(row[7]));
        },
        item => [item.Id.ToString(), item.StorageKey, item.OriginalName, item.ContentType, FormatNumber(item.Size), item.Sha256, item.UploadedBy,
            FormatTime(item.CreatedAtUtc)]);

    internal string GradeJournal { get; } = Path.Combine(directory, "assessment-grade.pending");

    internal void Initialize()
    {
        Assignments.Initialize([]);
        Submissions.Initialize([]);
        Grades.Initialize([]);
        History.Initialize([]);
        Files.Initialize([]);
    }

    private static int ParseInt(string value) => int.Parse(value, CultureInfo.InvariantCulture);
    private static decimal ParseScore(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);
    private static DateTimeOffset ParseTime(string value) => DateTimeOffset.ParseExact(value, "O", CultureInfo.InvariantCulture);
    private static string FormatTime(DateTimeOffset value) => value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);
    private static string FormatNumber(IFormattable value) => value.ToString(null, CultureInfo.InvariantCulture);
}
