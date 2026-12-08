using System.Security.Claims;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Sims.Academics;
using Sims.Identity;
using Sims.Application;
using Sims.Models;

namespace Sims.Controllers;

[Authorize(Roles = Roles.Student + "," + Roles.Faculty + "," + Roles.Administrator)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AssignmentsController(IAssessmentQueries assessments, IAssessmentCommands commands, UserManager<SimsUser> users, TimeProvider clock) : Controller
{
    private const long MaxUploadRequestBytes = 51 * 1024 * 1024;

    [HttpGet]
    public Task<IActionResult> Index(string? term, Guid? group, string? course, string? q, string? status, int page = 1) =>
        List(term, group, course, q, status, false, page);

    [HttpGet, Authorize(Roles = Roles.Student)]
    public Task<IActionResult> MyGrades(string? term, string? course, string? q, int page = 1) =>
        List(term, null, course, q, null, true, page);

    private async Task<IActionResult> List(string? term, Guid? group, string? course, string? q, string? status, bool gradesOnly, int page)
    {
        var actor = await Actor();
        if (actor is null) return View("~/Views/Profile/Unlinked.cshtml");
        var available = assessments.List(actor, null, null, null, null);
        var filter = new AssessmentFilter(term, group, course, q?.Trim());
        var items = available.Where(item => filter.Matches(item.Assignment, item.Section));
        var now = clock.GetUtcNow();
        var filtered = Pagination.Paginate(items.Where(item => gradesOnly ? item.Grade is not null : status switch
        {
            "graded" => item.Grade is not null,
            "submitted" => item.Submission is not null && item.Grade is null,
            "pending" => item.Submission is null && item.Assignment.DueAtUtc > now,
            "late" => item.Submission is null && item.Assignment.DueAtUtc <= now,
            _ => true
        }), page);
        return View("Index", new AssessmentList(filtered.Items, available, term, group, course, q,
            actor.StudentId is not null, User.IsInRole(Roles.Faculty), now, status, gradesOnly, filtered.Number, filtered.HasNext));
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var actor = await Actor();
        return actor is not null && assessments.Details(id, actor) is { } details
            ? View(new AssessmentDetailsPage(details, clock.GetUtcNow())) : NotFound();
    }

    [HttpGet, Authorize(Roles = Roles.Faculty)]
    public async Task<IActionResult> Create(Guid? section)
    {
        var actor = (await Actor())!;
        var options = assessments.TeachingOptions(actor);
        return View("Form", new AssignmentForm { SectionId = options.Any(item => item.Section.Id == section) ? section!.Value : Guid.Empty, Sections = options });
    }

    [HttpGet, Authorize(Roles = Roles.Faculty)]
    public async Task<IActionResult> Edit(Guid id)
    {
        var actor = (await Actor())!;
        if (assessments.Details(id, actor) is not { } details) return NotFound();
        var item = details.Row.Assignment;
        return View("Form", new AssignmentForm
        {
            Id = item.Id, SectionId = item.SectionId, Title = item.Title, Description = item.Description,
            Deadline = BusinessTime.Local(item.DueAtUtc), MaxScore = item.MaxScore, ExpectedUpdate = item.UpdatedAtUtc,
            Sections = assessments.TeachingOptions(actor)
        });
    }

    [HttpPost, Authorize(Roles = Roles.Faculty), RequestSizeLimit(MaxUploadRequestBytes)]
    public async Task<IActionResult> Save(AssignmentForm input)
    {
        var actor = (await Actor())!;
        if (input.Id is { } id && assessments.Details(id, actor) is null) return NotFound();
        if (ModelState.IsValid)
        {
            try
            {
                var saved = commands.Save(actor, input.Id, input.SectionId, input.Title, input.Description,
                    BusinessTime.Utc(input.Deadline!.Value), input.MaxScore, input.Brief, input.ExpectedUpdate);
                TempData["Message"] = input.Id is null ? "Draft created." : "Assignment updated.";
                return RedirectToAction(nameof(Details), new { id = saved });
            }
            catch (AcademicRuleException error) { ModelState.AddModelError("", error.Message); }
        }
        input.Sections = assessments.TeachingOptions(actor);
        return View("Form", input);
    }

    [HttpPost, Authorize(Roles = Roles.Faculty)]
    public async Task<IActionResult> Publish(Guid id)
    {
        var actor = (await Actor())!;
        if (assessments.Details(id, actor) is null) return NotFound();
        try { commands.Publish(id, actor); TempData["Message"] = "Assignment published."; }
        catch (AcademicRuleException error) { TempData["Error"] = error.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, Authorize(Roles = Roles.Faculty)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var actor = (await Actor())!;
        if (assessments.Details(id, actor) is null) return NotFound();
        try
        {
            commands.Delete(id, actor);
            TempData["Message"] = "Assignment deleted.";
            return RedirectToAction(nameof(Index));
        }
        catch (AcademicRuleException error)
        {
            TempData["Error"] = error.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    [HttpPost, Authorize(Roles = Roles.Student), RequestSizeLimit(MaxUploadRequestBytes)]
    public async Task<IActionResult> Submit(Guid id, IFormFile? document, int version)
    {
        var actor = await Actor();
        if (actor is null || assessments.Details(id, actor) is null) return NotFound();
        try
        {
            if (document is null) throw new AcademicRuleException("Choose a PDF or DOCX document.");
            commands.Submit(id, actor, document, version);
            TempData["Message"] = version == 0 ? "Assignment submitted." : "Submission replaced.";
        }
        catch (AcademicRuleException error) { TempData["Error"] = error.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Download(Guid id, Guid? submission)
    {
        var actor = await Actor();
        if (actor is null || assessments.Download(id, submission, actor) is not { } document) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(document.Stream, document.File.ContentType, document.File.OriginalName);
    }

    [HttpGet, Authorize(Roles = Roles.Faculty + "," + Roles.Administrator)]
    public async Task<IActionResult> Grade(Guid id, Guid submission)
    {
        var actor = (await Actor())!;
        if (ReadGradeForm(actor, id, submission) is not { } form) return NotFound();
        return View(form);
    }

    [HttpPost, Authorize(Roles = Roles.Faculty + "," + Roles.Administrator)]
    public async Task<IActionResult> Grade(AssessmentGradeForm input)
    {
        var actor = (await Actor())!;
        if (ReadGradeForm(actor, input.AssignmentId, input.SubmissionId) is not { } current) return NotFound();
        if (ModelState.IsValid)
        {
            try
            {
                commands.SaveGrade(input.AssignmentId, input.SubmissionId, actor, input.SubmissionVersion, input.GradeVersion,
                    input.Score!.Value, input.Feedback ?? "", input.Reason ?? "");
                TempData["Message"] = "Grade saved.";
                return RedirectToAction(nameof(Details), new { id = input.AssignmentId });
            }
            catch (AcademicRuleException error) { ModelState.AddModelError("", error.Message); }
        }
        input.AssignmentTitle = current.AssignmentTitle;
        input.StudentName = current.StudentName;
        input.Maximum = current.Maximum;
        return View(input);
    }

    [HttpGet, Authorize(Roles = Roles.Faculty + "," + Roles.Administrator)]
    public async Task<IActionResult> Grades(string? term, Guid? group, string? course, Guid? assignmentId, string? q, bool export = false, int page = 1)
    {
        var actor = (await Actor())!;
        var rows = assessments.Grades(actor, term, group, course, assignmentId, q);
        if (export)
        {
            if (!actor.IsAdministrator) return Forbid();
            await CsvExchange.ExportAsync(Response, "assignment-grades.csv",
                ["Term", "Class", "Subject", "Assignment", "StudentId", "StudentName", "Score", "Maximum", "Feedback", "GradedAtUtc", "Version"],
                rows.Select(row => new[] { row.Section.TermCode, row.Section.ClassCode, row.Section.CourseCode, row.Assignment.Title,
                    row.Student.Id, row.Student.Name, row.Grade.Score.ToString(CultureInfo.InvariantCulture),
                    row.Assignment.MaxScore.ToString(CultureInfo.InvariantCulture), row.Grade.Feedback,
                    row.Grade.GradedAtUtc.ToString("O"), row.Grade.Version.ToString(CultureInfo.InvariantCulture) }),
                HttpContext.RequestAborted);
            return new EmptyResult();
        }
        var result = Pagination.Paginate(rows, page);
        return View(new AssessmentGrades(result.Items, assessments.List(actor, null, null, null, null), term, group, course, assignmentId, q,
            result.Number, result.HasNext));
    }

    [HttpGet, Authorize(Roles = Roles.Faculty + "," + Roles.Administrator)]
    public async Task<IActionResult> Submissions(string? term, Guid? group, string? course, Guid? assignmentId, string? q, bool? graded, int page = 1)
    {
        var actor = (await Actor())!;
        var result = Pagination.Paginate(assessments.Submissions(actor, term, group, course, assignmentId, q, graded), page);
        return View(new SubmissionReview(result, assessments.List(actor, null, null, null, null), term, group, course, assignmentId, q, graded));
    }

    [HttpGet, Authorize(Roles = Roles.Faculty + "," + Roles.Administrator)]
    public async Task<IActionResult> History(Guid id)
    {
        var actor = (await Actor())!;
        var entry = assessments.Grades(actor, null, null, null, null, null).FirstOrDefault(item => item.Grade.Id == id);
        return entry is null ? NotFound() : View(new GradeHistoryPage(entry, assessments.History(id, actor)));
    }

    private AssessmentGradeForm? ReadGradeForm(AssessmentActor actor, Guid id, Guid submissionId)
    {
        var details = assessments.Details(id, actor);
        var student = details?.Students.FirstOrDefault(item => item.Submission?.Id == submissionId);
        if (student?.Submission is not { } submission || details is null) return null;
        return new AssessmentGradeForm
        {
            AssignmentId = id, AssignmentTitle = details.Row.Assignment.Title, StudentName = student.Student.Name,
            Maximum = details.Row.Assignment.MaxScore, SubmissionId = submission.Id, SubmissionVersion = submission.Version,
            GradeVersion = student.Grade?.Version ?? 0, Score = student.Grade?.Score, Feedback = student.Grade?.Feedback
        };
    }

    private async Task<AssessmentActor?> Actor()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id is null) return null;
        if (User.IsInRole(Roles.Student))
            return (await users.GetUserAsync(User))?.StudentId is { } studentId ? new(id, studentId, false) : null;
        return new(id, null, User.IsInRole(Roles.Administrator), User.FindFirstValue(FacultyIdentity.ProfileClaim));
    }
}
