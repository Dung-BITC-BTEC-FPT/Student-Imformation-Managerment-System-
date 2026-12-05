using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sims.Academics;
using Sims.Identity;
using Sims.Infrastructure;
using Sims.Models;

namespace Sims.Controllers;

[Authorize(Roles = Roles.Administrator)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class FacultyController(AccountAdministration accounts, IFacultyRecords faculty, IAcademicRecords records,
    ISectionRecords sections, IClassRecords classes, ITermRecords terms, ImportPreviews previews) : Controller
{
    private static readonly string[] Header = ["Id", "Name", "Email", "Gender", "IsActive"];

    [HttpGet]
    public async Task<IActionResult> Index(string? q, bool? isActive, ProfileGender? gender, string? course, string? term,
        bool unlinked, bool pick, int page = 1)
    {
        if (pick) { unlinked = true; isActive = true; }
        ViewData["PickFaculty"] = pick;
        var linked = (await accounts.FacultyAccountsAsync()).ToDictionary(item => item.FacultyId ?? item.Id, StringComparer.OrdinalIgnoreCase);
        var people = faculty.Profiles().Concat(linked.Values.Where(item => item.FacultyId is null)
            .Select(item => new FacultyProfile(item.Id, item.FullName ?? "", item.Email, ProfileGender.NotSpecified, item.IsActive)));
        var groups = classes.Classes().ToDictionary(item => item.Id);
        var courses = records.ExportCourses().ToDictionary(item => item.Code, item => item.Title, StringComparer.OrdinalIgnoreCase);
        var programs = records.Programs().ToDictionary(item => item.Code, item => item.Name, StringComparer.OrdinalIgnoreCase);
        var assignments = sections.SectionsForClasses(groups.Keys.ToHashSet())
            .Where(item => string.IsNullOrEmpty(term) || string.Equals(item.TermCode, term, StringComparison.OrdinalIgnoreCase))
            .ToLookup(item => item.FacultyId, StringComparer.OrdinalIgnoreCase);
        var text = q?.Trim() ?? "";
        var rows = people.Where(item => (isActive is null || item.IsActive == isActive) && (gender is null || item.Gender == gender)
            && (!unlinked || !linked.ContainsKey(item.Id))
            && (item.Id.Contains(text, StringComparison.OrdinalIgnoreCase) || item.Name.Contains(text, StringComparison.OrdinalIgnoreCase)
                || item.Email.Contains(text, StringComparison.OrdinalIgnoreCase))
            && (string.IsNullOrEmpty(course) || assignments[item.Id].Any(section => section.CourseCode == course)))
            .OrderBy(item => item.Id.StartsWith('F') && int.TryParse(item.Id.AsSpan(1), out var sequence) ? sequence : int.MaxValue)
            .ThenBy(item => item.Id).Select(item => new FacultyProfileRow(item, linked.GetValueOrDefault(item.Id),
                assignments[item.Id].Select(section => courses.GetValueOrDefault(section.CourseCode, section.CourseCode)).Distinct().Order().ToArray(),
                assignments[item.Id].Select(section => groups[section.ClassId].ProgramCode)
                    .Select(code => programs.GetValueOrDefault(code, code)).Distinct().Order().ToArray()));
        return View(new FacultyDirectory(CsvQueries.Paginate(rows, page), q, isActive, gender, course, term, terms.Terms(), courses, unlinked));
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new FacultyInput());

    [HttpPost]
    public Task<IActionResult> Create(FacultyInput input) => Save(input, false);

    [HttpGet]
    public IActionResult Edit(string id) => faculty.Find(id) is { } profile
        ? View("Form", new FacultyInput { Id = profile.Id, Name = profile.Name, Email = profile.Email, Gender = profile.Gender, IsActive = profile.IsActive, Editing = true })
        : NotFound();

    [HttpPost]
    public Task<IActionResult> Edit([FromRoute] string id, FacultyInput input) =>
        !string.Equals(input.Id, id, StringComparison.OrdinalIgnoreCase) ? Task.FromResult<IActionResult>(BadRequest()) : Save(input, true);

    [HttpGet]
    public async Task<IActionResult> Details(string id)
    {
        var profile = faculty.Find(id);
        if (profile is null) return NotFound();
        var account = (await accounts.FacultyAccountsAsync()).FirstOrDefault(item => item.FacultyId == profile.Id);
        var teaching = sections.SectionsForClasses(classes.Classes().Select(item => item.Id).ToHashSet())
            .Where(item => item.FacultyId == profile.Id).OrderByDescending(item => item.TermCode)
            .Select(item => new SectionEntry(item, records.FindCourse(item.CourseCode)?.Title ?? item.CourseCode)).ToArray();
        return View(new FacultyDetails(profile, account, teaching));
    }

    [HttpPost]
    public async Task<IActionResult> Delete([FromRoute] string id)
    {
        if (faculty.Find(id) is null) return NotFound();
        try { await accounts.DeleteFacultyAsync(id); TempData["Message"] = "Faculty profile deleted."; }
        catch (AcademicRuleException error) { TempData["Error"] = error.Message; return RedirectToAction(nameof(Details), new { id }); }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Import() => View(new FacultyImportPage(null));

    [HttpGet]
    public Task Template(CancellationToken cancellationToken) =>
        CsvExchange.ExportAsync(Response, "faculty-import-template.csv", Header, [], cancellationToken);

    [HttpGet]
    public Task Export(CancellationToken cancellationToken) =>
        CsvExchange.ExportAsync(Response, "faculty.csv", Header, faculty.Profiles().Select(item =>
            new[] { item.Id, item.Name, item.Email, ProfileGenders.Label(item.Gender), item.IsActive.ToString() }), cancellationToken);

    [HttpPost, RequestSizeLimit(34_000_000)]
    public IActionResult Preview(IFormFile? file)
    {
        try
        {
            var parsed = CsvExchange.Parse(file, Header, 100_000, ParseFaculty);
            var candidates = new ImportBatch<FacultyProfile>(parsed.Id, parsed.Total,
                parsed.Rows.Select(item => new ImportRow<FacultyProfile>(item.Line, item.Value.Record())).ToArray(), parsed.Issues);
            var batch = faculty.Import(candidates, commit: false);
            previews.Set(User.FindFirstValue(ClaimTypes.NameIdentifier)!, batch);
            return View("Import", new FacultyImportPage(Review(batch, false)));
        }
        catch (AcademicRuleException error)
        {
            ModelState.AddModelError("", error.Message);
            return View("Import", new FacultyImportPage(null));
        }
    }

    [HttpPost]
    public IActionResult Confirm(Guid batchId)
    {
        var batch = previews.Get<FacultyProfile>(User.FindFirstValue(ClaimTypes.NameIdentifier)!, batchId, consume: true);
        if (batch is null)
        {
            TempData["Error"] = "This preview expired or was already used.";
            return RedirectToAction(nameof(Import));
        }
        return View("Import", new FacultyImportPage(Review(faculty.Import(batch, commit: true), true)));
    }

    private async Task<IActionResult> Save(FacultyInput input, bool editing)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var profile = input.Record();
                if (editing)
                    await accounts.SaveFacultyAsync(profile, editing: true);
                else
                    profile = await accounts.CreateFacultyAsync(profile);
                TempData["Message"] = "Faculty profile saved.";
                return RedirectToAction(nameof(Details), new { id = profile.Id });
            }
            catch (AcademicRuleException error) { ModelState.AddModelError("", error.Message); }
        }
        input.Editing = editing;
        return View("Form", input);
    }

    private static BatchReview Review(ImportBatch<FacultyProfile> batch, bool confirmed) =>
        new(batch.Id, batch.Total, batch.Rows.Count, batch.Issues, confirmed);

    private static FacultyInput ParseFaculty(string[] fields)
    {
        if (!bool.TryParse(fields[4], out var active))
            throw new AcademicRuleException("IsActive must be True or False.");
        try { return new() { Id = fields[0], Name = fields[1], Email = fields[2], Gender = ProfileGenders.Parse(fields[3]), IsActive = active }; }
        catch (FormatException) { throw new AcademicRuleException("Gender must be Female, Male, Other, or Not Specified."); }
    }
}
