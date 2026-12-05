namespace Sims.Academics;

public sealed record ImportRow<T>(long Line, T Value);
public sealed record ImportIssue(long Line, string Reason, bool Duplicate = false);
public sealed record ImportBatch<T>(Guid Id, int Total, IReadOnlyList<ImportRow<T>> Rows, IReadOnlyList<ImportIssue> Issues);
public sealed record ImportReport(int Total, int Accepted, IReadOnlyList<ImportIssue> Issues);
