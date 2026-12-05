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
public sealed class DataImportController(IAcademicRecords records, UserManager<SimsUser> users,
    ImportPreviews previews) : Controller
{
    internal static readonly string[] StudentHeader = ["Id", "Name", "Email", "Gender", "BirthDate", "ProgramCode", "AcademicRecord", "IsActive"];
    private static readonly string[] LegacyStudentHeader = ["Id", "Name", "Email", "BirthDate", "ProgramCode", "AcademicRecord", "IsActive"];

    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet]
    public Task StudentTemplate(CancellationToken cancellationToken) =>
        CsvExchange.ExportAsync(Response, "student-import-template.csv", StudentHeader, [], cancellationToken);

    [HttpPost]
    [RequestSizeLimit(34_000_000)]
    public IActionResult Preview(IFormFile? file)
    {
        try
        {
            var parsed = CsvExchange.Parse(file, StudentHeader, 100_000, ParseStudent, LegacyStudentHeader);
            var batch = new ImportBatch<Student>(parsed.Id, parsed.Total,
                parsed.Rows.Select(row => new ImportRow<Student>(row.Line, row.Value.ToRecord())).ToArray(), parsed.Issues);
            var checkedBatch = records.ProcessStudentBatch(batch, commit: false);
            previews.Set(users.GetUserId(User)!, checkedBatch);
            return View("Review", new BatchReview(checkedBatch.Id, checkedBatch.Total, checkedBatch.Rows.Count,
                checkedBatch.Issues, Confirmed: false));
        }
        catch (AcademicRuleException error)
        {
            ModelState.AddModelError("", error.Message);
            return View("Index");
        }
    }

    [HttpPost]
    public IActionResult Confirm(Guid batchId)
    {
        var owner = users.GetUserId(User)!;
        var preview = previews.Get<Student>(owner, batchId, consume: true);
        if (preview is null)
        {
            TempData["Error"] = "This preview expired or was already used. Upload the file again.";
            return RedirectToAction(nameof(Index));
        }

        var report = records.ProcessStudentBatch(preview, commit: true);
        previews.Set(owner, new ImportBatch<ImportIssue>(report.Id, report.Total, [], report.Issues));
        return View("Review", new BatchReview(report.Id, report.Total, report.Rows.Count, report.Issues, Confirmed: true));
    }

    [HttpGet]
    public async Task<IActionResult> Errors(Guid batchId, bool confirmed, CancellationToken cancellationToken)
    {
        var owner = users.GetUserId(User)!;
        var issues = confirmed ? previews.Get<ImportIssue>(owner, batchId, consume: false)?.Issues
            : previews.Get<Student>(owner, batchId, consume: false)?.Issues;
        if (issues is null)
            return NotFound();
        await CsvExchange.ExportAsync(Response, "student-import-errors.csv", ["Row", "Reason"],
            issues.Select(issue => new[] { issue.Line.ToString(CultureInfo.InvariantCulture), issue.Reason }), cancellationToken);
        return new EmptyResult();
    }

    private static StudentInput ParseStudent(string[] row)
    {
        var offset = row.Length == 8 ? 1 : 0;
        if (!bool.TryParse(row[6 + offset], out var active))
            throw new AcademicRuleException("IsActive must be True or False.");
        ProfileGender gender;
        try { gender = offset == 0 ? ProfileGender.NotSpecified : ProfileGenders.Parse(row[3]); }
        catch (FormatException) { throw new AcademicRuleException("Gender must be Female, Male, Other, or Not Specified."); }
        return new StudentInput
        {
            Id = row[0],
            Name = row[1],
            Email = row[2],
            Gender = gender,
            BirthDate = DateOnly.TryParseExact(row[3 + offset], "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var birthDate) ? birthDate : null,
            ProgramCode = row[4 + offset],
            AcademicRecord = row[5 + offset],
            IsActive = active
        };
    }
}

