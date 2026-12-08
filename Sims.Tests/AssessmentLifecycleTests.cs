using System.IO.Compression;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Sims.Academics;
using Sims.Infrastructure;

namespace Sims.Tests;

public sealed class AssessmentLifecycleTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("sims-assessment-").FullName;

    [Fact]
    public void PersistentClassSharesARosterAcrossTeachingSemestersAndKeepsTheEarlierRosterAfterTransfer()
    {
        var records = new CsvTestRepositories(folder);
        var first = new Term("SP27", "Spring 2027", new(2027, 1, 1), new(2027, 4, 30), 2027, SemesterSeason.Spring, new(2027, 4, 23));
        var second = new Term("SU27", "Summer 2027", new(2027, 5, 1), new(2027, 8, 31), 2027, SemesterSeason.Summer, new(2027, 8, 24));
        records.Terms.AddTerm(first);
        records.Terms.AddTerm(second);
        Assert.Throws<AcademicRuleException>(() => records.Terms.AddTerm(first with { Code = "OTHER" }));
        Assert.Throws<AcademicRuleException>(() => records.Terms.AddTerm(second with { Code = "OVERLAP", Season = SemesterSeason.Fall, StartDate = new(2027, 4, 25) }));
        Assert.Equal("Semester Break", first.Status(new(2027, 4, 24)));
        records.Catalog.Register(new("S1", "Student One", "s1@example.test", new(2005, 6, 1), "IT", ""));
        records.Catalog.AddCourse(new("IT01", "Programming", "IT", true));
        var origin = new StudentClass(Guid.NewGuid(), "IT-A", "Class A", "IT", first.Code);
        var target = new StudentClass(Guid.NewGuid(), "IT-B", "Class B", "IT", second.Code);
        records.Classes.SaveClass(origin, false, ["S1"]);
        records.Classes.SaveClass(target, false, []);
        var olderSection = new Section(Guid.NewGuid(), "IT-A-1", first.Code, "IT01", "F1", origin.Id);
        var nextSection = olderSection with { Id = Guid.NewGuid(), TermCode = second.Code };
        records.Sections.AddSections(origin.Id, [olderSection, nextSection]);
        var newSection = new Section(Guid.NewGuid(), "IT-B-1", second.Code, "IT01", "F2", target.Id);
        records.Sections.AddSection(newSection);
        Assert.Equal(new[] { olderSection.Id, nextSection.Id },
            records.Sections.CoursesForStudent("s1", 1).Items.Select(item => item.Section.Id));
        Assert.True(records.Sections.IsEnrolled(nextSection.Id, "S1"));
        Assert.Throws<AcademicRuleException>(() => records.Sections.AddSection(nextSection with { Id = Guid.NewGuid(), Code = "DUPLICATE" }));
        Assert.Throws<AcademicRuleException>(() => records.Terms.DeleteTerm(second.Code));
        records.Classes.TransferStudent(origin.Id, target.Id, "S1", second.Code);
        Assert.True(records.Sections.IsEnrolled(olderSection.Id, "S1"));
        Assert.False(records.Sections.IsEnrolled(nextSection.Id, "S1"));
        Assert.Equal(new[] { olderSection.Id, newSection.Id },
            records.Sections.CoursesForStudent("s1", 1).Items.Select(item => item.Section.Id));
        Assert.Empty(records.Sections.FacultyStudents("F1", null, null, null, 1, term: second.Code).Items);
        Assert.Equal("S1", Assert.Single(records.Sections.FacultyStudents("F2", null, null, null, 1, term: second.Code).Items).Id);
        Assert.Equal(target.Id, records.Classes.ClassForStudent("S1", second.Code)?.Id);
        Assert.Equal(second.Code, records.Classes.MembershipHistory("S1").Last().EndTermCodeExclusive);
        records.Classes.CompleteClass(origin.Id);
        Assert.Throws<AcademicRuleException>(() => records.Sections.AddSection(olderSection with { Id = Guid.NewGuid() }));
        Assert.Empty(new AcademicDataVerifier(new CsvAcademicStore(folder)).Verify(null).Errors);
    }

    [Fact]
    public void PrivateUploadAndGradeHistorySurviveRetriesAndRespectSubmissionVersionAndDeadline()
    {
        var store = new CsvAcademicStore(folder);
        var queries = new CsvAcademicQueries(store);
        var records = new CsvTestRepositories(folder);
        var clock = new MutableClock(new(2027, 2, 10, 8, 0, 0, TimeSpan.Zero));
        var files = new PrivateAssessmentFiles(Path.Combine(folder, "assessment-files"), 3 * 1024 * 1024);
        var work = new CsvAssessmentRepository(store, queries, records.Sections, files, clock, NullLogger<CsvAssessmentRepository>.Instance);
        records.Terms.AddTerm(new("SP", "Spring", new(2027, 1, 1), new(2027, 4, 30)));
        records.Catalog.Register(new("S1", "Student One", "s1@example.test", new(2005, 6, 1), "IT", ""));
        records.Catalog.Register(new("S2", "Student Two", "s2@example.test", new(2005, 6, 2), "IT", ""));
        records.Catalog.AddCourse(new("IT01", "Programming", "IT", true));
        var group = new StudentClass(Guid.NewGuid(), "IT-A", "Class A", "IT", "SP");
        records.Classes.SaveClass(group, false, ["S1"]);
        var teaching = new Section(Guid.NewGuid(), "IT-A-1", "SP", "IT01", "F1", group.Id);
        records.Sections.AddSection(teaching);
        var teacher = new AssessmentActor("F1", null, false);
        var anotherTeacher = new AssessmentActor("F2", null, false);
        var student = new AssessmentActor("student1", "S1", false);
        var outsider = new AssessmentActor("student2", "S2", false);
        var administrator = new AssessmentActor("admin", null, true);
        var deadline = clock.GetUtcNow().AddHours(3);

        Assert.Throws<AcademicRuleException>(() => work.Save(anotherTeacher, null, teaching.Id, "Private", "Instructions", deadline, 100, null, null));
        var id = work.Save(teacher, null, teaching.Id, "Portfolio", "Instructions", deadline, 100, BuildFile("brief.pdf", Pdf()), null);
        Assert.Null(work.Details(id, student));
        Assert.Null(work.Download(id, null, student));
        work.Publish(id, teacher);
        Assert.Null(work.Details(id, outsider));
        Assert.Null(work.Details(id, anotherTeacher));
        Assert.Throws<AcademicRuleException>(() => work.Submit(id, student, BuildFile("report.pdf", "This file is text."u8.ToArray()), 0));
        work.Submit(id, student, BuildFile("report.pdf", Pdf()), 0);
        var initial = work.Details(id, student)!.Row.Submission!;
        Assert.Throws<AcademicRuleException>(() => work.Submit(id, student, BuildFile("traversal.docx", Docx(extraEntry: "../outside")), 1));
        var originalFile = work.Download(id, initial.Id, student);
        Assert.NotNull(originalFile);
        originalFile.Value.Stream.Dispose();
        work.Submit(id, student, BuildFile("report.docx", Docx()), 1);
        var current = work.Details(id, student)!.Row.Submission!;
        Assert.Equal(initial.Id, current.Id);
        Assert.Equal(2, current.Version);
        Assert.False(files.Exists(initial.FileId));
        Assert.Null(work.Download(id, current.Id, outsider));
        Assert.Throws<AcademicRuleException>(() => work.SaveGrade(id, current.Id, teacher, 1, 0, 85, "", ""));
        Assert.Throws<AcademicRuleException>(() => work.SaveGrade(id, current.Id, teacher, 2, 0, 101, "", ""));
        work.SaveGrade(id, current.Id, teacher, 2, 0, 0, "Zero is a recorded grade.", "");
        Assert.Throws<AcademicRuleException>(() => work.SaveGrade(id, current.Id, administrator, 2, 0, 90, "", "Stale edit"));
        Assert.Throws<AcademicRuleException>(() => work.SaveGrade(id, current.Id, administrator, 2, 1, 90, "", ""));
        work.SaveGrade(id, current.Id, administrator, 2, 1, 91.25m, "Reviewed", "Regraded after moderation");
        var grade = work.Details(id, student)!.Row.Grade!;
        Assert.Equal(91.25m, grade.Score);
        Assert.Equal(0, work.History(grade.Id, administrator)[0].PreviousScore);
        Assert.Equal(2, work.History(grade.Id, teacher).Count);
        Assert.Empty(work.History(grade.Id, anotherTeacher));
        Assert.Throws<AcademicRuleException>(() => work.Submit(id, student, BuildFile("third.pdf", Pdf()), 2));
        Assert.Throws<AcademicRuleException>(() => work.Delete(id, teacher));
        Assert.Throws<AcademicRuleException>(() => records.Sections.DeleteSection(teaching.Id));
        var late = work.Save(teacher, null, teaching.Id, "Late test", "Instructions", deadline, 100, null, null);
        work.Publish(late, teacher);
        clock.Now = deadline;
        Assert.Throws<AcademicRuleException>(() => work.Submit(late, student, BuildFile("late.pdf", Pdf()), 0));
        var report = new AcademicDataVerifier(store).Verify(null);
        Assert.Empty(report.Errors);
        Assert.Equal(2, report.TableCounts["files.csv"]);
    }

    private static FormFile BuildFile(string name, byte[] bytes) => new(new MemoryStream(bytes), 0, bytes.Length, "document", name);

    private static byte[] Pdf()
    {
        using var demo = DemoDataSeeder.DemoDocument("sample.pdf").OpenReadStream();
        using var bytes = new MemoryStream();
        demo.CopyTo(bytes);
        return bytes.ToArray();
    }

    private static byte[] Docx(string? extraEntry = null)
    {
        using var bytes = new MemoryStream();
        using (var zip = new ZipArchive(bytes, ZipArchiveMode.Create, leaveOpen: true))
        {
            void Write(string path, string xml)
            {
                using var writer = new StreamWriter(zip.CreateEntry(path).Open(), Encoding.UTF8);
                writer.Write(xml);
            }
            Write("[Content_Types].xml", """<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/></Types>""");
            Write("_rels/.rels", """<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>""");
            Write("word/document.xml", """<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body/></w:document>""");
            if (extraEntry is not null) Write(extraEntry, "Invalid package path");
        }
        return bytes.ToArray();
    }

    private sealed class MutableClock(DateTimeOffset now) : TimeProvider
    {
        internal DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);
}
