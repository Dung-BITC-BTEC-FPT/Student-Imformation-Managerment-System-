using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Sims.Academics;
using Sims.Application;
using Sims.Identity;
using Sims.Models;

namespace Sims.Controllers;

[Authorize(Roles = Roles.Administrator)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DataExportController(IAcademicRecords records, IClassRecords classes, IStudentReportService reports) : Controller
{
    private static readonly string[] CourseHeader = ["Code", "Title", "ProgramCode", "IsActive"];
    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet]
    public IActionResult StudentReport(string format)
    {
        if (format is not ("pdf" or "excel"))
            return BadRequest("Supported formats are pdf and excel.");
        try
        {
            var file = reports.Generate(format);
            return File(file.Content, file.ContentType, file.FileName);
        }
        catch (AcademicRuleException error)
        {
            TempData["Error"] = error.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public Task ExportStudents(CancellationToken cancellationToken) =>
        CsvExchange.ExportAsync(Response, "students.csv", DataImportController.StudentHeader, records.ExportStudents().Select(student =>
            new[] { student.Id, student.Name, student.Email, ProfileGenders.Label(student.Gender), student.BirthDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                student.ProgramCode, student.AcademicRecord, student.IsActive.ToString() }), cancellationToken);

    [HttpGet]
    public Task ExportCourses(CancellationToken cancellationToken) =>
        CsvExchange.ExportAsync(Response, "courses.csv", CourseHeader, records.ExportCourses().Select(course =>
            new[] { course.Code, course.Title, course.ProgramCode, course.IsActive.ToString() }), cancellationToken);

    [HttpGet]
    public Task ExportPrograms(CancellationToken cancellationToken) =>
        CsvExchange.ExportAsync(Response, "programs.csv", ["Code", "Name", "IsActive"], records.Programs().Select(program =>
            new[] { program.Code, program.Name, program.IsActive.ToString() }), cancellationToken);

    [HttpGet]
    public Task ExportClasses(CancellationToken cancellationToken) =>
        CsvExchange.ExportAsync(Response, "classes.csv", ["Id", "Code", "Name", "ProgramCode", "StartTermCode", "Status"],
            classes.Classes().Select(group => new[] { group.Id.ToString(), group.Code, group.Name, group.ProgramCode,
                group.StartTermCode, group.Status.ToString() }), cancellationToken);

}
