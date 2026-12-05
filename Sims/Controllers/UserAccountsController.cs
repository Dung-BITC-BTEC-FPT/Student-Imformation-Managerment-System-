using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Sims.Academics;
using Sims.Identity;
using Sims.Infrastructure;
using Sims.Models;

namespace Sims.Controllers;

[Authorize(Roles = Roles.Administrator)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class UserAccountsController(AccountAdministration accounts, ImportPreviews previews,
    UserManager<SimsUser> users, IAcademicRecords records, IFacultyRecords faculty) : Controller
{
    private static readonly string[] AccountHeader = ["FullName", "Email", "Role", "StudentId", "FacultyId"];
    private static readonly string[] LegacyAccountHeader = ["FullName", "Email", "Role", "StudentId"];
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? role, bool? isActive, int page = 1) =>
        View(await accounts.SearchAsync(q, role, isActive, page));

    [HttpGet]
    public IActionResult Create(string? studentId, string? role, string? facultyId)
    {
        if (facultyId is not null)
        {
            if (faculty.Find(facultyId) is not { IsActive: true } profile) return NotFound();
            return View(new UserAccountInput { Role = Roles.Faculty, FacultyId = profile.Id, FullName = profile.Name, Email = profile.Email });
        }
        var student = string.IsNullOrEmpty(studentId) ? null : records.FindStudent(studentId);
        return View(student is null ? new UserAccountInput { Role = role is Roles.Faculty or Roles.Student ? role : "" } : new UserAccountInput
        {
            StudentId = student.Id, FullName = student.Name, Email = student.Email, Role = Roles.Student
        });
    }

    [HttpGet]
    public async Task<IActionResult> PickStudent(string? q, int page = 1) =>
        View(new UnlinkedStudentList(await accounts.UnlinkedAsync(q, page), q));

    [HttpPost]
    public async Task<IActionResult> Create(UserAccountInput input)
    {
        if (ModelState.IsValid)
        {
            try
            {
                return View("Credential", await accounts.IssueAsync(input));
            }
            catch (AcademicRuleException error)
            {
                ModelState.AddModelError("", error.Message);
            }
        }
        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Reset([FromRoute] string id)
    {
        try
        {
            return View("Credential", await accounts.ResetAsync(id));
        }
        catch (AcademicRuleException error)
        {
            TempData["Error"] = error.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    public async Task<IActionResult> ChangeStatus([FromRoute] string id, bool? active)
    {
        if (!ModelState.IsValid || !active.HasValue)
            return BadRequest();
        try
        {
            await accounts.SetActiveAsync(id, active.Value);
            TempData["Message"] = "Account status updated.";
        }
        catch (AcademicRuleException error)
        {
            TempData["Error"] = error.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ConfirmDelete([FromRoute] string id)
    {
        try
        {
            return View(await accounts.GetAccountToDeleteAsync(id));
        }
        catch (AcademicRuleException error)
        {
            TempData["Error"] = error.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    public async Task<IActionResult> Delete([FromRoute] string id)
    {
        try
        {
            await accounts.DeleteAsync(id);
            TempData["Message"] = "Account permanently deleted.";
        }
        catch (AcademicRuleException error)
        {
            TempData["Error"] = error.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Bulk() => View();

    [HttpGet]
    public Task AccountTemplate(CancellationToken cancellationToken) =>
        CsvExchange.ExportAsync(Response, "account-import-template.csv", AccountHeader, [], cancellationToken);

    [HttpPost]
    [RequestSizeLimit(500_000)]
    public async Task<IActionResult> PreviewBulk(IFormFile? file)
    {
        try
        {
            var parsed = CsvExchange.Parse(file, AccountHeader, 250, row => new UserAccountInput
            {
                FullName = row[0], Email = row[1],
                Role = Roles.All.FirstOrDefault(role => role.Equals(row[2], StringComparison.OrdinalIgnoreCase)) ?? row[2],
                StudentId = string.IsNullOrEmpty(row[3]) ? null : row[3],
                FacultyId = row.Length > 4 && row[4].Length > 0 ? row[4] : null
            }, LegacyAccountHeader);
            var batch = await accounts.PreviewAsync(parsed);
            previews.Set(users.GetUserId(User)!, batch);
            return View("BulkReview", new BulkAccountReview(
                new(batch.Id, batch.Total, batch.Rows.Count, batch.Issues, Confirmed: false), []));
        }
        catch (AcademicRuleException error)
        {
            ModelState.AddModelError("", error.Message);
            return View("Bulk");
        }
    }

    [HttpPost]
    public async Task<IActionResult> ConfirmBulk(Guid batchId)
    {
        var owner = users.GetUserId(User)!;
        var batch = previews.Get<UserAccountInput>(owner, batchId, consume: true);
        if (batch is null)
        {
            TempData["Error"] = "This preview expired or was already used. Upload the file again.";
            return RedirectToAction(nameof(Bulk));
        }
        var result = await accounts.IssueBatchAsync(batch);
        previews.Set(owner, new ImportBatch<AccountImportResult>(batch.Id, batch.Total, [], result.Issues));
        return View("BulkReview", new BulkAccountReview(
            new(batch.Id, batch.Total, result.Credentials.Count, result.Issues, Confirmed: true), result.Credentials));
    }

    [HttpGet]
    public async Task<IActionResult> AccountErrors(Guid batchId, bool confirmed, CancellationToken cancellationToken)
    {
        var owner = users.GetUserId(User)!;
        var issues = confirmed ? previews.Get<AccountImportResult>(owner, batchId, consume: false)?.Issues
            : previews.Get<UserAccountInput>(owner, batchId, consume: false)?.Issues;
        if (issues is null)
            return NotFound();
        await CsvExchange.ExportAsync(Response, "account-import-errors.csv", ["Row", "Reason"],
            issues.Select(issue => new[] { issue.Line.ToString(CultureInfo.InvariantCulture), issue.Reason }), cancellationToken);
        return new EmptyResult();
    }
}
