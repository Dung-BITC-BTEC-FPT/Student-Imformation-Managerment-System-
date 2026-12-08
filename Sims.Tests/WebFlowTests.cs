using System.Net;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Claims;
using System.Text.RegularExpressions;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sims.Academics;
using Sims.Identity;
using Sims.Infrastructure;
using Xunit.Abstractions;

namespace Sims.Tests;

public sealed class SqlServerFactAttribute : FactAttribute
{
    public const string EnvironmentVariable = "SIMS_TEST_SQL_CONNECTION";

    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(EnvironmentVariable)))
            Skip = $"Set {EnvironmentVariable} to run the SQL Server and HTTPS integration tests.";
    }
}

public sealed class WebFlowTests(ITestOutputHelper output)
{
    private static readonly Regex AntiForgeryToken = new(
        """name="__RequestVerificationToken"[^>]*value="([^"]+)""", RegexOptions.Compiled);

    [SqlServerFact]
    public async Task AttendanceUsesTheLessonRosterAndProtectsEachRole()
    {
        await using var server = await TestServer.StartAsync();
        var day = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(-1);
        server.Terms.AddTerm(new("ATTERM", "Attendance test", day.AddDays(-10), day.AddDays(14)));
        server.Records.AddCourse(new("AT101", "Attendance subject", "IT", true));
        server.Records.Register(new("AT01", "First attendee", "at01@example.test", new(2007, 1, 1), "IT", ""));
        server.Records.Register(new("AT02", "Second attendee", "at02@example.test", new(2007, 2, 1), "IT", ""));
        var group = Guid.NewGuid();
        server.Classes.SaveClass(new(group, "ATCLASS", "Attendance class", "IT", "ATTERM"), false, ["AT01", "AT02"]);
        var teacher = await server.CreateLinkedFacultyAsync("TEACH-ATT");
        var stranger = await server.CreateUserAsync(Roles.Faculty);
        var section = new Section(Guid.NewGuid(), "ATCLASS-AT101", "ATTERM", "AT101", "TEACH-ATT", group);
        server.Sections.AddSection(section);
        var lesson = new ClassMeeting(Guid.NewGuid(), section.Id, day.DayOfWeek, new(7, 15), new(9, 15), "Room A");
        server.Schedule.SaveMeeting(lesson);

        using var faculty = server.NewBrowser();
        using var other = server.NewBrowser();
        using var student = server.NewBrowser();
        using var administrator = server.NewBrowser();
        using var signFaculty = await Login(faculty, teacher);
        using var signOther = await Login(other, stranger);
        using var signStudent = await Login(student, await server.CreateUserAsync(Roles.Student, "AT01"));
        using var signAdmin = await Login(administrator, await server.CreateUserAsync(Roles.Administrator));
        var sheet = $"/Attendance/Sheet/{lesson.Id}?date={day:yyyy-MM-dd}";
        var form = await faculty.GetStringAsync(sheet);
        Assert.Contains("First attendee", form);
        Assert.Contains("Second attendee", form);
        var revision = Regex.Match(form, """name="revision" value="([^"]+)""").Groups[1].Value;
        Assert.NotEmpty(revision);
        var submitted = new Dictionary<string, string>
        {
            ["date"] = day.ToString("yyyy-MM-dd"),
            ["revision"] = revision,
            ["marks[0].StudentId"] = "AT01",
            ["marks[0].Status"] = "Present",
            ["marks[1].StudentId"] = "AT02",
            ["marks[1].Status"] = "Absent"
        };
        var save = $"/Attendance/Save/{lesson.Id}";
        using var forged = await PostForm(faculty, save, new(submitted) { ["marks[1].StudentId"] = "FAKE" }, sheet);
        Assert.Contains("every student", await faculty.GetStringAsync(sheet));
        using var outOfScope = await PostForm(other, save, new(submitted), "/Attendance");
        Assert.DoesNotContain("Attendance subject", await other.GetStringAsync($"/Attendance?term=ATTERM&date={day:yyyy-MM-dd}"));
        Assert.DoesNotContain("attendance-present", await student.GetStringAsync("/Attendance?term=ATTERM"));
        using var marked = await PostForm(faculty, save, new(submitted), sheet);
        Assert.Equal(HttpStatusCode.Redirect, marked.StatusCode);
        var personal = await student.GetStringAsync("/Attendance?term=ATTERM");
        Assert.Contains("attendance-present", personal);
        Assert.DoesNotContain("attendance-absent", personal);
        await AssertDenied(student, sheet);
        Assert.Contains("Second attendee", await administrator.GetStringAsync(sheet));
        using var stale = await PostForm(administrator, save, new(submitted), sheet);
        Assert.Contains("sheet changed", await administrator.GetStringAsync(sheet));
        Assert.Throws<AcademicRuleException>(() => server.Schedule.RemoveMeeting(section.Id, lesson.Id));
        Assert.Throws<AcademicRuleException>(() => server.Classes.RemoveClassStudent(group, "AT01"));
    }

    [SqlServerFact]
    public async Task GuidedSetupPersistsEachStepAndReturnsToTheClass()
    {
        await using var server = await TestServer.StartAsync();
        server.Terms.AddTerm(new("UXTERM", "Setup term", new(2027, 1, 1), new(2027, 6, 1)));
        server.Records.AddCourse(new("UX101", "Setup programming", "IT", true));
        server.Records.AddCourse(new("UX102", "Setup databases", "IT", true));
        server.Records.Register(new("UX01", "Eligible student", "ux01@example.test", new(2004, 1, 1), "IT", ""));
        server.Records.Register(new("UX02", "Out of program", "ux02@example.test", new(2004, 1, 1), "BUS", ""));
        var facultyEmail = await server.CreateUserAsync(Roles.Faculty);
        var teacher = await server.AccountIdAsync(facultyEmail);
        using var admin = server.NewBrowser();
        using var signin = await Login(admin, await server.CreateUserAsync(Roles.Administrator));
        Assert.Equal(HttpStatusCode.Redirect, signin.StatusCode);
        var values = new Dictionary<string, string>
        {
            ["Code"] = "UXCLASS",
            ["Name"] = "Guided class",
            ["ProgramCode"] = "IT",
            ["TermCode"] = "UXTERM",
            ["submit"] = "continue",
            ["StudentIds"] = "UX01"
        };
        using var created = await PostForm(admin, "/Classes/Create?term=UXTERM", values);
        var group = Assert.Single(server.Classes.Classes("UXTERM"));
        var page = $"/Classes/Details/{group.Id}";
        var rosterPage = $"/Classes/SetupStudents/{group.Id}";
        Assert.Equal(rosterPage, created.Headers.Location?.OriginalString);
        Assert.Equal(0, server.Classes.ClassSizes([group.Id]).GetValueOrDefault(group.Id));
        var before = server.CsvHashes();
        Assert.Contains("Assign Students", await admin.GetStringAsync(page));
        Assert.DoesNotContain("Arrange Timetable", await admin.GetStringAsync("/Classes/Create"));
        Assert.Contains("Setup incomplete", await admin.GetStringAsync("/Classes?term=UXTERM"));
        Assert.Equal(before, server.CsvHashes());
        using var secondClass = await PostForm(admin, "/Classes/Create", new(values) { ["Code"] = "UXEXIT", ["submit"] = "exit" });
        var exitGroup = server.Classes.Classes("UXTERM").Single(item => item.Code == "UXEXIT");
        Assert.Equal($"/Classes/Details/{exitGroup.Id}", secondClass.Headers.Location?.OriginalString);
        var eligible = await admin.GetStringAsync("/Classes/EligibleStudents?program=IT&term=UXTERM");
        Assert.Contains("UX01", eligible);
        Assert.DoesNotContain("UX02", eligible);

        var rosterPost = $"/Classes/AddStudents/{group.Id}?setup=true";
        using var wrongStudent = await PostForm(admin, rosterPost, new() { ["StudentIds"] = "UX02", ["submit"] = "continue" }, rosterPage);
        Assert.Contains("Choose active students", await wrongStudent.Content.ReadAsStringAsync());
        using var students = await PostForm(admin, rosterPost, new() { ["StudentIds"] = "UX01", ["submit"] = "continue" }, rosterPage);
        Assert.Equal(HttpStatusCode.Redirect, students.StatusCode);
        Assert.Equal(1, server.Classes.ClassSizes([group.Id]).GetValueOrDefault(group.Id));
        Assert.Contains("setup=true", students.Headers.Location?.OriginalString, StringComparison.OrdinalIgnoreCase);
        var sections = students.Headers.Location!.OriginalString;
        var assignments = new Dictionary<string, string>
        {
            ["rows[0].Selected"] = "true",
            ["rows[0].CourseCode"] = "UX101",
            ["rows[0].Code"] = "UX-101",
            ["rows[0].FacultyId"] = teacher,
            ["rows[1].CourseCode"] = "UX102",
            ["rows[1].Code"] = "UX-102",
            ["rows[1].FacultyId"] = teacher,
            ["submit"] = "continue"
        };
        using var missingTeacher = await PostForm(admin, sections, new(assignments) { ["rows[0].FacultyId"] = "" });
        Assert.Contains("Choose an active teacher", await missingTeacher.Content.ReadAsStringAsync());
        using var invalidCode = await PostForm(admin, sections, new(assignments) { ["rows[0].Code"] = "??" });
        Assert.Contains("valid Subject Assignment Code", await invalidCode.Content.ReadAsStringAsync());
        using var assigned = await PostForm(admin, sections, assignments);
        var arrange = $"/Classes/ArrangeTimetable/{group.Id}";
        Assert.Equal(arrange, assigned.Headers.Location?.OriginalString);
        var subject = Assert.Single(server.Sections.SectionsForClasses([group.Id]));
        Assert.Equal("UX101", subject.CourseCode);
        server.Terms.AddTerm(new("UXPAST", "Past setup term", new(2020, 1, 1), new(2020, 5, 1)));
        var completedClass = Guid.NewGuid();
        server.Classes.SaveClass(new(completedClass, "PAST-CLASS", "Past class", "BUS", "UXPAST"), false, []);
        server.Classes.CompleteClass(completedClass);
        var dashboard = await admin.GetStringAsync("/?term=UXTERM");
        Assert.Contains("Hello, Admin", dashboard);
        Assert.Contains("Weekly Schedule", dashboard);
        Assert.DoesNotContain("Needs Attention", dashboard);
        Assert.DoesNotContain("PAST-CLASS", dashboard);
        Assert.Contains("Students without a class", await admin.GetStringAsync("/Students?unassignedTerm=UXTERM"));
        Assert.DoesNotContain("Out of program", await admin.GetStringAsync("/Students?unassignedTerm=UXTERM"));
        using var duplicate = await PostForm(admin, sections, assignments);
        Assert.Equal(HttpStatusCode.OK, duplicate.StatusCode);
        Assert.Single(server.Sections.SectionsForClasses([group.Id]));

        var create = $"/Timetable/CreateSchedule?term=UXTERM&classId={group.Id}&sectionId={subject.Id}&origin=setup";
        var form = await admin.GetStringAsync(create);
        Assert.Contains("Setup programming", form);
        Assert.DoesNotContain("<select id=\"ClassId\"", form);
        var lesson = new Dictionary<string, string>
        {
            ["TermCode"] = "UXTERM",
            ["ClassId"] = group.Id.ToString(),
            ["SectionId"] = subject.Id.ToString(),
            ["Day"] = "Monday",
            ["Start"] = "09:00",
            ["End"] = "10:00",
            ["Room"] = "Room A"
        };
        using var external = await PostForm(admin, "/Timetable/CreateSchedule?origin=https%3A%2F%2Fexample.test", lesson, create);
        Assert.Equal(HttpStatusCode.BadRequest, external.StatusCode);
        Assert.Empty(server.Schedule.MeetingsFor(subject.Id));
        using var saved = await PostForm(admin, create, lesson);
        Assert.Equal(arrange, saved.Headers.Location?.OriginalString);
        Assert.Contains("Finish Setup", await admin.GetStringAsync(arrange));
        Assert.Contains("Setup complete", await admin.GetStringAsync(page));
        await server.WithAccountsAsync(accounts => accounts.SetActiveAsync(teacher, false));
        Assert.Contains("Needs review", await admin.GetStringAsync(page));
        Assert.Contains("Weekly Schedule", await admin.GetStringAsync("/?term=UXTERM"));
        Assert.Single(server.Schedule.MeetingsFor(subject.Id));

        using var student = server.NewBrowser();
        using var studentSignIn = await Login(student, await server.CreateUserAsync(Roles.Student, "UX01"));
        Assert.Equal(HttpStatusCode.Redirect, studentSignIn.StatusCode);
        await AssertDenied(student, page);
    }

    [SqlServerFact]
    public async Task FacultyDirectoryShowsDistinctAssignedProgramsAndProtectsFacultyData()
    {
        await using var server = await TestServer.StartAsync();
        var assignedEmail = await server.CreateUserAsync(Roles.Faculty, fullName: "Faculty Directory Example");
        var assignedId = await server.AccountIdAsync(assignedEmail);
        var unassignedEmail = await server.CreateUserAsync(Roles.Faculty);
        server.Terms.AddTerm(new("FACDIR", "Directory term", new(2027, 1, 1), new(2027, 5, 1)));
        server.Records.AddCourse(new("FD101", "Programming", "IT", true));
        server.Records.AddCourse(new("FD102", "Databases", "IT", true));
        server.Records.AddCourse(new("FD201", "Marketing", "BUS", true));
        var it = Guid.NewGuid();
        var business = Guid.NewGuid();
        server.Classes.SaveClass(new(it, "FD-IT", "IT class", "IT", "FACDIR"), false, []);
        server.Classes.SaveClass(new(business, "FD-BUS", "Business class", "BUS", "FACDIR"), false, []);
        server.Sections.AddSections(it, [
            new(Guid.NewGuid(), "FD-IT-1", "FACDIR", "FD101", assignedId, it),
            new(Guid.NewGuid(), "FD-IT-2", "FACDIR", "FD102", assignedId, it)]);
        server.Sections.AddSections(business, [new(Guid.NewGuid(), "FD-BUS-1", "FACDIR", "FD201", assignedId, business)]);
        await server.WithAccountsAsync(accounts => accounts.SetActiveAsync(assignedId, false));

        using var admin = server.NewBrowser();
        var adminEmail = await server.CreateUserAsync(Roles.Administrator);
        using var adminLogin = await Login(admin, adminEmail);
        Assert.Equal(HttpStatusCode.Redirect, adminLogin.StatusCode);
        Assert.Contains("href=\"/Faculty\"", await admin.GetStringAsync("/"));
        var assigned = await admin.GetStringAsync($"/Faculty?q={assignedId}&isActive=false");
        Assert.Contains(assignedId, assigned);
        Assert.Contains("Faculty Directory Example", assigned);
        Assert.Contains(assignedEmail, assigned);
        Assert.Contains("<td>Faculty</td>", assigned);
        Assert.Contains("Business Administration, Information Technology", assigned);
        Assert.Contains(">Inactive</span>", assigned);
        Assert.DoesNotContain(unassignedEmail, assigned);
        var unassigned = await admin.GetStringAsync($"/Faculty?q={Uri.EscapeDataString(unassignedEmail)}&isActive=true");
        Assert.Contains(unassignedEmail, unassigned);
        Assert.Contains(">Unassigned</span>", unassigned);
        Assert.Contains("<td>Not provided</td>", unassigned);

        using var faculty = server.NewBrowser();
        using var facultyLogin = await Login(faculty, unassignedEmail);
        Assert.Equal(HttpStatusCode.Redirect, facultyLogin.StatusCode);
        Assert.DoesNotContain("href=\"/Faculty\"", await faculty.GetStringAsync("/"));
        await AssertDenied(faculty, "/Faculty");

        server.Records.Register(new("FDSTUDENT", "Directory test student", "fdstudent@example.test", new(2004, 1, 1), "IT", ""));
        using var student = server.NewBrowser();
        using var studentLogin = await Login(student, await server.CreateUserAsync(Roles.Student, "FDSTUDENT"));
        Assert.Equal(HttpStatusCode.Redirect, studentLogin.StatusCode);
        await AssertDenied(student, "/Faculty");
    }

    [SqlServerFact]
    public async Task OneClassSharesMultipleStudentsAcrossSectionsCreatedInOneRequest()
    {
        await using var server = await TestServer.StartAsync();
        server.Terms.AddTerm(new("JOIN", "Shared term", new(2027, 1, 1), new(2027, 5, 1)));
        server.Records.Register(new("R01", "First roster student", "r01@example.test", new(2004, 1, 1), "IT", ""));
        server.Records.Register(new("R02", "Second roster student", "r02@example.test", new(2004, 1, 1), "IT", ""));
        server.Records.AddCourse(new("RIT1", "Programming", "IT", true));
        server.Records.AddCourse(new("RIT2", "Data", "IT", true));
        var firstFaculty = await server.AccountIdAsync(await server.CreateUserAsync(Roles.Faculty));
        var secondFaculty = await server.AccountIdAsync(await server.CreateUserAsync(Roles.Faculty));
        using var admin = server.NewBrowser();
        using var login = await Login(admin, await server.CreateUserAsync(Roles.Administrator));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        using var create = await PostForm(admin, "/Classes/Create", new()
        {
            ["Code"] = "JOIN-A",
            ["Name"] = "Shared roster",
            ["ProgramCode"] = "IT",
            ["TermCode"] = "JOIN",
            ["StudentIds[0]"] = "R01",
            ["StudentIds[1]"] = "R02"
        });
        Assert.Equal(HttpStatusCode.Redirect, create.StatusCode);
        var group = Assert.Single(server.Classes.Classes("JOIN"));
        var route = $"/Sections/Create?term=JOIN&classId={group.Id}";
        var form = new Dictionary<string, string>
        {
            ["rows[0].Selected"] = "true",
            ["rows[0].Code"] = "RIT1-A",
            ["rows[0].CourseCode"] = "RIT1",
            ["rows[0].FacultyId"] = firstFaculty,
            ["rows[1].Selected"] = "true",
            ["rows[1].Code"] = "RIT2-A",
            ["rows[1].CourseCode"] = "RIT2",
            ["rows[1].FacultyId"] = secondFaculty
        };
        using var batch = await PostForm(admin, route, form);
        Assert.Equal(HttpStatusCode.Redirect, batch.StatusCode);
        Assert.Contains("Subject assignments saved.", await admin.GetStringAsync(batch.Headers.Location));
        var sections = server.Sections.SectionsForClasses([group.Id]);
        Assert.Equal(2, sections.Count);
        Assert.All(sections, section => Assert.Equal(new[] { "R01", "R02" },
            server.Sections.SectionRoster(section.Id, 1).Items.Select(item => item.Id)));
        using var duplicate = await PostForm(admin, route, form, tokenPath: "/Classes/Create");
        Assert.Contains("already has a section", await duplicate.Content.ReadAsStringAsync());
        Assert.Equal(2, server.Sections.SectionsForClasses([group.Id]).Count);
    }

    [SqlServerFact]
    public async Task AdministratorCanDeleteUnlinkedAcademicRecordsInDependencyOrder()
    {
        await using var server = await TestServer.StartAsync();
        server.Records.SaveProgram(new("TEMP", "Temporary program"), editing: false);
        server.Records.Register(new("TMP01", "Temporary student", "temporary@example.test", new(2004, 1, 1), "TEMP", ""));
        server.Records.Register(new("KEEP01", "Student with history", "history@example.test", new(2004, 1, 1), "IT", "Previous result"));
        server.Records.AddCourse(new("TMPIT", "Temporary course", "TEMP", true));
        var facultyEmail = await server.CreateUserAsync(Roles.Faculty);
        var studentEmail = await server.CreateUserAsync(Roles.Student, "TMP01");
        using var admin = server.NewBrowser();
        using var login = await Login(admin, await server.CreateUserAsync(Roles.Administrator));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.Contains("/UserAccounts?role=Faculty", await admin.GetStringAsync("/Faculty"));

        await CheckDelete("/Students/Delete/TMP01", "linked sign-in account");
        await CheckDelete("/Students/Delete/KEEP01", "academic results or academic history");
        await CheckDelete("/Programs/Delete/TEMP", "still has students, courses or classes");


        using var term = await PostForm(admin, "/Terms/CreateTerm", new()
        {
            ["Code"] = "TMPTERM",
            ["Name"] = "Temporary term",
            ["StartDate"] = "2027-01-11",
            ["EndDate"] = "2027-05-01"
        });
        Assert.Equal(HttpStatusCode.Redirect, term.StatusCode);
        var classId = await CreateGroup(admin, "TMPTERM", "TEMP", "TMPCL", "TMP01");
        var sectionId = await CreateSection(admin, "TMPTERM", classId, "TMP-A", "TMPIT", await server.AccountIdAsync(facultyEmail));
        await CheckDelete("/Courses/Delete/TMPIT", "still has class sections");
        await CheckDelete("/Terms/DeleteTerm/TMPTERM", "classes before deleting the term");
        await CheckDelete($"/Classes/Delete/{classId}", "student enrollments and sections");
        const string meetingPath = "/Timetable/CreateSchedule";
        using var meeting = await PostForm(admin, meetingPath, new()
        {
            ["TermCode"] = "TMPTERM",
            ["ClassId"] = classId.ToString(),
            ["SectionId"] = sectionId.ToString(),
            ["Day"] = "Monday",
            ["Start"] = "09:00",
            ["End"] = "10:00",
            ["Room"] = "Room A"
        });
        Assert.Equal(HttpStatusCode.Redirect, meeting.StatusCode);
        await CheckDelete($"/Sections/DeleteSection/{sectionId}", "weekly meetings before deleting");
        var meetingId = Assert.Single(server.Schedule.MeetingsFor(sectionId)).Id;
        using var unschedule = await PostForm(admin, $"/Timetable/RemoveMeeting/{sectionId}", new() { ["meetingId"] = meetingId.ToString() }, tokenPath: meetingPath);
        Assert.Equal(HttpStatusCode.Redirect, unschedule.StatusCode);
        await CheckDelete($"/Sections/DeleteSection/{sectionId}", "Class section permanently deleted.");
        using var account = await PostForm(admin, $"/UserAccounts/Delete/{await server.AccountIdAsync(studentEmail)}", [], tokenPath: "/UserAccounts");
        Assert.Equal(HttpStatusCode.Redirect, account.StatusCode);
        await CheckDelete("/Students/Delete/TMP01", "class memberships");
        using var removal = await PostForm(admin, $"/Classes/RemoveStudent/{classId}", new() { ["studentId"] = "TMP01" }, tokenPath: $"/Classes/Details/{classId}?tab=students");
        Assert.Equal(HttpStatusCode.Redirect, removal.StatusCode);
        await CheckDelete($"/Classes/Delete/{classId}", "Class permanently deleted.");
        await CheckDelete("/Terms/DeleteTerm/TMPTERM", "Academic term permanently deleted.");
        await CheckDelete("/Students/Delete/TMP01", "Student permanently deleted.");
        await CheckDelete("/Courses/Delete/TMPIT", "Course permanently deleted.");
        await CheckDelete("/Programs/Delete/TEMP", "Academic program permanently deleted.");

        Assert.Null(server.Records.FindStudent("TMP01"));
        Assert.NotNull(server.Records.FindStudent("KEEP01"));
        Assert.Null(server.Records.FindCourse("TMPIT"));
        Assert.DoesNotContain(server.Records.Programs(), program => program.Code == "TEMP");

        async Task CheckDelete(string path, string message)
        {
            using var result = await PostForm(admin, path, []);
            Assert.Equal(HttpStatusCode.Redirect, result.StatusCode);
            Assert.Contains(message, await admin.GetStringAsync(result.Headers.Location));
        }
    }

    [SqlServerFact]
    public async Task AdministratorDeletesSignInAccountsAndPreservesAcademicRecords()
    {
        await using var server = await TestServer.StartAsync();
        server.Records.Register(new("DEL01", "Student to retain", "retained@example.test", new(2004, 5, 20), "IT", ""));
        server.Records.AddCourse(new("DELIT", "Programming", "IT", true));
        var adminEmail = await server.CreateUserAsync(Roles.Administrator);
        var studentEmail = await server.CreateUserAsync(Roles.Student, "DEL01");
        var facultyEmail = await server.CreateUserAsync(Roles.Faculty);
        var replacementEmail = await server.CreateUserAsync(Roles.Faculty);
        var studentId = await server.AccountIdAsync(studentEmail);
        var facultyId = await server.AccountIdAsync(facultyEmail);

        using var admin = server.NewBrowser();
        using var student = server.NewBrowser();
        using var adminLogin = await Login(admin, adminEmail);
        using var studentLogin = await Login(student, studentEmail);
        Assert.Equal(HttpStatusCode.Redirect, adminLogin.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, studentLogin.StatusCode);
        var confirmationPath = $"/UserAccounts/ConfirmDelete/{studentId}";
        Assert.Contains(studentEmail, await admin.GetStringAsync(confirmationPath));
        using var csrfRequired = await admin.PostAsync($"/UserAccounts/Delete/{studentId}", null);
        Assert.Equal(HttpStatusCode.BadRequest, csrfRequired.StatusCode);
        using var forbidden = await PostForm(student, $"/UserAccounts/Delete/{studentId}", [], tokenPath: "/Account/Settings");
        Assert.Contains("/Account/Denied", forbidden.Headers.Location?.ToString());
        using var keepAdmin = await PostForm(admin, $"/UserAccounts/Delete/{await server.AccountIdAsync(adminEmail)}", [], tokenPath: "/UserAccounts");
        Assert.Contains("Choose a Student or Faculty account.", await admin.GetStringAsync(keepAdmin.Headers.Location));

        using var deletedStudent = await PostForm(admin, $"/UserAccounts/Delete/{studentId}", [], tokenPath: confirmationPath);
        var studentIndex = await admin.GetStringAsync(deletedStudent.Headers.Location);
        Assert.Contains("Account permanently deleted.", studentIndex);
        Assert.DoesNotContain(studentEmail, studentIndex);
        Assert.NotNull(server.Records.FindStudent("DEL01"));
        using var revoked = await student.GetAsync("/Account/Settings");
        Assert.Equal(HttpStatusCode.Redirect, revoked.StatusCode);
        Assert.Contains("/Account/Login", revoked.Headers.Location?.ToString());
        Assert.Contains("DEL01", await admin.GetStringAsync("/UserAccounts/PickStudent?q=DEL01"));

        using var term = await PostForm(admin, "/Terms/CreateTerm", new()
        {
            ["Code"] = "DELTERM",
            ["Name"] = "Deletion term",
            ["StartDate"] = "2027-01-11",
            ["EndDate"] = "2027-05-01"
        });
        Assert.Equal(HttpStatusCode.Redirect, term.StatusCode);
        var classId = await CreateGroup(admin, "DELTERM", "IT", "DELCL", "DEL01");
        var sectionId = await CreateSection(admin, "DELTERM", classId, "DEL-A", "DELIT", facultyId);
        var details = $"/Sections/Details/{sectionId}";
        Assert.Contains("DELIT", await admin.GetStringAsync("/Students/Details/DEL01"));
        using var blocked = await PostForm(admin, $"/UserAccounts/Delete/{facultyId}", [], tokenPath: "/UserAccounts");
        Assert.Contains("Reassign this account", await admin.GetStringAsync(blocked.Headers.Location));
        using var reassigned = await PostForm(admin, $"/Sections/SetFaculty/{sectionId}", new() { ["facultyId"] = await server.AccountIdAsync(replacementEmail) }, tokenPath: details);
        Assert.Equal(HttpStatusCode.Redirect, reassigned.StatusCode);
        using var deletedFaculty = await PostForm(admin, $"/UserAccounts/Delete/{facultyId}", [], tokenPath: "/UserAccounts");
        Assert.Contains("Account permanently deleted.", await admin.GetStringAsync(deletedFaculty.Headers.Location));
        Assert.Contains(replacementEmail, await admin.GetStringAsync(details));
    }

    [SqlServerFact]
    public async Task AdministratorCanRegisterStudentsManageCoursesAndAssignEligibleCourse()
    {
        await using var server = await TestServer.StartAsync();
        using var browser = server.NewBrowser();
        browser.DefaultRequestHeaders.AcceptLanguage.ParseAdd("vi-VN");
        var signInPage = await browser.GetStringAsync("/Account/Login");
        Assert.Contains("<html lang=\"en\">", signInPage);
        Assert.Contains(">Sign in</h1>", signInPage);
        Assert.Contains(">Email address</label>", signInPage);
        Assert.Contains("aria-label=\"Show password\"", signInPage);
        Assert.DoesNotContain("Forgot password", signInPage, StringComparison.OrdinalIgnoreCase);
        using var formerRecovery = await browser.GetAsync("/Account/ForgotPassword");
        Assert.Equal(HttpStatusCode.NotFound, formerRecovery.StatusCode);
        using var formerReset = await browser.PostAsync("/Account/ResetPassword", new FormUrlEncodedContent([]));
        Assert.Equal(HttpStatusCode.NotFound, formerReset.StatusCode);

        using var login = await Login(browser, await server.CreateUserAsync(Roles.Administrator));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.StartsWith("__Host-Sims=", login.Headers.GetValues("Set-Cookie").First(cookie =>
            cookie.StartsWith("__Host-Sims=", StringComparison.Ordinal)));
        Assert.Contains("secure", string.Join(" ", login.Headers.GetValues("Set-Cookie")), StringComparison.OrdinalIgnoreCase);

        var studentForm = await browser.GetStringAsync("/Students/Create");
        Assert.Contains(">Register a student</h1>", studentForm);
        Assert.Contains(">Information Technology</option>", studentForm);
        using var registration = await PostForm(browser, "/Students/Create", new()
        {
            ["Id"] = "SV01",
            ["Name"] = "Sinh viên HTTP",
            ["Email"] = "sv01@example.test",
            ["BirthDate"] = "2004-05-20",
            ["ProgramCode"] = "IT",
            ["AcademicRecord"] = "Chuyển ngành"
        });
        Assert.Equal(HttpStatusCode.Redirect, registration.StatusCode);
        Assert.Equal(new DateOnly(2004, 5, 20), server.Records.FindStudent("SV01")?.BirthDate);
        var studentDetails = await browser.GetStringAsync(registration.Headers.Location);
        Assert.Contains("Student registered.", studentDetails);
        Assert.Contains("20 May 2004", studentDetails);

        using var course = await PostForm(browser, "/Courses/Create", new()
        {
            ["Code"] = "IT01",
            ["Title"] = "Object Oriented Programming",
            ["ProgramCode"] = "IT",
            ["IsActive"] = "true"
        });
        Assert.Equal(HttpStatusCode.Redirect, course.StatusCode);

        server.Records.AddCourse(new("BUS01", "Marketing", "BUS", true));
        server.Terms.AddTerm(new("CATTERM", "Catalog term", new(2027, 1, 11), new(2027, 5, 1)));
        var classId = await CreateGroup(browser, "CATTERM", "IT", "CATCL", "SV01");
        var createPath = $"/Sections/Create?term=CATTERM&classId={classId}";
        var picker = await browser.GetStringAsync(createPath);
        Assert.Contains("IT01", picker);
        Assert.DoesNotContain("BUS01", picker);
        var facultyId = await server.AccountIdAsync(await server.CreateUserAsync(Roles.Faculty));
        using var wrongProgram = await PostForm(browser, createPath, new()
        {
            ["rows[0].Selected"] = "true",
            ["rows[0].Code"] = "BUS-A",
            ["rows[0].CourseCode"] = "BUS01",
            ["rows[0].FacultyId"] = facultyId
        });
        Assert.Contains("Choose open courses", await wrongProgram.Content.ReadAsStringAsync());
        await CreateSection(browser, "CATTERM", classId, "IT-A", "IT01", facultyId);
        Assert.Contains("Object Oriented Programming", await browser.GetStringAsync("/Students/Details/SV01"));

        using var edited = await PostForm(browser, "/Courses/Edit/IT01", new()
        {
            ["Code"] = "IT01",
            ["Title"] = "Advanced C Sharp",
            ["ProgramCode"] = "IT",
            ["IsActive"] = "false"
        });
        Assert.Equal(HttpStatusCode.Redirect, edited.StatusCode);
        Assert.False(server.Records.FindCourse("IT01")?.IsActive);
        Assert.Contains("Advanced C Sharp", await browser.GetStringAsync("/Students/Details/SV01"));
        var existingAssignments = await browser.GetStringAsync(createPath);
        Assert.Contains("Advanced C Sharp", existingAssignments);
        Assert.DoesNotMatch("name=\"rows\\[\\d+\\]\\.CourseCode\" value=\"IT01\"", existingAssignments);
        Assert.Contains("Advanced C Sharp", await browser.GetStringAsync("/Courses?program=IT&isActive=false"));
        Assert.Contains("Advanced C Sharp", await browser.GetStringAsync("/Courses/Details/IT01"));

        using var program = await PostForm(browser, "/Programs/Create", new()
        {
            ["Code"] = "SCI",
            ["Name"] = "Science",
            ["IsActive"] = "true"
        });
        Assert.Equal(HttpStatusCode.Redirect, program.StatusCode);
        var input = new Dictionary<string, string>
        {
            ["Id"] = "SV01",
            ["Name"] = "Updated Student",
            ["Email"] = "updated@example.test",
            ["BirthDate"] = "2004-05-20",
            ["ProgramCode"] = "SCI",
            ["AcademicRecord"] = "Retained history",
            ["IsActive"] = "false"
        };
        using var invalid = await PostForm(browser, "/Students/Edit/SV01", input);
        Assert.Contains("Remove this student", await invalid.Content.ReadAsStringAsync());
        Assert.Equal("IT", server.Records.FindStudent("SV01")?.ProgramCode);
        using var removed = await PostForm(browser, $"/Classes/RemoveStudent/{classId}", new() { ["studentId"] = "SV01" }, tokenPath: $"/Classes/Details/{classId}?tab=students");
        Assert.Equal(HttpStatusCode.Redirect, removed.StatusCode);
        using var studentEdit = await PostForm(browser, "/Students/Edit/SV01", input);
        Assert.Equal(HttpStatusCode.Redirect, studentEdit.StatusCode);
        Assert.Contains("Updated Student", await browser.GetStringAsync("/Students?program=SCI&isActive=false"));
        Assert.DoesNotContain("Updated Student", await browser.GetStringAsync("/Students?program=SCI&isActive=true"));
        using var close = await PostForm(browser, "/Programs/Edit/SCI", new()
        {
            ["Code"] = "SCI",
            ["Name"] = "Science",
            ["IsActive"] = "false"
        });
        Assert.Equal(HttpStatusCode.Redirect, close.StatusCode);
        Assert.DoesNotContain(">Science</option>", await browser.GetStringAsync("/Students/Create"));
    }

    [SqlServerFact]
    public async Task StudentSeesOnlyLinkedProfileAndFacultyCannotManageRecords()
    {
        await using var server = await TestServer.StartAsync();
        server.Records.Register(new("SV01", "Student linked here", "sv01@example.test", new(2004, 5, 20), "IT", ""));
        server.Records.Register(new("SV02", "Other student", "sv02@example.test", new(2004, 5, 20), "IT", ""));
        server.Records.AddCourse(new("IT01", "Active study", "IT", true));
        server.Records.AddCourse(new("IT02", "Closed study", "IT", false));

        var group = Guid.NewGuid();
        server.Terms.AddTerm(new("PROFILE", "Profile term", new(2027, 1, 11), new(2027, 5, 1)));
        server.Classes.SaveClass(new(group, "PROFILE-A", "Profile class", "IT", "PROFILE"), false, ["SV01"]);
        var teacher = await server.AccountIdAsync(await server.CreateUserAsync(Roles.Faculty));
        server.Sections.AddSections(group, [new(Guid.NewGuid(), "PROFILE-SEC", "PROFILE", "IT01", teacher, group)]);
        using var student = server.NewBrowser();
        using var studentLogin = await Login(student, await server.CreateUserAsync(Roles.Student, "SV01"));
        Assert.Equal(HttpStatusCode.Redirect, studentLogin.StatusCode);
        var profile = await student.GetStringAsync("/Profile?studentId=SV02");
        Assert.Contains("Student linked here", profile);
        Assert.Contains("Active study", profile);
        Assert.DoesNotContain("Other student", profile);
        await AssertDenied(student, "/Students/Details/SV02");
        await AssertDenied(student, "/Courses/Create");

        using var faculty = server.NewBrowser();
        using var facultyLogin = await Login(faculty, await server.CreateUserAsync(Roles.Faculty));
        Assert.Equal(HttpStatusCode.Redirect, facultyLogin.StatusCode);
        using var catalog = await faculty.GetAsync("/Courses");
        Assert.Equal("/MyClasses", catalog.Headers.Location?.OriginalString);
        Assert.DoesNotContain("Active study", await faculty.GetStringAsync(catalog.Headers.Location));
        await AssertDenied(faculty, "/Courses/Create");
        await AssertDenied(faculty, "/Students");
    }

    [SqlServerFact]
    public async Task AdministratorSchedulesSectionsAndUsersSeeOnlyTheirTimetable()
    {
        await using var server = await TestServer.StartAsync();
        server.Records.Register(new("S01", "Assigned Student", "s01@example.test", new(2004, 5, 20), "IT", ""));
        server.Records.Register(new("S02", "Other Student", "s02@example.test", new(2004, 5, 20), "IT", ""));
        server.Records.AddCourse(new("IT01", "Programming", "IT", true));
        var facultyEmail = await server.CreateUserAsync(Roles.Faculty);
        var otherFacultyEmail = await server.CreateUserAsync(Roles.Faculty);

        using var admin = server.NewBrowser();
        using var adminLogin = await Login(admin, await server.CreateUserAsync(Roles.Administrator));
        Assert.Equal(HttpStatusCode.Redirect, adminLogin.StatusCode);
        using var term = await PostForm(admin, "/Terms/CreateTerm", new()
        {
            ["Code"] = "SPRING",
            ["Name"] = "Spring 2027",
            ["StartDate"] = "2027-01-11",
            ["EndDate"] = "2027-05-01"
        });
        Assert.Equal(HttpStatusCode.Redirect, term.StatusCode);
        Assert.Contains("Spring 2027", await admin.GetStringAsync(term.Headers.Location));
        var classId = await CreateGroup(admin, "SPRING", "IT", "ITGROUP");
        var id = await CreateSection(admin, "SPRING", classId, "IT01-A", "IT01", await server.AccountIdAsync(facultyEmail));
        var details = $"/Sections/Details/{id}";

        const string createSchedule = "/Timetable/CreateSchedule";
        Assert.Contains("/Timetable/CreateSchedule", await admin.GetStringAsync("/Timetable"));
        Assert.Contains("Select an academic term", await admin.GetStringAsync(createSchedule));
        var choices = await admin.GetStringAsync($"/Timetable/ScheduleOptions?term=SPRING&classId={classId}&sectionId={id}");
        Assert.Contains("Programming", choices);
        Assert.Contains(facultyEmail, choices);

        var meetingRoute = $"/Timetable/Meeting/{id}";
        var meetingFields = new Dictionary<string, string>
        {
            ["TermCode"] = "SPRING",
            ["ClassId"] = classId.ToString(),
            ["SectionId"] = id.ToString(),
            ["Day"] = "Monday",
            ["Start"] = "09:00",
            ["End"] = "10:30",
            ["Room"] = "Room A"
        };
        foreach (var (field, value, message) in new[] {
            ("ClassId", Guid.NewGuid().ToString(), "Choose a class in the selected term."),
            ("SectionId", Guid.NewGuid().ToString(), "Choose a subject in the selected class."),
            ("Room", "Unknown room", "Choose a configured room."),
            ("End", "09:00", "end time after the start time")
        })
        {
            using var rejected = await PostForm(admin, createSchedule, new(meetingFields) { [field] = value });
            var html = await rejected.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
            Assert.Contains(message, html);
            Assert.Contains("09:00", html);
            Assert.Empty(server.Schedule.MeetingsFor(id));
        }
        using var firstMeeting = await PostForm(admin, createSchedule, meetingFields);
        Assert.Equal(HttpStatusCode.Redirect, firstMeeting.StatusCode);
        Assert.Contains($"classId={classId}", firstMeeting.Headers.Location?.OriginalString);
        var scheduling = server.Schedule;
        var meetingId = Assert.Single(scheduling.MeetingsFor(id)).Id;
        using var edit = await PostForm(admin, meetingRoute, new()
        {
            ["meetingId"] = meetingId.ToString(),
            ["Day"] = "Tuesday",
            ["Start"] = "09:00",
            ["End"] = "10:30",
            ["Room"] = "Room B"
        }, tokenPath: $"{meetingRoute}?meetingId={meetingId}");
        Assert.Equal(HttpStatusCode.Redirect, edit.StatusCode);
        using var enrolled = await PostForm(admin, $"/Classes/AddStudents/{classId}", new() { ["StudentIds"] = "S01" }, tokenPath: $"/Classes/Details/{classId}?tab=students");
        Assert.Equal(HttpStatusCode.Redirect, enrolled.StatusCode);
        Assert.Contains("Assigned Student", await admin.GetStringAsync(details));
        using var termEdit = await PostForm(admin, "/Terms/EditTerm/SPRING", new()
        {
            ["Code"] = "SPRING",
            ["Name"] = "Spring term 2027",
            ["StartDate"] = "2027-01-11",
            ["EndDate"] = "2027-05-02"
        });
        Assert.Equal(HttpStatusCode.Redirect, termEdit.StatusCode);
        Assert.Contains("Spring term 2027", await admin.GetStringAsync(termEdit.Headers.Location));

        const string timetablePath = "/Timetable?term=SPRING";
        Assert.Contains("Room B", await admin.GetStringAsync(timetablePath));
        var month = await admin.GetStringAsync(timetablePath + "&view=month&date=2027-01-12");
        Assert.Contains("January 2027", month);
        Assert.Contains("Tuesday, January 12, 1 meeting", month);
        Assert.Contains("Room B", month);
        Assert.Contains("Weekly Schedule", await admin.GetStringAsync("/"));

        using var student = server.NewBrowser();
        using var studentLogin = await Login(student, await server.CreateUserAsync(Roles.Student, "S01"));
        Assert.Equal(HttpStatusCode.Redirect, studentLogin.StatusCode);
        Assert.Contains("Room B", await student.GetStringAsync(timetablePath + "&studentId=S02"));
        await AssertDenied(student, details);
        await AssertDenied(student, createSchedule);
        using var studentCreate = await PostForm(student, createSchedule, meetingFields, tokenPath: "/");
        Assert.Contains("/Account/Denied", studentCreate.Headers.Location?.OriginalString);

        using var otherStudent = server.NewBrowser();
        using var otherStudentLogin = await Login(otherStudent, await server.CreateUserAsync(Roles.Student, "S02"));
        Assert.Equal(HttpStatusCode.Redirect, otherStudentLogin.StatusCode);
        Assert.DoesNotContain("Room B", await otherStudent.GetStringAsync(timetablePath + "&studentId=S01"));
        Assert.DoesNotContain("Room B", await otherStudent.GetStringAsync(timetablePath + "&view=month&date=2027-01-12&studentId=S01"));

        using var faculty = server.NewBrowser();
        using var facultyLogin = await Login(faculty, facultyEmail);
        Assert.Equal(HttpStatusCode.Redirect, facultyLogin.StatusCode);
        Assert.Contains("Room B", await faculty.GetStringAsync(timetablePath));
        await AssertDenied(faculty, createSchedule);
        using var facultyRemove = await PostForm(faculty, $"/Timetable/RemoveMeeting/{id}",
            new() { ["meetingId"] = meetingId.ToString() }, tokenPath: "/");
        Assert.Contains("/Account/Denied", facultyRemove.Headers.Location?.OriginalString);
        await AssertDenied(faculty, details);
        var myClasses = await faculty.GetStringAsync($"/MyClasses?term=SPRING&classId={classId}");
        Assert.Contains("IT01-A", myClasses);
        Assert.Contains("View Students in ITGROUP", myClasses);
        var roster = await faculty.GetStringAsync($"/MyStudents?term=SPRING&classId={classId}&sectionId={id}&q=assigned");
        Assert.Contains("Assigned Student", roster);
        Assert.Contains("s01@example.test", roster);
        Assert.Contains("ITGROUP</td>", roster);
        Assert.Contains("Information Technology</td>", roster);
        Assert.Contains(">Active</span>", roster);
        Assert.Contains("View Profile</a>", roster);
        Assert.DoesNotContain("s02@example.test", roster);
        Assert.Contains("No students match", await faculty.GetStringAsync("/MyStudents?term=SPRING&q=Other"));
        var profile = await faculty.GetStringAsync($"/MyStudents/Details/S01?term=SPRING&classId={classId}&sectionId={id}&q=assigned");
        Assert.Contains("Assigned Student", profile);
        Assert.Contains($"classId={classId}", profile);
        Assert.Contains("q=assigned", profile);
        await AssertDenied(faculty, "/MyStudents/Details/S02");
        var resultPath = $"/FacultyResults/Result/{id}";
        using var result = await PostForm(faculty, resultPath, new()
        {
            ["StudentId"] = "S01",
            ["Grade"] = "Pass",
            ["Remarks"] = "Demonstrated proficiency."
        }, tokenPath: resultPath + "?studentId=S01");
        Assert.Equal(HttpStatusCode.Redirect, result.StatusCode);
        Assert.Contains("Demonstrated proficiency.", await student.GetStringAsync("/Learning/Results?studentId=S02"));
        Assert.Contains("Demonstrated proficiency.", await admin.GetStringAsync("/Students/Results/S01"));
        Assert.Contains("S01", await admin.GetStringAsync("/AcademicRecords?q=S01&term=SPRING&grade=Pass"));
        Assert.Contains("ITGROUP", await student.GetStringAsync("/Learning/Classes?term=SPRING"));
        Assert.DoesNotContain("ITGROUP", await otherStudent.GetStringAsync("/Learning/Classes?term=SPRING"));
        Assert.DoesNotContain("Demonstrated proficiency.", await otherStudent.GetStringAsync("/Learning/Results?studentId=S01"));
        await AssertDenied(admin, resultPath + "?studentId=S01");

        using var otherFaculty = server.NewBrowser();
        using var otherFacultyLogin = await Login(otherFaculty, otherFacultyEmail);
        Assert.Equal(HttpStatusCode.Redirect, otherFacultyLogin.StatusCode);
        Assert.DoesNotContain("Room B", await otherFaculty.GetStringAsync(timetablePath));
        await AssertDenied(otherFaculty, $"/FacultyResults/Details/{id}");
        using var blocked = await PostForm(otherFaculty, resultPath, new()
        {
            ["StudentId"] = "S01",
            ["Grade"] = "Fail",
            ["Remarks"] = "Unauthorized"
        }, tokenPath: "/");
        Assert.Contains("/Account/Denied", blocked.Headers.Location?.OriginalString);
        using var unenroll = await PostForm(admin, $"/Classes/RemoveStudent/{classId}", new() { ["studentId"] = "S01" }, tokenPath: $"/Classes/Details/{classId}?tab=students");
        Assert.Contains("academic result must be preserved", await admin.GetStringAsync(unenroll.Headers.Location));
    }

    [SqlServerFact]
    public async Task FacultyDeactivationWaitsForAssignmentAndPreservesHistory()
    {
        await using var server = await TestServer.StartAsync();
        var facultyEmail = await server.CreateUserAsync(Roles.Faculty);
        var facultyId = await server.AccountIdAsync(facultyEmail);
        using var browser = server.NewBrowser();
        using var login = await Login(browser, facultyEmail);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        server.Terms.AddTerm(new("RACE", "Assignment test", new(2027, 1, 1), new(2027, 5, 1)));
        server.Records.AddCourse(new("RACE01", "Assignment course", "IT", true));
        var classId = Guid.NewGuid();
        server.Classes.SaveClass(new(classId, "RACEGROUP", "Assignment class", "IT", "RACE"), false, []);
        var section = new Section(Guid.NewGuid(), "RACE-SEC", "RACE", "RACE01", facultyId, classId);

        var assigned = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim(false);
        var assignment = Task.Run(() => server.WithAccountsAsync(accounts => accounts.WithActiveFacultyIdsAsync([facultyId], () =>
        {
            server.Sections.AddSections(classId, [section]);
            assigned.SetResult();
            Assert.True(release.Wait(TimeSpan.FromSeconds(8)));
        })));
        var deactivationStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task? deactivate = null;
        try
        {
            await assigned.Task.WaitAsync(TimeSpan.FromSeconds(8));
            deactivate = server.WithAccountsAsync(accounts =>
            {
                deactivationStarted.SetResult();
                return accounts.SetActiveAsync(facultyId, false);
            });
            await deactivationStarted.Task.WaitAsync(TimeSpan.FromSeconds(3));
            Assert.NotSame(deactivate, await Task.WhenAny(deactivate, Task.Delay(200)));
        }
        finally { release.Set(); }
        await assignment.WaitAsync(TimeSpan.FromSeconds(8));
        await deactivate!.WaitAsync(TimeSpan.FromSeconds(8));
        Assert.Equal(facultyId, server.Sections.FindSection(section.Id)?.FacultyId);
        await Assert.ThrowsAsync<AcademicRuleException>(() =>
            server.WithAccountsAsync(accounts => accounts.WithActiveFacultyIdsAsync([facultyId], () => Assert.Fail("Inactive Faculty was accepted."))));
        server.Records.Register(new("RACES", "Test student", "races@example.test", new(2004, 1, 1), "IT", ""));
        var studentId = await server.AccountIdAsync(await server.CreateUserAsync(Roles.Student, "RACES"));
        await Assert.ThrowsAsync<AcademicRuleException>(() =>
            server.WithAccountsAsync(accounts => accounts.WithActiveFacultyIdsAsync([studentId], () => Assert.Fail("Student was accepted as Faculty."))));
        using var revoked = await browser.GetAsync("/MyClasses");
        Assert.Contains("/Account/Login", revoked.Headers.Location?.OriginalString);
    }

    [SqlServerFact]
    public async Task AdministratorCreatesAccountsAndRevokesExistingSessions()
    {
        await using var server = await TestServer.StartAsync();
        using var admin = server.NewBrowser();
        using var adminLogin = await Login(admin, await server.CreateUserAsync(Roles.Administrator));
        Assert.Equal(HttpStatusCode.Redirect, adminLogin.StatusCode);
        AssertPasswordControls(await admin.GetStringAsync("/Account/ChangePassword"));
        var email = server.ReserveEmail();
        using var issue = await PostForm(admin, "/UserAccounts/Create", new()
        {
            ["Email"] = email,
            ["FullName"] = "Teaching Assistant",
            ["Role"] = Roles.Faculty
        });
        var temporary = TemporaryCredential(await issue.Content.ReadAsStringAsync());
        Assert.True(issue.Headers.CacheControl?.NoStore);
        Assert.Contains(email, await admin.GetStringAsync("/UserAccounts?role=Faculty&q=Teaching"));

        using var faculty = server.NewBrowser();
        using var facultyLogin = await PostForm(faculty, "/Account/Login", new() { ["Email"] = email, ["Password"] = temporary });
        Assert.Equal("/Account/ChangePassword", facultyLogin.Headers.Location?.OriginalString);
        using var restricted = await faculty.GetAsync("/MyClasses");
        Assert.Equal("/Account/ChangePassword", restricted.Headers.Location?.OriginalString);
        AssertPasswordControls(await faculty.GetStringAsync("/Account/ChangePassword"));
        using var changed = await PostForm(faculty, "/Account/ChangePassword", new()
        {
            ["CurrentPassword"] = temporary,
            ["NewPassword"] = "Different@Password02",
            ["ConfirmPassword"] = "Different@Password02"
        });
        Assert.Equal(HttpStatusCode.Redirect, changed.StatusCode);
        Assert.Contains("Teaching Assistant", await faculty.GetStringAsync("/Account/Settings"));
        await AssertDenied(faculty, "/UserAccounts");

        var id = await server.AccountIdAsync(email);
        using var reset = await PostForm(admin, $"/UserAccounts/Reset/{id}", [], tokenPath: "/UserAccounts");
        var secondTemporary = TemporaryCredential(await reset.Content.ReadAsStringAsync());
        Assert.NotEqual(temporary, secondTemporary);
        using var revoked = await faculty.GetAsync("/MyClasses");
        Assert.Contains("/Account/Login", revoked.Headers.Location?.OriginalString);
        using var temporaryLogin = await PostForm(faculty, "/Account/Login", new() { ["Email"] = email, ["Password"] = secondTemporary });
        Assert.Equal("/Account/ChangePassword", temporaryLogin.Headers.Location?.OriginalString);
        using var disabled = await PostForm(admin, $"/UserAccounts/ChangeStatus/{id}",
            new() { ["active"] = "false" }, tokenPath: "/UserAccounts");
        Assert.Equal(HttpStatusCode.Redirect, disabled.StatusCode);
        using var disabledSession = await faculty.GetAsync("/Account/ChangePassword");
        Assert.Contains("/Account/Login", disabledSession.Headers.Location?.OriginalString);
        using var deniedSignIn = await PostForm(faculty, "/Account/Login", new() { ["Email"] = email, ["Password"] = secondTemporary });
        Assert.Equal(HttpStatusCode.OK, deniedSignIn.StatusCode);
    }

    [SqlServerFact]
    public async Task CsvImportsRequireConfirmationAndProtectExportedCells()
    {
        await using var server = await TestServer.StartAsync();
        using var admin = server.NewBrowser();
        using var login = await Login(admin, await server.CreateUserAsync(Roles.Administrator));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        var email = server.ReserveEmail();
        const string source = "Id,Name,Email,BirthDate,ProgramCode,AcademicRecord,IsActive\r\n"
            + "SV01,Sample Student,sample@example.test,2004-01-01,IT,=1+1,True\r\n"
            + "sv01,Duplicate,duplicate@example.test,2004-01-01,IT,,True\r\n"
            + "SV02,Invalid Date,sample2@example.test,unknown,IT,,True\r\n";
        using var preview = await PostFile(admin, "/DataImport/Preview", "/DataImport", source);
        var page = await preview.Content.ReadAsStringAsync();
        Assert.Contains("already exists", page);
        Assert.Contains("date of birth", page);
        Assert.Null(server.Records.FindStudent("SV01"));
        var batchId = BatchId(page);
        using var import = await PostForm(admin, "/DataImport/Confirm", new() { ["batchId"] = batchId }, tokenPath: "/DataImport");
        Assert.Contains("Import results", await import.Content.ReadAsStringAsync());
        Assert.NotNull(server.Records.FindStudent("SV01"));
        Assert.Null(server.Records.FindStudent("SV02"));
        var studentPicker = await admin.GetStringAsync("/UserAccounts/PickStudent?q=SV01");
        Assert.Contains("href=\"/UserAccounts/Create?studentId=SV01\"", studentPicker);
        Assert.Contains("Select Student</a>", studentPicker);
        var accountForm = await admin.GetStringAsync("/UserAccounts/Create?studentId=SV01");
        Assert.Contains("sample@example.test", accountForm);
        Assert.Contains("Selected student <strong>SV01</strong>", accountForm);
        Assert.Contains("value=\"Student\" selected=\"selected\"", accountForm);
        using var duplicate = await PostForm(admin, "/DataImport/Confirm", new() { ["batchId"] = batchId }, tokenPath: "/DataImport");
        Assert.Equal(HttpStatusCode.Redirect, duplicate.StatusCode);
        Assert.Contains("'=1+1", await admin.GetStringAsync("/DataExport/ExportStudents"));

        const string facultyCsv = "Id,Name,Email,Gender,IsActive\r\n"
            + "F99,Imported Faculty,faculty-import@example.test,Not Specified,True\r\n";
        using var facultyPreview = await PostFile(admin, "/Faculty/Preview", "/Faculty/Import", facultyCsv);
        var facultyBatchId = BatchId(await facultyPreview.Content.ReadAsStringAsync());
        Assert.DoesNotContain("Imported Faculty", await admin.GetStringAsync("/Faculty?q=F99"));
        using var facultyConfirm = await PostForm(admin, "/Faculty/Confirm", new() { ["batchId"] = facultyBatchId }, tokenPath: "/Faculty/Import");
        Assert.Contains("Import Complete", await facultyConfirm.Content.ReadAsStringAsync());
        Assert.Contains("Imported Faculty", await admin.GetStringAsync("/Faculty?q=F99"));
        using var facultyReplay = await PostForm(admin, "/Faculty/Confirm", new() { ["batchId"] = facultyBatchId }, tokenPath: "/Faculty/Import");
        Assert.Equal(HttpStatusCode.Redirect, facultyReplay.StatusCode);

        var accounts = $"FullName,Email,Role,StudentId\r\nExample,{email},Student,SV01\r\nDuplicate,{email},Faculty,\r\n";
        using var accountPreview = await PostFile(admin, "/UserAccounts/PreviewBulk", "/UserAccounts/Bulk", accounts);
        var review = await accountPreview.Content.ReadAsStringAsync();
        Assert.Contains("already has an account", review);
        using var accountConfirm = await PostForm(admin, "/UserAccounts/ConfirmBulk",
            new() { ["batchId"] = BatchId(review) }, tokenPath: "/UserAccounts/Bulk");
        Assert.Contains("Temporary credentials", await accountConfirm.Content.ReadAsStringAsync());
        Assert.Contains(email, await admin.GetStringAsync("/UserAccounts?role=Student"));
        Assert.DoesNotContain("Select Student</a>", await admin.GetStringAsync("/UserAccounts/PickStudent?q=SV01"));

        server.Records.Register(new("SV03", "Password test student", "sample3@example.test", new(2004, 1, 1), "IT", ""));
        using var student = server.NewBrowser();
        using var studentLogin = await Login(student, await server.CreateUserAsync(Roles.Student, "SV03"));
        Assert.Equal(HttpStatusCode.Redirect, studentLogin.StatusCode);
        AssertPasswordControls(await student.GetStringAsync("/Account/ChangePassword"));

        using var faculty = server.NewBrowser();
        using var facultyLogin = await Login(faculty, await server.CreateUserAsync(Roles.Faculty));
        Assert.Equal(HttpStatusCode.Redirect, facultyLogin.StatusCode);
        await AssertDenied(faculty, "/DataExport/ExportStudents");
    }

    [SqlServerFact]
    public async Task MeasuresStudentCsvOperationsAtThreeDatasetSizes()
    {
        const int measuredRuns = 5;
        foreach (var size in new[] { 1_000, 10_000, 100_000 })
        {
            await using var server = await TestServer.StartAsync();
            using var admin = server.NewBrowser();
            using var login = await Login(admin, await server.CreateUserAsync(Roles.Administrator));
            Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
            server.Terms.AddTerm(new("PERF", "Performance term", new(2027, 1, 1), new(2027, 5, 1)));
            server.Classes.SaveClass(new(Guid.NewGuid(), "PERF-CLASS", "Performance class", "IT", "PERF"), false, []);
            var csv = new StringBuilder("Id,Name,Email,BirthDate,ProgramCode,AcademicRecord,IsActive\r\n");
            for (var i = 1; i <= size; i++)
                csv.AppendLine($"SV{i:D6},Loading Student {i:D6},s{i}@example.test,2004-01-01,IT,,True");
            var text = csv.ToString();
            var samples = new Dictionary<string, List<double>>();
            var elapsed = new Stopwatch();

            for (var run = 0; run <= measuredRuns; run++)
            {
                server.ResetTestStudents();
                elapsed.Restart();
                using var preview = await PostFile(admin, "/DataImport/Preview", "/DataImport", text);
                var previewHtml = await preview.Content.ReadAsStringAsync();
                var batchId = BatchId(previewHtml);
                Record("validate", run, elapsed.Elapsed.TotalMilliseconds);
                Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
                Assert.Contains($"<dt>Ready to import</dt><dd>{size}</dd>", previewHtml);

                elapsed.Restart();
                using var imported = await PostForm(admin, "/DataImport/Confirm", new() { ["batchId"] = batchId }, tokenPath: "/DataImport");
                var importedHtml = await imported.Content.ReadAsStringAsync();
                Record("import", run, elapsed.Elapsed.TotalMilliseconds);
                Assert.Contains($"<dt>Imported</dt><dd>{size}", importedHtml);

                elapsed.Restart();
                var search = await admin.GetStringAsync($"/Students?q=SV{size:D6}&program=IT&isActive=true");
                Record("search", run, elapsed.Elapsed.TotalMilliseconds);
                Assert.Contains($"SV{size:D6}", search);

                elapsed.Restart();
                var page = await admin.GetStringAsync($"/Students?program=IT&isActive=true&page={size / 25}");
                Record("pagination", run, elapsed.Elapsed.TotalMilliseconds);
                Assert.Contains($"SV{size:D6}", page);

                elapsed.Restart();
                var picker = await admin.GetStringAsync($"/Classes/EligibleStudents?program=IT&term=PERF&q=SV{size:D6}");
                Record("picker", run, elapsed.Elapsed.TotalMilliseconds);
                Assert.Contains($"SV{size:D6}", picker);

                elapsed.Restart();
                var dashboard = await admin.GetStringAsync("/?term=PERF");
                Record("dashboard-work", run, elapsed.Elapsed.TotalMilliseconds);
                Assert.Contains("Students by Program", dashboard);

                elapsed.Restart();
                var directory = await admin.GetStringAsync("/Classes?term=PERF");
                Record("class-directory", run, elapsed.Elapsed.TotalMilliseconds);
                Assert.Contains("Setup incomplete", directory);

                elapsed.Restart();
                var export = await admin.GetStringAsync("/DataExport/ExportStudents");
                Record("export", run, elapsed.Elapsed.TotalMilliseconds);
                Assert.Equal(size + 1, export.Count(c => c == '\n'));

                elapsed.Restart();
                using var repeat = await PostFile(admin, "/DataImport/Preview", "/DataImport", text);
                var duplicateHtml = await repeat.Content.ReadAsStringAsync();
                Record("duplicates", run, elapsed.Elapsed.TotalMilliseconds);
                Assert.Contains("already exists", duplicateHtml);
                Assert.Contains($"<dt>Rows with errors</dt><dd>{size}</dd>", duplicateHtml);
            }

            foreach (var (operation, timings) in samples)
            {
                timings.Sort();
                output.WriteLine(FormattableString.Invariant($"students={size} operation={operation} samples={timings.Count} min_ms={timings[0]:F1} avg_ms={timings.Average():F1} median_ms={timings[2]:F1} max_ms={timings[^1]:F1}"));
                Assert.Equal(measuredRuns, timings.Count);
                Assert.True(timings[^1] < 5_000, $"{operation} exceeded 5 seconds at {size:N0} records.");
            }

            void Record(string operation, int run, double milliseconds)
            {
                if (run == 0) return;
                if (!samples.TryGetValue(operation, out var timings)) samples[operation] = timings = [];
                timings.Add(milliseconds);
            }
        }
    }

    [SqlServerFact]
    public async Task LoginEnforcesAntiforgeryLockoutAndLocalRedirect()
    {
        await using var server = await TestServer.StartAsync();
        using var browser = server.NewBrowser();
        Assert.DoesNotContain("Sign in with email", await browser.GetStringAsync("/Account/Login"));
        foreach (var route in new[] { "/Account/EmailSignIn", "/Account/EmailCode" })
        {
            using var retiredPage = await browser.GetAsync(route);
            Assert.Equal(HttpStatusCode.NotFound, retiredPage.StatusCode);
            using var retiredPost = await browser.PostAsync(route, null);
            Assert.Equal(HttpStatusCode.NotFound, retiredPost.StatusCode);
        }
        using var anonymous = await browser.GetAsync("/Students");
        Assert.Equal(HttpStatusCode.Redirect, anonymous.StatusCode);
        Assert.Contains("/Account/Login?ReturnUrl=", anonymous.Headers.Location?.ToString());

        var email = await server.CreateUserAsync(Roles.Faculty);
        using var invalid = await browser.PostAsync("/Account/Login", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["Email"] = email, ["Password"] = server.Password }));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var failed = await Login(browser, email, "Incorrect password");
            Assert.Equal(HttpStatusCode.OK, failed.StatusCode);
            Assert.Contains("Invalid email or password", await failed.Content.ReadAsStringAsync());
        }

        using var locked = await Login(browser, email);
        Assert.Equal(HttpStatusCode.OK, locked.StatusCode);
        using var stillAnonymous = await browser.GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, stillAnonymous.StatusCode);

        var separateEmail = await server.CreateUserAsync(Roles.Faculty);
        using var success = await Login(browser, separateEmail, returnUrl: "https://example.test");
        Assert.Equal(HttpStatusCode.Redirect, success.StatusCode);
        Assert.Equal("/", success.Headers.Location?.ToString());

        using var logout = await PostForm(browser, "/Account/Logout", [], tokenPath: "/");
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        using var afterLogout = await browser.GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, afterLogout.StatusCode);
        Assert.Contains("/Account/Login", afterLogout.Headers.Location?.ToString());

        Task<HttpResponseMessage> Login(HttpClient client, string name, string? password = null, string returnUrl = "") =>
            PostForm(client, "/Account/Login", new()
            {
                ["Email"] = name,
                ["Password"] = password ?? server.Password,
                ["ReturnUrl"] = returnUrl
            });
    }

    [SqlServerFact]
    public async Task ApplicationRejectsSessionsIssuedByTheRetiredEmailCodeFlow()
    {
        await using var server = await TestServer.StartAsync();
        var faculty = await server.CreateUserAsync(Roles.Faculty);
        using var browser = server.NewBrowser();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("Cookie", await server.CreateRetiredLoginCookieAsync(faculty));
        using var denied = await browser.SendAsync(request);
        Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode);
        Assert.Equal("/Account/Login", new Uri(browser.BaseAddress!, denied.Headers.Location!).AbsolutePath);

        using var passwordLogin = await Login(browser, faculty);
        Assert.Equal("/", passwordLogin.Headers.Location?.ToString());
        Assert.Contains("My Classes", await browser.GetStringAsync("/"));
    }

    [SqlServerFact]
    public async Task CourseworkUsesLinkedFacultyProfileAndIsScopedToEachStudent()
    {
        await using var server = await TestServer.StartAsync();
        var facultyId = "TEACHER01";
        var facultyEmail = await server.CreateLinkedFacultyAsync(facultyId);
        var otherEmail = await server.CreateUserAsync(Roles.Faculty);
        server.Terms.AddTerm(new("CWTERM", "Coursework semester", new(2027, 1, 1), new(2027, 4, 30)));
        server.Records.Register(new("CW01", "Enrolled Student", "cw01@example.test", new(2005, 1, 1), "IT", ""));
        server.Records.Register(new("CW02", "Outside Student", "cw02@example.test", new(2005, 1, 2), "IT", ""));
        server.Records.AddCourse(new("CW101", "Programming", "IT", true));
        using var admin = server.NewBrowser();
        using var teacher = server.NewBrowser();
        using var outsider = server.NewBrowser();
        using var student = server.NewBrowser();
        using var otherTeacher = server.NewBrowser();
        using var adminLogin = await Login(admin, await server.CreateUserAsync(Roles.Administrator));
        using var teacherLogin = await Login(teacher, facultyEmail);
        using var studentLogin = await Login(student, await server.CreateUserAsync(Roles.Student, "CW01"));
        using var outsiderLogin = await Login(outsider, await server.CreateUserAsync(Roles.Student, "CW02"));
        using var otherLogin = await Login(otherTeacher, otherEmail);
        var group = await CreateGroup(admin, "CWTERM", "IT", "CWGROUP", "CW01");
        var section = await CreateSection(admin, "CWTERM", group, "CWSECTION", "CW101", facultyId);
        const string title = "Programming Portfolio";
        using var draft = await PostForm(teacher, "/Assignments/Save", new()
        {
            ["SectionId"] = section.ToString(),
            ["Title"] = title,
            ["Description"] = "Portfolio instructions",
            ["Deadline"] = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).AddDays(1).ToString("yyyy-MM-ddTHH:mm"),
            ["MaxScore"] = "100"
        }, $"/Assignments/Create?section={section}");
        Assert.Equal(HttpStatusCode.Redirect, draft.StatusCode);
        var details = draft.Headers.Location!.OriginalString;
        var assignmentId = Guid.Parse(details.Split('/')[^1]);
        Assert.Equal(HttpStatusCode.NotFound, (await student.GetAsync(details)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherTeacher.GetAsync(details)).StatusCode);
        using var publish = await PostForm(teacher, $"/Assignments/Publish/{assignmentId}", [], details);
        Assert.Equal(HttpStatusCode.Redirect, publish.StatusCode);
        Assert.Contains(title, await student.GetStringAsync("/Assignments"));
        Assert.Equal(HttpStatusCode.NotFound, (await outsider.GetAsync(details)).StatusCode);
        using var invalid = await PostCoursework(student, assignmentId, details, "not-a-pdf");
        Assert.Equal(HttpStatusCode.Redirect, invalid.StatusCode);
        Assert.Contains("file content does not match", await student.GetStringAsync(details));
        using var sample = DemoDataSeeder.DemoDocument("sample.pdf").OpenReadStream();
        using var reader = new StreamReader(sample, Encoding.ASCII);
        using var submitted = await PostCoursework(student, assignmentId, details, await reader.ReadToEndAsync());
        Assert.Equal(HttpStatusCode.Redirect, submitted.StatusCode);
        Assert.Contains("Version 1", await student.GetStringAsync(details));
        var submissions = await teacher.GetStringAsync("/Assignments/Submissions");
        Assert.Contains("Awaiting Grade", submissions);
        var submissionId = Regex.Match(submissions, "submission=([a-f0-9-]+)").Groups[1].Value;
        Assert.True(Guid.TryParse(submissionId, out _));
        using var attachment = await teacher.GetAsync($"/Assignments/Download/{assignmentId}?submission={submissionId}");
        Assert.Equal(HttpStatusCode.OK, attachment.StatusCode);
        Assert.Equal("attachment", attachment.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal(HttpStatusCode.NotFound, (await outsider.GetAsync($"/Assignments/Download/{assignmentId}?submission={submissionId}")).StatusCode);
        using var grade = await PostForm(teacher, "/Assignments/Grade", new()
        {
            ["AssignmentId"] = assignmentId.ToString(),
            ["SubmissionId"] = submissionId,
            ["SubmissionVersion"] = "1",
            ["GradeVersion"] = "0",
            ["Score"] = "91.25",
            ["Feedback"] = "Detailed rationale"
        }, $"/Assignments/Grade/{assignmentId}?submission={submissionId}");
        Assert.Equal(HttpStatusCode.Redirect, grade.StatusCode);
        Assert.Contains("91.25 / 100", await student.GetStringAsync("/Assignments/MyGrades"));
        Assert.Contains("Detailed rationale", await student.GetStringAsync(details));
        Assert.Contains(title, await admin.GetStringAsync("/Assignments/Grades"));
        Assert.DoesNotContain(title, await otherTeacher.GetStringAsync("/Assignments/Grades"));
        await server.WithAccountsAsync(accounts => accounts.SaveFacultyAsync(new(facultyId, "Linked Faculty", facultyEmail,
            ProfileGender.NotSpecified, false), editing: true));
        var blocked = await teacher.GetAsync(details);
        Assert.Equal("/Account/Login", new Uri(teacher.BaseAddress!, blocked.Headers.Location!).AbsolutePath);
    }

    private static async Task<HttpResponseMessage> PostCoursework(HttpClient client, Guid id, string tokenPath, string document)
    {
        var match = AntiForgeryToken.Match(await client.GetStringAsync(tokenPath));
        Assert.True(match.Success);
        using var body = new MultipartFormDataContent();
        body.Add(new StringContent(WebUtility.HtmlDecode(match.Groups[1].Value)), "__RequestVerificationToken");
        body.Add(new StringContent("0"), "version");
        body.Add(new ByteArrayContent(Encoding.ASCII.GetBytes(document)), "document", "portfolio.pdf");
        return await client.PostAsync($"/Assignments/Submit/{id}", body);
    }

    private static async Task<Guid> CreateGroup(HttpClient admin, string term, string program, string code, string? student = null)
    {
        var form = new Dictionary<string, string> { ["Code"] = code, ["Name"] = code, ["ProgramCode"] = program, ["TermCode"] = term };
        if (student is not null) form["StudentIds"] = student;
        using var response = await PostForm(admin, "/Classes/Create", form);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return Guid.Parse(response.Headers.Location!.OriginalString.Split('/')[^1]);
    }

    private static async Task<Guid> CreateSection(HttpClient admin, string term, Guid group, string code, string course, string facultyId)
    {
        using var response = await PostForm(admin, $"/Sections/Create?term={term}&classId={group}", new()
        {
            ["rows[0].Selected"] = "true",
            ["rows[0].Code"] = code,
            ["rows[0].CourseCode"] = course,
            ["rows[0].FacultyId"] = facultyId
        });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return Guid.Parse(response.Headers.Location!.OriginalString.Split('/')[^1]);
    }

    private static Task<HttpResponseMessage> Login(HttpClient client, string email) =>
        PostForm(client, "/Account/Login", new()
        {
            ["Email"] = email,
            ["Password"] = TestServer.TestPassword
        });

    private static async Task<HttpResponseMessage> PostForm(
        HttpClient client, string path, Dictionary<string, string> values, string? tokenPath = null)
    {
        var page = await client.GetStringAsync(tokenPath ?? path);
        var match = AntiForgeryToken.Match(page);
        Assert.True(match.Success, $"No anti-forgery field in GET {tokenPath ?? path}.");
        values["__RequestVerificationToken"] = WebUtility.HtmlDecode(match.Groups[1].Value);
        using var content = new FormUrlEncodedContent(values);
        return await client.PostAsync(path, content);
    }

    private static async Task<HttpResponseMessage> PostFile(HttpClient client, string path, string tokenPath, string csv)
    {
        var page = await client.GetStringAsync(tokenPath);
        var match = AntiForgeryToken.Match(page);
        Assert.True(match.Success);
        using var body = new MultipartFormDataContent();
        body.Add(new StringContent(WebUtility.HtmlDecode(match.Groups[1].Value)), "__RequestVerificationToken");
        body.Add(new StringContent(csv, Encoding.UTF8, "text/csv"), "file", "import.csv");
        return await client.PostAsync(path, body);
    }

    private static string BatchId(string body)
    {
        var match = Regex.Match(body, """name="batchId" value="([a-f0-9-]+)""");
        Assert.True(match.Success, "The preview did not return a confirmation ID.");
        return match.Groups[1].Value;
    }

    private static string TemporaryCredential(string body)
    {
        var match = Regex.Match(body, """id="temporary-password">([^<]+)</code>""");
        Assert.True(match.Success, "SIMS did not display the temporary credential.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static void AssertPasswordControls(string page)
    {
        foreach (var field in new[] { "CurrentPassword", "NewPassword", "ConfirmPassword" })
        {
            Assert.Matches($"<input(?=[^>]*id=\"{field}\")(?=[^>]*type=\"password\")[^>]*>", page);
            Assert.Contains($"type=\"button\" aria-controls=\"{field}\"", page);
        }
    }

    private static async Task AssertDenied(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Denied", response.Headers.Location?.ToString());
        using var denied = await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
    }

    private sealed class TestServer(WebApplication app, string folder, X509Certificate2 certificate) : IAsyncDisposable
    {
        public const string TestPassword = "SimsTest@Password01";
        private readonly List<string> accounts = [];
        public string Password => TestPassword;
        public IAcademicRecords Records => app.Services.GetRequiredService<IAcademicRecords>();
        public IScheduleRecords Schedule => app.Services.GetRequiredService<IScheduleRecords>();
        public ISectionRecords Sections => app.Services.GetRequiredService<ISectionRecords>();
        public ITermRecords Terms => app.Services.GetRequiredService<ITermRecords>();
        public IClassRecords Classes => app.Services.GetRequiredService<IClassRecords>();

        internal string[] CsvHashes() => Directory.GetFiles(folder, "*.csv").Order(StringComparer.Ordinal)
            .Select(path => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)))).ToArray();

        internal void ResetTestStudents()
        {
            var store = app.Services.GetRequiredService<CsvAcademicStore>();
            using var writeLock = store.Writes.Acquire();
            store.Students.Replace([]);
        }

        internal async Task WithAccountsAsync(Func<AccountAdministration, Task> action)
        {
            await using var scope = app.Services.CreateAsyncScope();
            await action(scope.ServiceProvider.GetRequiredService<AccountAdministration>());
        }

        public static async Task<TestServer> StartAsync()
        {
            var connection = new SqlConnectionStringBuilder(
                Environment.GetEnvironmentVariable(SqlServerFactAttribute.EnvironmentVariable)!);
            if (!string.Equals(connection.InitialCatalog, "SimsIdentity_Test", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Integration tests require the dedicated SimsIdentity_Test database.");

            var folder = Directory.CreateTempSubdirectory("sims-web-").FullName;
            using var key = RSA.Create(2048);
            var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            var names = new SubjectAlternativeNameBuilder();
            names.AddDnsName("localhost");
            names.AddIpAddress(IPAddress.Loopback);
            request.CertificateExtensions.Add(names.Build());
            request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
                [new Oid("1.3.6.1.5.5.7.3.1")], critical: false));
            using var generated = request.CreateSelfSigned(
                DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddDays(1));
            var certificate = X509CertificateLoader.LoadPkcs12(generated.Export(X509ContentType.Pkcs12), null,
                X509KeyStorageFlags.DefaultKeySet);
            var app = SimsApplication.Build(new WebApplicationOptions
            {
                ApplicationName = typeof(SimsApplication).Assembly.GetName().Name,
                EnvironmentName = "Development"
            }, builder =>
            {
                builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AcademicData:Path"] = folder,
                    ["ConnectionStrings:Identity"] = connection.ConnectionString,
                    ["Recovery:Delivery"] = "obsolete-setting",
                    ["EmailSignIn:Enabled"] = "true",
                    ["Logging:LogLevel:Default"] = "Warning"
                });
                builder.WebHost.ConfigureKestrel(kestrel =>
                    kestrel.Listen(IPAddress.Loopback, 0, listener => listener.UseHttps(certificate)));
            });
            var server = new TestServer(app, folder, certificate);
            try
            {
                await using var scope = app.Services.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<AccountAdministration>().InitializeAsync();
                await app.StartAsync();
                return server;
            }
            catch
            {
                await server.DisposeAsync();
                throw;
            }
        }

        public HttpClient NewBrowser() => new(new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseProxy = false,
            ServerCertificateCustomValidationCallback = (_, presented, _, _) =>
                presented?.Thumbprint == certificate.Thumbprint
        })
        {
            BaseAddress = new Uri(app.Urls.Single())
        };

        public async Task<string> CreateUserAsync(string role, string? studentId = null, string? fullName = null)
        {
            var email = ReserveEmail();
            await using var scope = app.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AccountAdministration>()
                .ProvisionAsync(role, email, TestPassword, studentId, fullName);
            return email;
        }

        internal async Task<string> CreateLinkedFacultyAsync(string facultyId)
        {
            var email = ReserveEmail();
            await using var scope = app.Services.CreateAsyncScope();
            var accounts = scope.ServiceProvider.GetRequiredService<AccountAdministration>();
            await accounts.SaveFacultyAsync(new(facultyId, "Linked Faculty", email, ProfileGender.NotSpecified), editing: false);
            await accounts.ProvisionAsync(Roles.Faculty, email, TestPassword, null, "Linked Faculty", facultyId: facultyId);
            return email;
        }

        public async Task<string> CreateRetiredLoginCookieAsync(string email)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<SimsUser>>();
            var signIn = scope.ServiceProvider.GetRequiredService<SignInManager<SimsUser>>();
            var principal = await signIn.CreateUserPrincipalAsync((await users.FindByEmailAsync(email))!);
            ((ClaimsIdentity)principal.Identity!).AddClaim(new Claim(ClaimTypes.AuthenticationMethod, "sims-email-code"));
            var scheme = IdentityConstants.ApplicationScheme;
            var cookie = app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(scheme);
            var now = DateTimeOffset.UtcNow;
            var properties = new AuthenticationProperties { IssuedUtc = now.AddMinutes(-31), ExpiresUtc = now.AddHours(1) };
            return cookie.Cookie.Name + "=" + cookie.TicketDataFormat.Protect(new AuthenticationTicket(principal, properties, scheme));
        }

        public string ReserveEmail()
        {
            var email = $"{Guid.NewGuid():N}@example.test";
            accounts.Add(email);
            return email;
        }

        public async Task<string> AccountIdAsync(string email)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<SimsUser>>();
            return (await users.FindByEmailAsync(email))!.Id;
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                if (accounts.Count > 0)
                {
                    await using var scope = app.Services.CreateAsyncScope();
                    var users = scope.ServiceProvider.GetRequiredService<UserManager<SimsUser>>();
                    foreach (var email in accounts)
                    {
                        if (await users.FindByEmailAsync(email) is { } user)
                            Assert.True((await users.DeleteAsync(user)).Succeeded);
                    }
                }
            }
            finally
            {
                await app.DisposeAsync();
                certificate.Dispose();
                Directory.Delete(folder, recursive: true);
            }
        }
    }
}

