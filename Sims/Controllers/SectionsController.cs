using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sims.Academics;
using Sims.Application;
using Sims.Identity;
using Sims.Models;

namespace Sims.Controllers;

[Authorize(Roles = Roles.Administrator)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SectionsController(ITermRecords terms, ISectionRecords sectionRecords, IScheduleRecords scheduling, ICourseRecords academics,
    TimeProvider clock, AccountAdministration accounts, IClassRecords classes, ClassWorkspaceQuery workspace,
    IAcademicResults results) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? term, int page = 1, Guid? classId = null, string? q = null, string? facultyId = null)
    {
        var selection = TermSelection.Load(terms, clock, term);
        if (!string.IsNullOrEmpty(term) && selection.Selected is null)
            return NotFound();

        ViewData["Classes"] = selection.Selected is { } selected ? classes.Classes(selected.Code) : [];
        ViewData["ClassId"] = classId;
        ViewData["Query"] = q;
        ViewData["FacultyId"] = facultyId;
        var teachers = await accounts.FacultyOptionsAsync(activeOnly: false);
        ViewData["Teachers"] = teachers;
        ViewData["TeacherNames"] = teachers.ToDictionary(item => item.Id, item => item.Name);
        var subjects = selection.Selected is { } chosen
            ? sectionRecords.SectionsFor(chosen, page, facultyId: string.IsNullOrWhiteSpace(facultyId) ? null : facultyId, classId: classId, query: q) : null;
        var items = subjects?.Items ?? [];
        ViewData["ClassSizes"] = classes.ClassSizes(items.Select(item => item.Section.ClassId).ToHashSet());
        ViewData["LessonCounts"] = scheduling.MeetingsForSections(items.Select(item => item.Section.Id).ToHashSet())
            .GroupBy(item => item.SectionId).ToDictionary(group => group.Key, group => group.Count());
        return View(new SectionsPage(selection, subjects));
    }

    [HttpGet]
    public Task<IActionResult> Create(string? term, Guid? classId, bool setup = false) => SectionForm(term, classId, setup);

    [HttpPost]
    public async Task<IActionResult> Create(string? term, Guid classId, List<SectionChoice> rows, bool setup = false, string? submit = null)
    {
        var group = classes.FindClass(classId);
        if (group is null || term is null || !classes.Classes(term).Any(item => item.Id == group.Id))
            return BadRequest();
        var selected = rows.Where(item => item.Selected).ToArray();
        if (selected.Length == 0 || selected.Any(item => item.Code is null || !System.Text.RegularExpressions.Regex.IsMatch(item.Code, @"^[A-Za-z0-9_-]{2,30}$")))
            ModelState.AddModelError("", "Select at least one subject and enter a valid Subject Assignment Code for each selection.");
        if (selected.Any(item => string.IsNullOrWhiteSpace(item.FacultyId)))
            ModelState.AddModelError("", "Choose an active teacher for each selected subject.");
        if (ModelState.IsValid)
        {
            var sections = selected.Select(item => new Section(Guid.NewGuid(), item.Code!.ToUpperInvariant(), term,
                item.CourseCode, item.FacultyId!, group.Id)).ToArray();
            try
            {
                await accounts.WithActiveFacultyIdsAsync(sections.Select(item => item.FacultyId), () => sectionRecords.AddSections(classId, sections));
                TempData["Message"] = "Subject assignments saved.";
                if (!setup && submit is null && sections.Length == 1)
                    return RedirectToAction(nameof(Details), new { id = sections[0].Id });
                var selectedTerm = group.StartTermCode == term ? null : term;
                return setup && submit == "continue" ? RedirectToAction("ArrangeTimetable", "Classes", new { id = classId, term = selectedTerm })
                    : RedirectToAction("Details", "Classes", new { id = classId, term = selectedTerm, tab = setup ? "overview" : "sections" });
            }
            catch (AcademicRuleException error) { ModelState.AddModelError("", error.Message); }
        }
        return await SectionForm(term, classId, setup, rows);
    }

    private async Task<IActionResult> SectionForm(string? term, Guid? classId, bool setup, IReadOnlyList<SectionChoice>? submitted = null)
    {
        var group = classId is { } id ? classes.FindClass(id) : null;
        term ??= group?.TermCode;
        if ((classId.HasValue && (group is null || term is null || !classes.Classes(term).Any(item => item.Id == group.Id))) || (setup && group is null))
            return BadRequest();
        var existing = group is null ? [] : (await workspace.LoadAsync([group], term))[0].Subjects;
        var configured = existing.Select(item => item.Section.CourseCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var courses = group is null ? [] : academics.ExportCourses().Where(item => item.IsActive
            && item.ProgramCode.Equals(group.ProgramCode, StringComparison.OrdinalIgnoreCase) && !configured.Contains(item.Code)).ToArray();
        var rows = courses.Select(item => submitted?.FirstOrDefault(row => string.Equals(row.CourseCode, item.Code, StringComparison.OrdinalIgnoreCase))
                ?? new SectionChoice { CourseCode = item.Code, Code = (group!.Code + "-" + item.Code)[..Math.Min(30, group.Code.Length + 1 + item.Code.Length)] })
            .ToArray();
        return View("Create", new SectionCreation(terms.Terms(), term is null ? [] : classes.Classes(term),
            term, group, rows, await accounts.ActiveFacultyAsync(), existing,
            courses.ToDictionary(item => item.Code, item => item.Title, StringComparer.OrdinalIgnoreCase), setup));
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, int page = 1, bool setup = false)
    {
        var section = sectionRecords.FindSection(id);
        if (section is null || terms.FindTerm(section.TermCode) is not { } term)
            return NotFound();

        var faculty = (await accounts.FacultyOptionsAsync(activeOnly: false)).FirstOrDefault(item => item.Id == section.FacultyId);
        ViewData["Faculty"] = await accounts.ActiveFacultyAsync();
        ViewData["Class"] = classes.FindClass(section.ClassId);
        ViewData["StudentCount"] = classes.ClassSizes([section.ClassId]).GetValueOrDefault(section.ClassId);
        ViewData["Teacher"] = faculty?.Name ?? faculty?.Email;
        ViewData["TeacherActive"] = faculty?.IsActive;
        ViewData["Results"] = results.SummaryForSections(new HashSet<Guid> { id });
        ViewData["Setup"] = setup;
        return View(new SectionPage(section, academics.FindCourse(section.CourseCode)?.Title ?? section.CourseCode,
            term, faculty?.Email, scheduling.MeetingsFor(id), sectionRecords.SectionRoster(id, page)));
    }

    [HttpGet]
    public IActionResult DeleteSection(Guid id) => sectionRecords.FindSection(id) is { } section
        ? View("ConfirmRecordDeletion", new RecordDeletion("class section", $"{section.Code} · {section.TermCode}", id.ToString(),
            nameof(DeleteSection), Url.Action(nameof(Details), new { id }),
            "A class section with weekly meetings or academic results cannot be deleted."))
        : NotFound();

    [HttpPost, ActionName(nameof(DeleteSection))]
    public IActionResult DeleteSectionConfirmed([FromRoute] Guid id)
    {
        if (sectionRecords.FindSection(id) is not { } section)
            return NotFound();
        try
        {
            sectionRecords.DeleteSection(id);
            TempData["Message"] = "Class section permanently deleted.";
            return RedirectToAction(nameof(Index), new { term = section.TermCode });
        }
        catch (AcademicRuleException error)
        {
            TempData["Error"] = error.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    [HttpPost]
    public IActionResult Rename([FromRoute] Guid id, SectionCodeInput input, bool setup = false)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Use 2 to 30 letters, numbers, hyphens, or underscores for the section code.";
            return RedirectToAction(nameof(Details), new { id, setup });
        }
        return UpdateSection(id, () => sectionRecords.RenameSection(id, input.Code.ToUpperInvariant()), "Subject Assignment Code updated.", setup);
    }

    [HttpPost]
    public async Task<IActionResult> SetFaculty([FromRoute] Guid id, string facultyId, bool setup = false)
    {
        if (sectionRecords.FindSection(id) is null)
            return NotFound();

        try
        {
            await accounts.WithActiveFacultyIdsAsync([facultyId], () => sectionRecords.SetSectionFaculty(id, facultyId));
            TempData["Message"] = "Faculty assignment updated.";
        }
        catch (AcademicRuleException error)
        {
            TempData["Error"] = error.Message;
        }
        return RedirectToAction(nameof(Details), new { id, setup });
    }

    private IActionResult UpdateSection(Guid id, Action update, string message, bool setup)
    {
        if (sectionRecords.FindSection(id) is null)
            return NotFound();
        try
        {
            update();
            TempData["Message"] = message;
        }
        catch (AcademicRuleException error)
        {
            TempData["Error"] = error.Message;
        }
        return RedirectToAction(nameof(Details), new { id, setup });
    }
}



