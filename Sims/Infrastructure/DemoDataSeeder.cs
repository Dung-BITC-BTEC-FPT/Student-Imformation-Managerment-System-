using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sims.Academics;
using Sims.Identity;

namespace Sims.Infrastructure;

internal sealed class DemoDataSeeder(IdentityDatabase database, UserManager<SimsUser> users, AccountAdministration accounts,
    IAcademicRecords academics, ITermRecords terms, ISectionRecords sections, IScheduleRecords schedule, IClassRecords classes,
    IAcademicResults results, IFacultyRecords profiles, CsvAssessmentRepository assessments, TimeProvider clock)
{
    private const string Domain = "@sims-demo.example.test";
    private const string CurrentTerm = "DEMO-T1";
    private const string NextTerm = "DEMO-T2";
    private static readonly string[] Programs = ["IT", "BUS", "DES"];
    private static readonly string[][] CourseNames =
    [
        ["Programming", "Database Design", "Web Development"],
        ["Business Fundamentals", "Marketing", "Business Analytics"],
        ["Visual Design", "Digital Illustration", "Design Studio"]
    ];

    public async Task RunAsync(string path, string password)
    {
        using var seedLock = File.Open(Path.Combine(path, "demo-seed.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        await accounts.InitializeAsync();
        if (await users.Users.AnyAsync(user => user.Email == null || !user.Email.EndsWith(Domain)))
            throw new AcademicRuleException("The demo database already contains non-demo accounts.");
        var marker = Path.Combine(path, "demo-seed.owner");
        if (!File.Exists(marker))
        {
            var counts = academics.CountRecords();
            if (counts.Students != 0 || counts.Courses != 0 || terms.Terms().Count != 0 || classes.Classes().Count != 0
                || await users.Users.AnyAsync())
                throw new AcademicRuleException("Seed an empty demo folder and database on the first run.");
            using var output = new StreamWriter(File.Open(marker, FileMode.CreateNew));
            output.Write(database.Database.GetDbConnection().Database);
        }
        else if (!string.Equals(File.ReadAllText(marker), database.Database.GetDbConnection().Database, StringComparison.OrdinalIgnoreCase))
        {
            throw new AcademicRuleException("This demo folder is already linked to a different database.");
        }

        await EnsureAccountAsync(Roles.Administrator, "admin", "Demo Administrator", password);
        var faculty = new SimsUser[6];
        for (var index = 0; index < faculty.Length; index++)
        {
            var id = $"DEMO-FAC{index + 1:00}";
            var name = $"Demo Faculty {index + 1:00}";
            var handle = $"faculty{index + 1:00}";
            if (profiles.Find(id) is null && await users.FindByEmailAsync(handle + Domain) is null)
                profiles.Save(new(id, name, handle + Domain, index % 2 == 0 ? ProfileGender.Female : ProfileGender.Male), editing: false);
            faculty[index] = await EnsureAccountAsync(Roles.Faculty, handle, name, password, facultyId: id);
        }

        var today = DateOnly.FromDateTime(clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime);
        var term = terms.FindTerm(CurrentTerm) ?? SemesterFor(CurrentTerm, today);
        if (terms.FindTerm(term.Code) is null)
            terms.AddTerm(term);
        if (terms.FindTerm(NextTerm) is null)
            terms.AddTerm(term.Season is null ? new(NextTerm, "Demo Next Term", term.EndDate.AddDays(1), term.EndDate.AddDays(85))
                : SemesterFor(NextTerm, term.EndDate.AddDays(1)));

        foreach (var (program, programIndex) in Programs.Select((value, index) => (value, index)))
        {
            var codes = Enumerable.Range(1, 20).Select(number => $"SEED{program}{number:00}").ToArray();
            foreach (var (code, index) in codes.Select((value, index) => (value, index)))
            {
                if (academics.FindStudent(code) is null)
                    academics.Register(new(code, $"Demo {program} Student {index + 1:00}", $"{code.ToLowerInvariant()}{Domain}",
                        new(2005, 1, index + 1), program, "", Gender: index % 2 == 0 ? ProfileGender.Female : ProfileGender.Male));
                if (index < 2)
                    await EnsureAccountAsync(Roles.Student, code.ToLowerInvariant(), $"Demo {program} Student {index + 1:00}", password, code);
            }

            var classCode = $"{program}2601";
            var group = classes.Classes(term.Code, program).FirstOrDefault(item => item.Code == classCode)
                ?? new StudentClass(Guid.NewGuid(), classCode, $"{program} Demo Class", program, term.Code);
            if (classes.FindClass(group.Id) is null)
                classes.SaveClass(group, editing: false, codes);
            else if (!classes.ClassRoster(group.Id, 1).Items.Select(item => item.Id).ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(codes))
                throw new AcademicRuleException($"The demo class {group.Code} has a modified roster. Use a fresh demo environment.");

            for (var courseIndex = 0; courseIndex < 3; courseIndex++)
            {
                var courseCode = $"{program}D{courseIndex + 1:00}";
                if (academics.FindCourse(courseCode) is null)
                    academics.AddCourse(new(courseCode, CourseNames[programIndex][courseIndex], program, true));
                var teacher = faculty[(programIndex * 2 + courseIndex) % faculty.Length];
                var section = sections.SectionsForClasses([group.Id]).FirstOrDefault(item => item.CourseCode == courseCode && item.TermCode == term.Code)
                    ?? new Section(Guid.NewGuid(), $"{classCode}-{courseIndex + 1}", term.Code, courseCode,
                        teacher.FacultyId ?? teacher.Id, group.Id);
                if (sections.FindSection(section.Id) is null)
                    sections.AddSections(group.Id, [section]);
                var start = new TimeOnly(8 + programIndex * 3, 0);
                foreach (var day in new[] { (DayOfWeek)(courseIndex + 1), (DayOfWeek)(courseIndex + 3) })
                {
                    // Offset the second weekly meeting so adjacent courses never overlap on the shared day.
                    var slot = day == (DayOfWeek)(courseIndex + 3) ? start.AddHours(1.5) : start;
                    if (!schedule.MeetingsFor(section.Id).Any(item => item.Day == day && item.Start == slot))
                        schedule.SaveMeeting(new(Guid.NewGuid(), section.Id, day, slot, slot.AddHours(1), $"Room {(char)('A' + programIndex)}"));
                }
                if (courseIndex == 0)
                    foreach (var (student, index) in codes.Select((value, index) => (value, index)))
                        if (results.FindResult(section.Id, student) is null)
                            results.SaveResult(section.Id, student, section.FacultyId, index % 5 == 4 ? ResultGrade.Fail : ResultGrade.Pass,
                                "Synthetic result for the review demo.", teacher.Id);
                if (courseIndex == 0 && !sections.SectionsForClasses([group.Id]).Any(item => item.CourseCode == courseCode && item.TermCode == NextTerm))
                    sections.AddSection(new(Guid.NewGuid(), section.Code, NextTerm, courseCode, section.FacultyId, group.Id));
                if (programIndex == 0 && courseIndex == 0)
                    await SeedAssessments(section, teacher, codes);
            }
        }

        Console.WriteLine("Demo data is ready. Sign in as admin@sims-demo.example.test, faculty01@sims-demo.example.test, or seedit01@sims-demo.example.test using the supplied password.");
    }

    private async Task<SimsUser> EnsureAccountAsync(string role, string name, string displayName, string password,
        string? studentId = null, string? facultyId = null)
    {
        var email = name + Domain;
        var account = await users.FindByEmailAsync(email);
        if (account is null)
        {
            await accounts.ProvisionAsync(role, email, password, studentId, displayName, facultyId: facultyId);
            account = await users.FindByEmailAsync(email);
        }
        if (account is null || !account.IsActive || account.StudentId != studentId || !await users.IsInRoleAsync(account, role))
            throw new AcademicRuleException($"The demo account {email} does not match the expected role or student.");
        return account;
    }

    private static Term SemesterFor(string code, DateOnly date)
    {
        var season = (SemesterSeason)((date.Month - 1) / 4 + 1);
        var start = new DateOnly(date.Year, ((int)season - 1) * 4 + 1, 1);
        var end = start.AddMonths(4).AddDays(-1);
        return new(code, $"{season} {date.Year}", start, end, date.Year, season, end.AddDays(-7));
    }

    private async Task SeedAssessments(Section section, SimsUser teacher, IReadOnlyList<string> studentIds)
    {
        var actor = new AssessmentActor(teacher.Id, null, false, teacher.FacultyId);
        var existing = assessments.List(actor, section.TermCode, section.ClassId, section.CourseCode, null);
        foreach (var (title, draft) in new[] { ("Programming Portfolio", false), ("Design Reflection", true), ("Practice Exercise", false) })
        {
            var previous = existing.FirstOrDefault(item => item.Assignment.Title == title)?.Assignment;
            var id = previous?.Id ?? assessments.Save(actor, null, section.Id, title,
                "Prepare a short report explaining your approach and submit it as a PDF or DOCX document.",
                clock.GetUtcNow().AddDays(14), 100, DemoDocument("assignment-brief.pdf"), null);
            if (draft || previous is not null && previous.DueAtUtc <= clock.GetUtcNow()) continue;
            assessments.Publish(id, actor);
            if (title != "Programming Portfolio") continue;
            for (var index = 0; index < 2; index++)
            {
                var studentId = studentIds[index];
                var user = await users.FindByEmailAsync(studentId.ToLowerInvariant() + Domain)
                    ?? throw new AcademicRuleException("The demo student account is missing.");
                if (!assessments.Details(id, actor)!.Students.Any(item => item.Student.Id == studentId && item.Submission is not null))
                    assessments.Submit(id, new(user.Id, studentId, false), DemoDocument($"{studentId}-portfolio.pdf"), 0);
            }
            var first = assessments.Details(id, actor)!.Students.First(item => item.Student.Id == studentIds[0]);
            if (first.Grade is null && first.Submission is { } submission)
                assessments.SaveGrade(id, submission.Id, actor, submission.Version, 0, 87.5m, "Clear explanation with a practical example.", "");
        }
    }

    internal static FormFile DemoDocument(string name)
    {
        const string contents = "BT /F1 14 Tf 75 720 Td (SIMS academic review sample) Tj ET";
        string[] objects =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            $"<< /Length {contents.Length} >>\nstream\n{contents}\nendstream"
        ];
        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        foreach (var item in objects)
        {
            offsets.Add(pdf.Length);
            pdf.Append($"{offsets.Count} 0 obj\n{item}\nendobj\n");
        }
        var xref = pdf.Length;
        pdf.Append($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets) pdf.Append($"{offset:D10} 00000 n \n");
        pdf.Append($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        var bytes = Encoding.ASCII.GetBytes(pdf.ToString());
        return new(new MemoryStream(bytes, writable: false), 0, bytes.Length, "document", name);
    }
}
