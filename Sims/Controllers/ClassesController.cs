using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sims.Academics;
using Sims.Application;
using Sims.Identity;
using Sims.Infrastructure;
using Sims.Models;

namespace Sims.Controllers;

[Authorize(Roles = Roles.Administrator)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ClassesController(IClassRecords classes, IAcademicRecords records, ITermRecords terms, ClassWorkspaceQuery workspace,
    CsvAssessmentRepository assessments) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? term, string? program, string? q, string? studentId, string? progress, ClassStatus? status)
    {
        if (string.IsNullOrWhiteSpace(term)) term = null;
        if (term is not null)
        {
            if (terms.FindTerm(term) is not { } chosen) return NotFound();
            term = chosen.Code;
        }
        if (studentId is not null)
        {
            if (records.FindStudent(studentId) is not { IsActive: true } student)
                return NotFound();
            program = student.ProgramCode;
            ViewData["RosterStudent"] = student;
        }
        var rows = await workspace.LoadAsync(classes.Classes(term, program, q).Where(item => status is null || item.Status == status).ToArray(), term);
        ViewData["Progress"] = progress;
        ViewData["ClassStatus"] = status;
        return View(new ClassDirectory(rows.Where(item => progress switch
        {
            "complete" => item.Progress.NextStep is null,
            "incomplete" => item.Progress.NextStep.HasValue && !item.Progress.TeacherReview,
            "review" => item.Progress.TeacherReview,
            _ => true
        }).ToArray(), terms.Terms(), records.Programs(), term, program, q));
    }

    [HttpGet]
    public IActionResult Create(string? term) => Form(new ClassInput
    {
        TermCode = term ?? (terms.Terms() is [var only] ? only.Code : "")
    }, null, setup: false);

    [HttpPost]
    public IActionResult Create(ClassInput input, string? submit) => Save(input, null, submit, setup: submit == "continue");

    [HttpGet]
    public IActionResult Edit(Guid id, bool setup = false) => classes.FindClass(id) is { } item ? Form(new ClassInput
    {
        Code = item.Code, Name = item.Name, ProgramCode = item.ProgramCode, TermCode = item.TermCode
    }, id, setup) : NotFound();

    [HttpPost]
    public IActionResult Edit([FromRoute] Guid id, ClassInput input, string? submit, bool setup = false) =>
        classes.FindClass(id) is null ? NotFound() : Save(input, id, submit, setup);

    [HttpGet]
    public Task<IActionResult> Details(Guid id, string tab = "overview", string? q = null, int page = 1, string? studentId = null, string? term = null) =>
        Workspace(id, tab, q, page, studentId, setup: false, term);

    [HttpGet]
    public Task<IActionResult> SetupStudents(Guid id) => Workspace(id, "students", null, 1, null, setup: true);

    [HttpGet]
    public async Task<IActionResult> AssignStudents(Guid? id, string? term, string? studentId = null)
    {
        ViewData["AssignmentClasses"] = classes.Classes().Where(item => item.Status == ClassStatus.Active).ToArray();
        if (id is not { } classId) return View();
        if (classes.FindClass(classId) is not { Status: ClassStatus.Active }) return NotFound();
        return await Workspace(classId, "students", null, 1, studentId, setup: false, term, assigning: true);
    }

    [HttpGet]
    public Task<IActionResult> ArrangeTimetable(Guid id, string? term = null) => Workspace(id, "schedule", null, 1, null, setup: true, term);

    private async Task<IActionResult> Workspace(Guid id, string tab, string? q, int page, string? studentId, bool setup, string? term = null, bool assigning = false)
    {
        var group = classes.FindClass(id);
        if (group is null)
            return NotFound();
        if (tab is not ("overview" or "students" or "sections" or "schedule" or "assessment"))
            return NotFound();
        var start = terms.FindTerm(group.StartTermCode);
        var choices = start is null ? [] : terms.Terms().Where(item => item.StartDate >= start.StartDate).ToArray();
        var selected = choices.FirstOrDefault(item => item.Code.Equals(term ?? group.StartTermCode, StringComparison.OrdinalIgnoreCase));
        if (selected is null) return NotFound();
        if (ViewData["Picker"] is null && tab == "students" && studentId is not null)
        {
            var student = records.FindStudent(studentId);
            if (student is not { IsActive: true } || !student.ProgramCode.Equals(group.ProgramCode, StringComparison.OrdinalIgnoreCase)
                || classes.ClassForStudent(student.Id, selected.Code) is not null)
                ModelState.AddModelError("", "This student is no longer eligible for the selected class.");
            else
                ViewData["Picker"] = new StudentPicker(group.ProgramCode, selected.Code, [student]);
        }
        var summary = (await workspace.LoadAsync([group], selected.Code))[0];
        if (tab == "assessment")
        {
            var admin = new AssessmentActor("", null, true);
            ViewData["AssignmentCount"] = assessments.List(admin, selected.Code, id, null, null).Count;
            ViewData["GradeCount"] = assessments.Grades(admin, selected.Code, id, null, null, null).Count;
        }
        ViewData["Setup"] = setup;
        var view = assigning ? nameof(AssignStudents) : setup ? (tab == "students" ? nameof(SetupStudents) : nameof(ArrangeTimetable)) : nameof(Details);
        return View(view, new ClassPage(summary, tab == "students" && !setup ? classes.ClassRoster(id, page, q, selected.Code) : new([], 1, false),
            tab, q, selected.Code, choices));
    }

    [HttpGet]
    public IActionResult EligibleStudents(string? program, string? term, string? q, int page = 1)
    {
        if (string.IsNullOrWhiteSpace(program) || string.IsNullOrWhiteSpace(term) || terms.FindTerm(term) is null)
            return Json(new { items = Array.Empty<object>(), number = 1, hasPrevious = false, hasNext = false });
        var found = classes.EligibleStudents(program, term, q, page);
        return Json(new { items = found.Items.Select(item => new { item.Id, item.Name }), found.Number, found.HasPrevious, found.HasNext });
    }

    [HttpPost]
    public async Task<IActionResult> AddStudents([FromRoute] Guid id, string[] studentIds, bool setup = false, string? submit = null, string? term = null, bool assigning = false)
    {
        var group = classes.FindClass(id);
        if (group is null) return NotFound();
        try
        {
            classes.AddClassStudents(id, studentIds, term);
            TempData["Message"] = "Students added to the class.";
            if (assigning) return RedirectToAction(nameof(AssignStudents), new { id, term });
            if (setup && submit == "continue")
                return RedirectToAction("Create", "Sections", new { term = group.TermCode, classId = id, setup = true });
            return RedirectToAction(nameof(Details), new { id, term, tab = setup ? "overview" : "students" });
        }
        catch (AcademicRuleException error)
        {
            ModelState.AddModelError("", error.Message);
            ViewData["Picker"] = new StudentPicker(group.ProgramCode, term ?? group.StartTermCode,
                studentIds.Distinct(StringComparer.OrdinalIgnoreCase).Select(records.FindStudent).OfType<Student>().ToArray());
            return assigning ? await AssignStudents(id, term) : await Workspace(id, "students", null, 1, null, setup, term);
        }
    }

    [HttpPost]
    public IActionResult RemoveStudent([FromRoute] Guid id, string studentId) => ChangeRoster(id,
        () => classes.RemoveClassStudent(id, studentId), "Student removed from the class.");

    [HttpGet]
    public IActionResult Transfer(Guid id, string studentId)
    {
        if (classes.FindClass(id) is not { } source || records.FindStudent(studentId) is not { } student
            || !classes.MembershipHistory(studentId).Any(item => item.Class.Id == id && item.EndTermCodeExclusive.Length == 0))
            return NotFound();
        return View(new TransferStudentPage(source, student,
            classes.Classes(program: source.ProgramCode).Where(item => item.Id != id && item.Status == ClassStatus.Active).ToArray(), terms.Terms()));
    }

    [HttpPost]
    public IActionResult Transfer([FromRoute] Guid id, string studentId, Guid destination, string term) =>
        ChangeRoster(id, () => classes.TransferStudent(id, destination, studentId, term), "Class transfer saved.", term);

    [HttpPost]
    public IActionResult Complete([FromRoute] Guid id, string? term)
    {
        if (classes.FindClass(id) is null) return NotFound();
        classes.CompleteClass(id);
        TempData["Message"] = "Class marked as completed.";
        return RedirectToAction(nameof(Details), new { id, term });
    }

    [HttpGet]
    public IActionResult Delete(Guid id) => classes.FindClass(id) is { } item
        ? View("ConfirmRecordDeletion", new RecordDeletion("class", $"{item.Code} · {item.Name}", id.ToString(),
            nameof(Delete), Url.Action(nameof(Details), new { id }), "A class with students or sections cannot be deleted.")) : NotFound();

    [HttpPost, ActionName(nameof(Delete))]
    public IActionResult DeleteConfirmed([FromRoute] Guid id)
    {
        try
        {
            classes.DeleteClass(id);
            TempData["Message"] = "Class permanently deleted.";
            return RedirectToAction(nameof(Index));
        }
        catch (AcademicRuleException error)
        {
            TempData["Error"] = error.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    private IActionResult Save(ClassInput input, Guid? id, string? submit, bool setup)
    {
        if (ModelState.IsValid)
        {
            var actualId = id ?? Guid.NewGuid();
            try
            {
                classes.SaveClass(new(actualId, input.Code.ToUpperInvariant(), input.Name.Trim(), input.ProgramCode, input.TermCode),
                    id.HasValue, submit is null ? input.StudentIds : []);
                TempData["Message"] = id.HasValue ? "Class updated." : "Class created.";
                return RedirectToAction(setup && submit == "continue" ? nameof(SetupStudents) : nameof(Details), new { id = actualId });
            }
            catch (AcademicRuleException error) { ModelState.AddModelError("", error.Message); }
        }
        return Form(input, id, setup);
    }

    private IActionResult Form(ClassInput input, Guid? id, bool setup)
    {
        ViewData["ClassId"] = id;
        ViewData["Terms"] = terms.Terms();
        ViewData["Programs"] = records.Programs().Where(item => item.IsActive || item.Code == input.ProgramCode).ToArray();
        ViewData["Setup"] = setup;
        return View("Form", input);
    }

    private IActionResult ChangeRoster(Guid id, Action change, string message, string? term = null)
    {
        if (classes.FindClass(id) is null)
            return NotFound();
        try { change(); TempData["Message"] = message; }
        catch (AcademicRuleException error) { TempData["Error"] = error.Message; }
        return RedirectToAction(nameof(Details), new { id, term, tab = "students" });
    }
}
