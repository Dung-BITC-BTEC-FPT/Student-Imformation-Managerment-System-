using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Sims.Academics;
using Sims.Identity;
using Sims.Models;

namespace Sims.Controllers;

[Authorize(Roles = Roles.Faculty)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MyClassesController(ITermRecords terms, ISectionRecords sectionRecords,
    TimeProvider clock, IClassRecords classes, IAcademicRecords records, IScheduleRecords schedules) : Controller
{
    [HttpGet]
    public IActionResult Index(string? term, Guid? classId)
    {
        var selection = TermSelection.Load(terms, clock, term);
        var faculty = User.TeachingId()!;
        var assigned = selection.Selected is { } current ? sectionRecords.FacultyClasses(faculty, current.Code) : [];
        var group = classId is { } id ? assigned.FirstOrDefault(item => item.Id == id) : null;
        if (classId.HasValue && group is null)
            return Forbid();
        var classIds = assigned.Select(item => item.Id).ToHashSet();
        var subjects = sectionRecords.SectionsForClasses(classIds).Where(item => item.FacultyId == faculty && item.TermCode == selection.Selected?.Code).ToLookup(item => item.ClassId);
        var studentCounts = classes.ClassSizes(classIds, selection.Selected?.Code);
        var names = records.ExportCourses().ToDictionary(item => item.Code, item => item.Title, StringComparer.OrdinalIgnoreCase);
        var today = DateOnly.FromDateTime(BusinessTime.Local(clock.GetUtcNow()));
        var upcoming = selection.Selected is { } chosen ? schedules.Timetable(chosen, facultyId: faculty)
            .Where(item => ScheduleConflictValidator.HasWeekday(today > chosen.StartDate ? today : chosen.StartDate, chosen.LastTeachingDate, item.Meeting.Day))
            .ToLookup(item => item.Section.Section.ClassId) : null;
        var rows = assigned.Select(item => new FacultyClassRow(item,
            subjects[item.Id].Select(section => names.GetValueOrDefault(section.CourseCode, section.CourseCode)).ToArray(),
            studentCounts.GetValueOrDefault(item.Id), upcoming?[item.Id].Count() ?? 0)).ToArray();
        return View("~/Views/Portals/FacultyClasses.cshtml", new FacultyClassPage(selection, assigned, group,
            group is null ? [] : subjects[group.Id].ToArray(), false, rows, names));
    }
}

[Authorize(Roles = Roles.Faculty)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MyStudentsController(ISectionRecords sectionRecords, IAcademicRecords records,
    ITermRecords terms, IClassRecords classes, TimeProvider clock) : Controller
{
    [HttpGet]
    public IActionResult Index(Guid? classId, Guid? sectionId, string? q, int page = 1, string? term = null)
    {
        var faculty = User.TeachingId()!;
        var selection = TermSelection.Load(terms, clock, term);
        var groups = selection.Selected is { } chosen ? sectionRecords.FacultyClasses(faculty, chosen.Code) : [];
        var ids = groups.Select(item => item.Id).ToHashSet();
        var sections = sectionRecords.SectionsForClasses(ids).Where(item => classId is null || item.ClassId == classId)
            .Where(item => item.FacultyId == faculty && item.TermCode == selection.Selected?.Code).ToArray();
        if (classId.HasValue && !groups.Any(item => item.Id == classId) || sectionId.HasValue && !sections.Any(item => item.Id == sectionId))
            return Forbid();
        var students = sectionRecords.FacultyStudents(faculty, classId, sectionId, q, page, ids, selection.Selected?.Code);
        var placements = selection.Selected is { } semester
            ? classes.ClassesForStudents(students.Items.Select(item => item.Id), semester.Code) : null;
        var programs = records.Programs().ToDictionary(item => item.Code, item => item.Name, StringComparer.OrdinalIgnoreCase);
        var courseNames = records.ExportCourses().ToDictionary(item => item.Code, item => item.Title, StringComparer.OrdinalIgnoreCase);
        var rows = students.Items.Select(item => new FacultyStudentRow(item, placements?.GetValueOrDefault(item.Id),
            programs.GetValueOrDefault(item.ProgramCode, item.ProgramCode))).ToArray();
        var subjects = sections.Select(item => new SectionEntry(item, courseNames.GetValueOrDefault(item.CourseCode, item.CourseCode)))
            .OrderBy(item => item.CourseName).ThenBy(item => item.Section.Code).ToArray();
        return View("~/Views/Portals/MyStudents.cshtml", new FacultyStudentsPage(new(rows, students.Number, students.HasNext),
            groups, subjects, classId, sectionId, q, selection));
    }

    [HttpGet]
    public IActionResult Details(string id)
    {
        if (!sectionRecords.CanTeachStudent(User.TeachingId()!, id))
            return Forbid();
        if (records.FindStudent(id) is not { } student)
            return NotFound();
        var program = records.Programs().FirstOrDefault(item => item.Code == student.ProgramCode);
        return View("~/Views/Portals/FacultyStudent.cshtml", new FacultyStudentProfile(student, program?.Name ?? student.ProgramCode));
    }
}

[Authorize(Roles = Roles.Faculty)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class FacultyResultsController(ITermRecords terms, ISectionRecords sectionRecords, IAcademicRecords records,
    IAcademicResults results, UserManager<SimsUser> users, TimeProvider clock) : Controller
{
    [HttpGet]
    public IActionResult Index(string? term, Guid? classId)
    {
        var selection = TermSelection.Load(terms, clock, term);
        var faculty = User.TeachingId()!;
        var assigned = selection.Selected is { } current ? sectionRecords.FacultyClasses(faculty, current.Code) : [];
        var group = classId is { } id ? assigned.FirstOrDefault(item => item.Id == id) : null;
        if (classId.HasValue && group is null)
            return Forbid();
        return View("~/Views/Portals/FacultyClasses.cshtml", new FacultyClassPage(selection, assigned, group,
            group is null ? [] : sectionRecords.SectionsForClasses([group.Id]).Where(item => item.FacultyId == faculty && item.TermCode == selection.Selected?.Code).ToArray(), true,
            CourseNames: records.ExportCourses().ToDictionary(item => item.Code, item => item.Title, StringComparer.OrdinalIgnoreCase)));
    }

    [HttpGet]
    public IActionResult Details(Guid id, int page = 1)
    {
        if (sectionRecords.FindSection(id) is not { } section)
            return NotFound();
        if (section.FacultyId != User.TeachingId())
            return Forbid();
        var roster = sectionRecords.SectionRoster(id, page);
        var grades = results.RosterResults(id, roster.Items.Select(item => item.Id));
        return View("~/Views/Portals/FacultySection.cshtml", new FacultySection(section,
            records.FindCourse(section.CourseCode)?.Title ?? section.CourseCode,
            new(roster.Items.Select(item => new FacultyStudent(item, grades.GetValueOrDefault(item.Id))).ToArray(), roster.Number, roster.HasNext)));
    }

    [HttpGet]
    public IActionResult Result(Guid id, string studentId)
    {
        if (!CanGrade(id, studentId)) return Forbid();
        var current = results.FindResult(id, studentId);
        return View("~/Views/Portals/ResultForm.cshtml", new ResultInput
        { SectionId = id, StudentId = studentId, Grade = current?.Result, Remarks = current?.Remarks });
    }

    [HttpPost]
    public IActionResult Result([FromRoute] Guid id, ResultInput input)
    {
        if (!CanGrade(id, input.StudentId)) return Forbid();
        input.SectionId = id;
        if (ModelState.IsValid)
        {
            try
            {
                results.SaveResult(id, input.StudentId, User.TeachingId()!, input.Grade!.Value, input.Remarks?.Trim() ?? "", users.GetUserId(User));
                TempData["Message"] = "Academic result saved.";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (AcademicRuleException error) { ModelState.AddModelError("", error.Message); }
        }
        return View("~/Views/Portals/ResultForm.cshtml", input);
    }

    private bool CanGrade(Guid id, string studentId) => sectionRecords.FindSection(id)?.FacultyId == User.TeachingId()
        && sectionRecords.IsEnrolled(id, studentId);
}
