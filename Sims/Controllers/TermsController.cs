using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Sims.Academics;
using Sims.Identity;
using Sims.Models;

namespace Sims.Controllers;

[Authorize(Roles = Roles.Administrator)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TermsController(ITermRecords scheduling, IClassRecords classes, ISectionRecords sectionRecords, IScheduleRecords schedule,
    TimeProvider clock) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        ViewData["Today"] = DateOnly.FromDateTime(BusinessTime.Local(clock.GetUtcNow()));
        return View(scheduling.Terms());
    }

    [HttpGet]
    public IActionResult Details(string id)
    {
        if (scheduling.FindTerm(id) is not { } term)
            return NotFound();
        var groups = classes.Classes(term.Code);
        var ids = groups.Select(group => group.Id).ToHashSet();
        var subjects = sectionRecords.SectionsForClasses(ids).Where(item => item.TermCode == term.Code).ToArray();
        var lessons = schedule.MeetingsForSections(subjects.Select(item => item.Id).ToHashSet());
        return View(new TermPage(term, groups.Count, subjects.Length, classes.StudentsInClasses(ids, term.Code).Count,
            lessons.Count, lessons.Select(item => item.SectionId).Distinct().Count()));
    }

    [HttpGet]
    public IActionResult CreateTerm() => View(new TermInput { AcademicYear = BusinessTime.Local(clock.GetUtcNow()).Year });

    [HttpPost]
    public IActionResult CreateTerm(TermInput input) => SaveTerm(input, null);

    [HttpGet]
    public IActionResult DeleteTerm(string id) => scheduling.FindTerm(id) is { } term
        ? View("ConfirmRecordDeletion", new RecordDeletion("term", $"{term.Code} · {term.Name}", term.Code,
            nameof(DeleteTerm), Url.Action(nameof(Index), new { id = term.Code }),
            "An academic term with classes cannot be deleted."))
        : NotFound();

    [HttpPost, ActionName(nameof(DeleteTerm))]
    public IActionResult DeleteTermConfirmed([FromRoute] string id)
    {
        try
        {
            scheduling.DeleteTerm(id);
            TempData["Message"] = "Academic term permanently deleted.";
            return RedirectToAction(nameof(Index));
        }
        catch (AcademicRuleException error)
        {
            TempData["Error"] = error.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    [HttpGet]
    public IActionResult EditTerm(string id)
    {
        var current = scheduling.FindTerm(id);
        return current is null ? NotFound() : View("CreateTerm", new TermInput
        {
            Code = current.Code, Name = current.Name, StartDate = current.StartDate, EndDate = current.EndDate, IsEditing = true,
            AcademicYear = current.AcademicYear, Season = current.Season, TeachingEndDate = current.TeachingEndDate
        });
    }

    [HttpPost]
    public IActionResult EditTerm([FromRoute] string id, TermInput input)
    {
        var current = scheduling.FindTerm(id);
        if (current is null)
            return NotFound();
        return string.Equals(current.Code, input.Code, StringComparison.OrdinalIgnoreCase) ? SaveTerm(input, current) : BadRequest();
    }

    private IActionResult SaveTerm(TermInput input, Term? current)
    {
        if (ModelState.IsValid)
        {
            var term = new Term(input.Code.ToUpperInvariant(), input.Name.Trim(), input.StartDate!.Value, input.EndDate!.Value,
                input.AcademicYear, input.Season, input.TeachingEndDate
                    ?? (input.Season is not null && input.EndDate.Value.DayNumber >= 10 ? input.EndDate.Value.AddDays(-10) : null));
            try
            {
                if (current is null)
                    scheduling.AddTerm(term);
                else
                    scheduling.UpdateTerm(term);
                TempData["Message"] = current is null ? "Term created." : "Term updated.";
                return RedirectToAction(nameof(Details), new { id = term.Code });
            }
            catch (AcademicRuleException error)
            {
                ModelState.AddModelError("", error.Message);
            }
        }
        input.IsEditing = current is not null;
        return View("CreateTerm", input);
    }

}
