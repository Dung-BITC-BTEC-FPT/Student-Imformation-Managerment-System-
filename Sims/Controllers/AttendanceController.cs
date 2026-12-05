using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Sims.Academics;
using Sims.Identity;
using Sims.Models;

namespace Sims.Controllers;

[Authorize(Roles = Roles.Administrator + "," + Roles.Faculty + "," + Roles.Student)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AttendanceController(IAttendanceRecords attendance, IScheduleRecords timetable, ITermRecords terms,
    UserManager<SimsUser> users, TimeProvider clock) : Controller
{
    private const string Staff = Roles.Administrator + "," + Roles.Faculty;
    private string? FacultyScope => User.IsInRole(Roles.Administrator) ? null : User.TeachingId() ?? "";

    [HttpGet]
    public async Task<IActionResult> Index(string? term, DateOnly? date)
    {
        var selection = TermSelection.Load(terms, clock, term);
        if (User.IsInRole(Roles.Student))
        {
            var studentId = (await users.GetUserAsync(User))?.StudentId;
            if (studentId is null) return View("~/Views/Profile/Unlinked.cshtml");
            var history = selection.Selected is { } semester ? attendance.History(studentId, semester.Code) : [];
            return View("History", new AttendanceHistoryPage(selection, history));
        }

        var today = DateOnly.FromDateTime(BusinessTime.Local(clock.GetUtcNow()));
        var selected = selection.Selected;
        var day = date ?? (selected is not null && selected.LastTeachingDate < today ? selected.LastTeachingDate : today);
        var lessons = selected is null || day < selected.StartDate || day > selected.LastTeachingDate || day > today
            ? [] : timetable.Timetable(selected, facultyId: FacultyScope).Where(item => item.Meeting.Day == day.DayOfWeek).ToArray();
        return View(new AttendanceDayPage(selection, day, today, lessons));
    }

    [HttpGet, Authorize(Roles = Staff)]
    public IActionResult Sheet(Guid id, DateOnly date)
    {
        try { return View(attendance.ReadSheet(id, date, FacultyScope)); }
        catch (AcademicRuleException error)
        {
            TempData["Error"] = error.Message;
            return RedirectToAction(nameof(Index), new { date });
        }
    }

    [HttpPost, Authorize(Roles = Staff)]
    [RequestFormLimits(ValueCountLimit = 12000)]
    public IActionResult Save(Guid id, DateOnly date, string revision, List<AttendanceMarkInput> marks)
    {
        if (!ModelState.IsValid) return BadRequest();
        try
        {
            attendance.Record(id, date, FacultyScope, User.FindFirstValue(ClaimTypes.NameIdentifier)!, revision,
                marks.Select(item => new AttendanceMark(item.StudentId, item.Status)).ToArray());
            TempData["Message"] = "Attendance saved.";
        }
        catch (AcademicRuleException error) { TempData["Error"] = error.Message; }
        return RedirectToAction(nameof(Sheet), new { id, date });
    }
}
