using Sims.Academics;

namespace Sims.Models;

public sealed record DashboardMetric(string Label, int Count, string Icon, string Tone);
public sealed record DashboardBar(string Label, int Count);
public sealed record DashboardChart(string Title, string Unit, string Tone, IReadOnlyList<DashboardBar> Bars);
public sealed record UpcomingMeeting(TimetableEntry Entry, DateOnly Date);
public sealed record DashboardPage(string Greeting, string RoleLabel, DateOnly Today, TermSelection Selection,
    IReadOnlyList<DashboardMetric> Metrics, IReadOnlyList<DashboardChart> Charts, IReadOnlyList<UpcomingMeeting> Meetings);
public sealed record DashboardWork(IReadOnlyList<ClassWorkspaceSummary> Pending, int PendingCount, int UnassignedStudents, bool HasActivePrograms);
