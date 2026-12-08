using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Sims.Academics;
using Sims.Identity;
using Sims.Application;
using Sims.Models;

namespace Sims.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class HomeController(IScheduleRecords schedule, ITermRecords terms, IAcademicRecords records, IFacultyRecords faculty,
    UserManager<SimsUser> users, AccountAdministration accounts, TimeProvider clock, IClassRecords classes, ISectionRecords sections,
    IAssessmentQueries assessments, IAttendanceRecords attendance) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? term)
    {
        var selection = TermSelection.Load(terms, clock, term);
        var selected = selection.Selected;
        var now = BusinessTime.Local(clock.GetUtcNow());
        var today = DateOnly.FromDateTime(now);
        var account = await users.GetUserAsync(User);
        var accountId = account?.Id ?? "";
        var metrics = new List<DashboardMetric>();
        var charts = new List<DashboardChart>();
        IReadOnlyList<TimetableEntry> meetings = [];
        var greeting = "Admin";
        var role = "Administration";

        if (User.IsInRole(Roles.Administrator))
        {
            var programs = records.Programs();
            var students = records.ExportStudents().CountBy(item => item.ProgramCode, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(item => item.Key, item => item.Value, StringComparer.OrdinalIgnoreCase);
            meetings = selected is null ? [] : schedule.Timetable(selected);
            metrics.AddRange([new("Students", students.Values.Sum(), "users-round", "rose"),
                new("Faculty", faculty.Profiles().Count + (await accounts.FacultyAccountsAsync()).Count(item => item.FacultyId is null), "user-round", "sky"),
                new("Programs", programs.Count, "graduation-cap", "mint"),
                new("Classes", classes.Classes(selected?.Code).Count, "layers", "lavender")]);
            charts.Add(new("Students by Program", "students", "amber", programs.Select(item => new DashboardBar(item.Name, students.GetValueOrDefault(item.Code))).ToArray()));
            charts.Add(TeachingWeek(meetings));
        }
        else if (User.IsInRole(Roles.Faculty))
        {
            var facultyId = User.TeachingId() ?? "";
            greeting = (account?.FacultyId is { } linked ? faculty.Find(linked)?.Name : null) ?? account?.FullName ?? "Faculty";
            role = "Faculty";
            var work = assessments.Dashboard(new(accountId, null, false, User.FindFirstValue(FacultyIdentity.ProfileClaim)), selected?.Code);
            meetings = selected is null ? [] : schedule.Timetable(selected, facultyId: facultyId);
            var groups = sections.FacultyClasses(facultyId, selected?.Code);
            metrics.AddRange([new("My Classes", groups.Count, "layers", "rose"), new("Weekly Lessons", meetings.Count, "calendar-days", "sky"),
                new("Open Assignments", work.Open, "book-open", "mint"), new("Awaiting Grade", work.AwaitingGrade, "pencil", "lavender")]);
            charts.Add(TeachingWeek(meetings));
            charts.Add(AssignmentChart("Submissions", "submissions", work.AwaitingGrade, work.Graded));
        }
        else
        {
            role = "Student";
            var id = account?.StudentId;
            greeting = (id is null ? null : records.FindStudent(id)?.Name) ?? account?.FullName ?? "Student";
            var group = selected is null || id is null ? null : classes.ClassForStudent(id, selected.Code);
            var subjectCount = group is null ? 0 : sections.SectionsForClasses([group.Id]).Count(item => item.TermCode == selected!.Code);
            meetings = selected is null || id is null ? [] : schedule.Timetable(selected, studentId: id);
            var history = id is null ? [] : attendance.History(id, selected?.Code);
            var work = id is null ? null : assessments.Dashboard(new(accountId, id, false), selected?.Code);
            metrics.AddRange([new("My Courses", subjectCount, "book-open", "rose"), new("Weekly Lessons", meetings.Count, "calendar-days", "sky"),
                new("Due Assignments", work?.Open ?? 0, "inbox", "mint"), new("Grades Posted", work?.Graded ?? 0, "graduation-cap", "lavender")]);
            charts.Add(new("Attendance", "lessons", "amber", Enum.GetValues<AttendanceStatus>()
                .Select(status => new DashboardBar(status.ToString(), history.Count(item => item.Status == status))).ToArray()));
            charts.Add(new("Assignment Activity", "assignments", "mint",
                [new("Due", work?.Open ?? 0), new("Awaiting Grade", work?.AwaitingGrade ?? 0), new("Graded", work?.Graded ?? 0)]));
        }

        return View(new DashboardPage(greeting, role, today, selection, metrics, charts, Upcoming(selected, now, meetings)));
    }

    [AllowAnonymous]
    public IActionResult Error() => View();

    private static DashboardChart TeachingWeek(IReadOnlyList<TimetableEntry> meetings) =>
        new("Weekly Schedule", "lessons", "mint", new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday }
            .Select(day => new DashboardBar(day.ToString(), meetings.Count(item => item.Meeting.Day == day))).ToArray());

    private static DashboardChart AssignmentChart(string name, string unit, int pending, int graded) =>
        new(name, unit, "amber", [new("Awaiting Grade", pending), new("Graded", graded)]);

    private static UpcomingMeeting[] Upcoming(Term? term, DateTime now, IReadOnlyList<TimetableEntry> meetings)
    {
        if (term is null || meetings.Count == 0) return [];
        var today = DateOnly.FromDateTime(now);
        var time = TimeOnly.FromDateTime(now);
        var first = today > term.StartDate ? today : term.StartDate;
        if (first > term.LastTeachingDate) return [];
        var upcoming = new List<UpcomingMeeting>();
        foreach (var entry in meetings)
        {
            var offset = ((int)entry.Meeting.Day - (int)first.DayOfWeek + 7) % 7;
            if (offset == 0 && first == today && entry.Meeting.End <= time) offset = 7;
            if (term.LastTeachingDate.DayNumber - first.DayNumber >= offset)
                upcoming.Add(new(entry, first.AddDays(offset)));
        }
        return upcoming.OrderBy(item => item.Date).ThenBy(item => item.Entry.Meeting.Start).Take(5).ToArray();
    }
}
