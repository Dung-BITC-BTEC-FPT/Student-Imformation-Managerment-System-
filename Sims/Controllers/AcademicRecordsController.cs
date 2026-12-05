using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sims.Academics;
using Sims.Identity;
using Sims.Models;

namespace Sims.Controllers;

[Authorize(Roles = Roles.Administrator)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AcademicRecordsController(IAcademicResults results, IAcademicRecords records,
    IClassRecords classes, ITermRecords terms, ISectionRecords sectionRecords) : Controller
{
    [HttpGet]
    public IActionResult Index(string? q, string? term, Guid? classId, string? course, ResultGrade? grade, int page = 1)
    {
        if (!ModelState.IsValid) return BadRequest();
        var filter = new AcademicResultFilter(q, term, classId, course, grade);
        var groups = classes.Classes(term);
        if (classId.HasValue && !groups.Any(item => item.Id == classId))
            return BadRequest();
        var scope = classId is { } id ? groups.Where(item => item.Id == id) : groups;
        var subjectSections = string.IsNullOrEmpty(term) && classId is null ? null
            : sectionRecords.SectionsForClasses(scope.Select(item => item.Id).ToHashSet());
        var available = subjectSections?.Select(item => item.CourseCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var courses = records.ExportCourses().Where(item => available is null || available.Contains(item.Code)).ToArray();
        var chosen = classId is not null && course is not null
            ? subjectSections?.SingleOrDefault(item => string.Equals(item.CourseCode, course, StringComparison.OrdinalIgnoreCase)) : null;
        if (chosen is not null && grade is null)
        {
            var students = classes.ClassRoster(chosen.ClassId, page, q, chosen.TermCode);
            var grades = results.RosterResults(chosen.Id, students.Items.Select(item => item.Id));
            var roster = new Page<FacultyStudent>(students.Items.Select(item => new FacultyStudent(item, grades.GetValueOrDefault(item.Id))).ToArray(),
                students.Number, students.HasNext);
            return View(new AcademicResultsDirectory(new([], page, false), filter, terms.Terms(), groups, courses,
                new(chosen, courses.FirstOrDefault(item => item.Code == chosen.CourseCode)?.Title ?? chosen.CourseCode), roster));
        }
        return View(new AcademicResultsDirectory(results.SearchResults(filter, page), filter, terms.Terms(), groups, courses));
    }

    [HttpGet]
    public IActionResult Details(Guid id, string studentId)
    {
        var student = records.FindStudent(studentId);
        var section = sectionRecords.FindSection(id);
        var result = results.FindResult(id, studentId);
        if (student is null || section is null || result is null)
            return NotFound();
        return View(new ResultsPage(student, new([new(result, new(section,
            records.FindCourse(section.CourseCode)?.Title ?? section.CourseCode))], 1, false)));
    }
}
