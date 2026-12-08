using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Sims.Academics;
using Sims.Identity;
using Sims.Models;

namespace Sims.Controllers;

[Authorize(Roles = Roles.Student)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class LearningController(ITermRecords terms, ISectionRecords sectionRecords, IAcademicRecords records, IAcademicResults results,
    UserManager<SimsUser> users, TimeProvider clock, IClassRecords classes, IScheduleRecords scheduling, AccountAdministration accounts) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Courses(string? term, int page = 1)
    {
        var student = await LinkedStudentAsync();
        if (student is null)
            return View("~/Views/Profile/Unlinked.cshtml");
        var selection = TermSelection.Load(terms, clock, term);
        var sections = selection.Selected is { } current ? sectionRecords.SectionsFor(current, page, studentId: student.Id) : null;
        if (sections is null)
            return View("~/Views/Portals/Classes.cshtml", new PortalClasses(selection, null));
        var names = (await accounts.FacultyOptionsAsync(false)).ToDictionary(item => item.Id, item => item.Name);
        var lessonCounts = scheduling.MeetingsForSections(sections.Items.Select(item => item.Section.Id).ToHashSet()).ToLookup(item => item.SectionId);
        var courses = sections.Items.Select(item => new StudentClassCourse(item.Section, item.CourseName,
            names.GetValueOrDefault(item.Section.FacultyId), lessonCounts[item.Section.Id].Count())).ToArray();
        return View("~/Views/Portals/Classes.cshtml", new PortalClasses(selection, new(courses, sections.Number, sections.HasNext)));
    }

    [HttpGet]
    public async Task<IActionResult> Classes(string? term)
    {
        var student = await LinkedStudentAsync();
        if (student is null)
            return View("~/Views/Profile/Unlinked.cshtml");
        var selection = TermSelection.Load(terms, clock, term);
        if (!string.IsNullOrEmpty(term) && selection.Selected is null)
            return NotFound();
        var group = selection.Selected is { } selected ? classes.ClassForStudent(student.Id, selected.Code) : null;
        var sections = group is null ? [] : sectionRecords.SectionsForClasses([group.Id]).Where(item => item.TermCode == selection.Selected!.Code).ToArray();
        var names = (await accounts.FacultyOptionsAsync(false)).ToDictionary(item => item.Id, item => item.Name);
        var program = group is null ? null : records.Programs().FirstOrDefault(item => item.Code == group.ProgramCode)?.Name;
        return View("~/Views/Portals/MyClass.cshtml", new StudentClassPage(selection, group, program,
            group is null ? 0 : classes.ClassSizes([group.Id]).GetValueOrDefault(group.Id), sections.Select(item => new StudentClassCourse(item,
                records.FindCourse(item.CourseCode)?.Title ?? item.CourseCode, names.GetValueOrDefault(item.FacultyId))).ToArray()));
    }

    [HttpGet]
    public async Task<IActionResult> Results(int page = 1)
    {
        var student = await LinkedStudentAsync();
        return student is null ? View("~/Views/Profile/Unlinked.cshtml")
            : View("~/Views/Portals/Results.cshtml", new ResultsPage(student, results.ResultsFor(student.Id, page)));
    }

    private async Task<Student?> LinkedStudentAsync() =>
        (await users.GetUserAsync(User))?.StudentId is { } id ? records.FindStudent(id) : null;
}


