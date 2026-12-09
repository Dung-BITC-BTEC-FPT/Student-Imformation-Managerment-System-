using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sims.Academics;
using Sims.Application;
using Sims.Identity;
using Sims.Models;

namespace Sims.Controllers;

[Authorize(Roles = Roles.Administrator)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentsController(IAcademicRecords records, AccountAdministration accounts, IClassRecords classes, ISectionRecords sectionRecords,
    UserManager<SimsUser> users, ITermRecords terms, DashboardWorkQuery work, TimeProvider clock, IStudentRecordService studentService) : Controller
{
    [HttpGet]
    public IActionResult Index(string? q, int page = 1, string? program = null, bool? isActive = null, string? unassignedTerm = null,
        Guid? group = null, ProfileGender? gender = null)
    {
        var term = unassignedTerm is null ? null : terms.FindTerm(unassignedTerm);
        if (unassignedTerm is not null && term is null)
            return NotFound();
        ViewData["UnassignedTerm"] = term;
        var selected = term ?? TermSelection.Load(terms, clock, null).Selected;
        var groups = selected is null ? [] : classes.Classes(selected.Code);
        var filterIds = group is { } id && selected is not null
            ? classes.StudentsInClasses(new HashSet<Guid> { id }, selected.Code)
            : null;
        var students = records.FindStudents(q, page, program, isActive, term is null ? null : work.PlacementScope(term), gender, filterIds);
        var current = selected is null ? new Dictionary<string, StudentClass>()
            : classes.ClassesForStudents(students.Items.Select(item => item.Id), selected.Code);
        return View(new StudentList(students, q,
            new ManagementFilters(records.Programs().ToDictionary(item => item.Code, item => item.Name,
                StringComparer.OrdinalIgnoreCase), program, isActive, "Active", "Inactive"), groups, current, group, gender));
    }

    [HttpGet]
    public IActionResult Create() => StudentForm(new StudentInput(), null);

    [HttpPost]
    public IActionResult Create(StudentInput input) => Save(input, null);

    [HttpGet]
    public IActionResult Edit(string id)
    {
        var student = records.FindStudent(id);
        if (student is null)
            return NotFound();
        return StudentForm(new StudentInput
        {
            Id = student.Id, Name = student.Name, Email = student.Email, BirthDate = student.BirthDate, Gender = student.Gender,
            ProgramCode = student.ProgramCode, AcademicRecord = student.AcademicRecord, IsActive = student.IsActive
        }, student);
    }

    [HttpPost]
    public IActionResult Edit([FromRoute] string id, StudentInput input)
    {
        var existing = records.FindStudent(id);
        if (existing is null)
            return NotFound();
        return string.Equals(existing.Id, input.Id, StringComparison.OrdinalIgnoreCase) ? Save(input, existing) : BadRequest();
    }

    private IActionResult Save(StudentInput input, Student? existing)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var student = input.ToRecord();
                if (existing is null)
                    records.Register(student);
                else
                    records.UpdateStudent(student);
                TempData["Message"] = existing is null ? "Student registered." : "Student record updated.";
                return RedirectToAction(nameof(Details), new { id = student.Id });
            }
            catch (AcademicRuleException error)
            {
                ModelState.AddModelError("", error.Message);
            }
        }

        return StudentForm(input, existing);
    }

    private IActionResult StudentForm(StudentInput input, Student? existing)
    {
        input.IsEditing = existing is not null;
        input.Programs = records.Programs().Where(item => item.IsActive
            || item.Code.Equals(existing?.ProgramCode, StringComparison.OrdinalIgnoreCase)).ToArray();
        return View("Create", input);
    }

    [HttpGet]
    public async Task<IActionResult> Details(string id, int page = 1)
    {
        var student = records.FindStudent(id);
        if (student is null)
            return NotFound();
        var account = await users.Users.AsNoTracking().Where(item => item.StudentId == student.Id).Select(item => item.Email).SingleOrDefaultAsync();
        return View(StudentPage.Build(records, classes, sectionRecords, student, page, canAssign: true, TermSelection.Load(terms, clock, null).Selected)
            with { LinkedEmail = account });
    }

    [HttpGet]
    public IActionResult Delete(string id) => records.FindStudent(id) is { } student
        ? View("ConfirmRecordDeletion", new RecordDeletion("student", $"{student.Id} · {student.Name}", student.Id,
            nameof(Delete), Url.Action(nameof(Details), new { id = student.Id }),
            "A student with a linked account, course assignments, class enrollments or academic history cannot be deleted."))
        : NotFound();

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] string id)
    {
        try
        {
            await accounts.DeleteStudentAsync(id);
            TempData["Message"] = "Student permanently deleted.";
            return RedirectToAction(nameof(Index));
        }
        catch (AcademicRuleException error)
        {
            TempData["Error"] = error.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    [HttpGet]
    public IActionResult Results(string id, [FromServices] IAcademicResults results, int page = 1)
    {
        var student = records.FindStudent(id);
        return student is null ? NotFound() : View("~/Views/Portals/Results.cshtml",
            new ResultsPage(student, results.ResultsFor(student.Id, page)));
    }

}

[Authorize(Roles = Roles.Student)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ProfileController(IAcademicRecords records, UserManager<SimsUser> users, IClassRecords classes, ISectionRecords sectionRecords,
    ITermRecords terms, TimeProvider clock) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        var user = await users.GetUserAsync(User);
        var student = user?.StudentId is { } id ? records.FindStudent(id) : null;
        return student is null ? View("Unlinked") : View("~/Views/Students/Details.cshtml",
            StudentPage.Build(records, classes, sectionRecords, student, page, canAssign: false, TermSelection.Load(terms, clock, null).Selected));
    }
}

internal static class StudentPage
{
    public static StudentDetails Build(IAcademicRecords records, IClassRecords classes, ISectionRecords sectionRecords, Student student, int page,
        bool canAssign, Term? term)
    {
        var program = records.Programs().FirstOrDefault(program =>
            string.Equals(program.Code, student.ProgramCode, StringComparison.OrdinalIgnoreCase));
        return new(student, program?.Name ?? student.ProgramCode, sectionRecords.CoursesForStudent(student.Id, page), canAssign,
            classes.MembershipHistory(student.Id), term is null ? null : classes.ClassForStudent(student.Id, term.Code));
    }
}

