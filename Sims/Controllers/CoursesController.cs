using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sims.Academics;
using Sims.Identity;
using Sims.Models;

namespace Sims.Controllers;

[Authorize(Roles = Roles.Administrator + "," + Roles.Faculty)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CoursesController(ICourseRecords records, IProgramRecords programs, IClassRecords classes) : Controller
{
    [HttpGet]
    public IActionResult Index(string? q, int page = 1, string? program = null, bool? isActive = null, Guid? setupClassId = null, bool setup = false)
    {
        if (!User.IsInRole(Roles.Administrator))
            return RedirectToAction("Index", "MyClasses");
        if (setupClassId is { } id && SetSetupContext(id, setup) is { } group)
            program = group.ProgramCode;
        return View(new CourseList(records.FindCourses(q, page, program, isActive: isActive), q,
            new ManagementFilters(programs.Programs().ToDictionary(item => item.Code, item => item.Name,
                StringComparer.OrdinalIgnoreCase), program, isActive, "Open", "Closed")));
    }

    [Authorize(Roles = Roles.Administrator)]
    [HttpGet]
    public IActionResult Details(string id)
    {
        var course = records.FindCourse(id);
        if (course is null)
            return NotFound();
        var program = programs.Programs().FirstOrDefault(item => item.Code.Equals(course.ProgramCode, StringComparison.OrdinalIgnoreCase));
        return View(new CourseDetails(course, program?.Name ?? course.ProgramCode));
    }

    [Authorize(Roles = Roles.Administrator)]
    [HttpGet]
    public IActionResult Create(Guid? setupClassId = null, bool setup = false)
    {
        var group = setupClassId is { } id ? SetSetupContext(id, setup) : null;
        return View("Form", new CourseInput { Programs = ProgramsFor(null), ProgramCode = group?.ProgramCode ?? "" });
    }

    [Authorize(Roles = Roles.Administrator)]
    [HttpPost]
    public IActionResult Create(CourseInput input, Guid? setupClassId = null, bool setup = false)
    {
        var group = setupClassId is { } id ? SetSetupContext(id, setup) : null;
        return Save(input, editing: false, group, setup);
    }

    [Authorize(Roles = Roles.Administrator)]
    [HttpGet]
    public IActionResult Edit(string id)
    {
        var course = records.FindCourse(id);
        return course is null ? NotFound() : View("Form", new CourseInput
        {
            Code = course.Code, Title = course.Title, ProgramCode = course.ProgramCode, IsActive = course.IsActive,
            IsEditing = true, Programs = ProgramsFor(course.ProgramCode)
        });
    }

    [Authorize(Roles = Roles.Administrator)]
    [HttpPost]
    public IActionResult Edit(string id, CourseInput input)
    {
        var existing = records.FindCourse(id);
        if (existing is null)
            return NotFound();
        if (!string.Equals(existing.Code, input.Code, StringComparison.Ordinal))
            return BadRequest();
        return Save(input, editing: true);
    }

    [Authorize(Roles = Roles.Administrator)]
    [HttpGet]
    public IActionResult Delete(string id) => records.FindCourse(id) is { } course
        ? View("ConfirmRecordDeletion", new RecordDeletion("course", $"{course.Code} · {course.Title}", course.Code,
            nameof(Delete), Url.Action(nameof(Details), new { id = course.Code }),
            "A course with class sections or student assignments cannot be deleted."))
        : NotFound();

    [Authorize(Roles = Roles.Administrator)]
    [HttpPost, ActionName(nameof(Delete))]
    public IActionResult DeleteConfirmed([FromRoute] string id)
    {
        try
        {
            records.DeleteCourse(id);
            TempData["Message"] = "Course permanently deleted.";
            return RedirectToAction(nameof(Index));
        }
        catch (AcademicRuleException error)
        {
            TempData["Error"] = error.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    private IActionResult Save(CourseInput input, bool editing, StudentClass? group = null, bool setup = false)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var course = new Course(input.Code.ToUpperInvariant(), input.Title.Trim(),
                    input.ProgramCode.ToUpperInvariant(), input.IsActive);
                if (editing)
                    records.UpdateCourse(course);
                else
                    records.AddCourse(course);

                TempData["Message"] = editing ? "Course updated." : "Course added.";
                if (group is not null)
                    return RedirectToAction("Create", "Sections", new { term = group.TermCode, classId = group.Id, setup });
                return RedirectToAction(nameof(Index));
            }
            catch (AcademicRuleException error)
            {
                ModelState.AddModelError("", error.Message);
            }
        }

        input.IsEditing = editing;
        input.Programs = ProgramsFor(editing ? records.FindCourse(input.Code)?.ProgramCode : null);
        return View("Form", input);
    }

    private Sims.Academics.AcademicProgram[] ProgramsFor(string? current) => programs.Programs()
        .Where(item => item.IsActive || item.Code.Equals(current, StringComparison.OrdinalIgnoreCase)).ToArray();

    private StudentClass? SetSetupContext(Guid id, bool setup)
    {
        var group = classes.FindClass(id);
        ViewData["SetupClass"] = group;
        ViewData["Setup"] = setup;
        return group;
    }
}
