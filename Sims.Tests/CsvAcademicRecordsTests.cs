using Sims.Academics;
using Sims.Infrastructure;

namespace Sims.Tests;

public sealed class CsvAcademicRecordsTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("sims-csv-").FullName;

    private CsvTestRepositories Open() => new(folder);

    [Fact]
    public void LegacyStudentAndProgramFilesDefaultToActiveAndUpgradeOnWrite()
    {
        File.WriteAllLines(Path.Combine(folder, "programs.csv"), ["Code,Name", "IT,Computing"]);
        File.WriteAllLines(Path.Combine(folder, "students.csv"),
            ["Id,Name,Email,BirthDate,ProgramCode,AcademicRecord", "SV01,Legacy Student,legacy@example.test,2004-01-01,IT,"]);
        var store = Open();
        var student = Assert.Single(store.Catalog.FindStudents(null, 1, "IT", isActive: true).Items);
        Assert.True(Assert.Single(store.Catalog.Programs()).IsActive);
        store.Catalog.UpdateStudent(student with { IsActive = false });
        store.Catalog.SaveProgram(new("IT", "Computing", false), editing: true);
        Assert.False(Open().Catalog.FindStudent(student.Id)?.IsActive);
        Assert.False(Assert.Single(Open().Catalog.Programs()).IsActive);
        Assert.Empty(Open().Catalog.FindStudents(null, 1, isActive: true).Items);
    }

    [Fact]
    public void RegistrationPersistsVietnameseAndQuotedMultilineFields()
    {
        var original = CreateStudent("SV01") with
        {
            Name = "Nguyễn, Mai",
            AcademicRecord = "Chuyển ngành \"Thiết kế\"\r\nKỳ 2"
        };
        Open().Catalog.Register(original);

        var restored = Open().Catalog.FindStudent("sv01");

        Assert.Equal(original, restored);
    }

    [Fact]
    public void RejectsDuplicateStudentIdIgnoringCase()
    {
        var records = Open();
        records.Catalog.Register(CreateStudent("SV01"));

        Assert.Throws<AcademicRuleException>(() => records.Catalog.Register(CreateStudent("sv01")));
        Assert.Single(records.Catalog.FindStudents(null, 1).Items);
    }

    [Fact]
    public void RejectsUnknownProgramAndFutureBirthDate()
    {
        var records = Open();

        Assert.Throws<AcademicRuleException>(() => records.Catalog.Register(CreateStudent("SV01") with { ProgramCode = "XYZ" }));
        Assert.Throws<AcademicRuleException>(() => records.Catalog.Register(CreateStudent("SV02") with
        {
            BirthDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5))
        }));
        Assert.Empty(records.Catalog.FindStudents(null, 1).Items);
    }

    [Fact]
    public void AssignmentEnforcesProgramStatusAndUniqueness()
    {
        var records = Open();
        records.Catalog.Register(CreateStudent("SV01"));
        records.Catalog.AddCourse(new("IT01", "Lập trình", "IT", true));
        records.Catalog.AddCourse(new("IT02", "Cấu trúc dữ liệu", "IT", false));
        records.Catalog.AddCourse(new("BUS01", "Marketing", "BUS", true));

        records.Terms.AddTerm(new("TERM", "Term", new(2027, 1, 1), new(2027, 4, 1)));
        var group = Guid.NewGuid();
        records.Classes.SaveClass(new(group, "IT-A", "IT class", "IT", "TERM"), false, ["SV01"]);
        var section = new Section(Guid.NewGuid(), "SEC-A", "TERM", "IT01", "faculty", group);
        records.Sections.AddSection(section);

        Assert.Throws<AcademicRuleException>(() => records.Sections.AddSection(section with { Id = Guid.NewGuid(), Code = "SEC-B" }));
        Assert.Throws<AcademicRuleException>(() => records.Sections.AddSection(section with { Id = Guid.NewGuid(), Code = "SEC-B", CourseCode = "IT02" }));
        Assert.Throws<AcademicRuleException>(() => records.Sections.AddSection(section with { Id = Guid.NewGuid(), Code = "SEC-B", CourseCode = "BUS01" }));
        Assert.Throws<AcademicRuleException>(() => records.Classes.AddClassStudents(group, ["MISSING"]));
        Assert.Throws<AcademicRuleException>(() => records.Sections.AddSection(section with { Id = Guid.NewGuid(), Code = "SEC-B", CourseCode = "MISSING" }));
        Assert.Equal("Lập trình", Assert.Single(Open().Sections.CoursesForStudent("SV01", 1).Items).CourseName);
        Assert.Equal("IT01", Assert.Single(records.Catalog.FindCourses(null, 1, "IT", activeOnly: true).Items).Code);
    }

    [Fact]
    public void CourseEditsPreserveEnrollmentHistory()
    {
        var records = Open();
        var course = new Course("IT01", "Lập trình", "IT", true);
        records.Catalog.Register(CreateStudent("SV01"));
        records.Catalog.AddCourse(course);
        records.Terms.AddTerm(new("TERM", "Term", new(2027, 1, 1), new(2027, 4, 1)));
        var group = Guid.NewGuid();
        records.Classes.SaveClass(new(group, "IT-A", "IT class", "IT", "TERM"), false, ["SV01"]);
        var section = new Section(Guid.NewGuid(), "SEC-A", "TERM", "IT01", "faculty", group);
        records.Sections.AddSection(section);

        Assert.Throws<AcademicRuleException>(() => records.Catalog.AddCourse(course with { Code = "it01" }));
        Assert.Throws<AcademicRuleException>(() => records.Catalog.UpdateCourse(course with { ProgramCode = "BUS" }));
        records.Catalog.UpdateCourse(course with { IsActive = false, Title = "Lập trình hướng đối tượng" });

        var enrollment = Assert.Single(Open().Sections.CoursesForStudent("SV01", 1).Items);
        Assert.Equal("Lập trình hướng đối tượng", enrollment.CourseName);
        Assert.False(Open().Catalog.FindCourse(enrollment.Section.CourseCode)?.IsActive);
    }

    [Fact]
    public void StreamsAndPaginatesLargeStudentData()
    {
        var records = Open();
        var dataPath = Path.Combine(folder, "students.csv");
        using (var writer = File.AppendText(dataPath))
        {
            for (var index = 0; index < 100_000; index++)
                writer.WriteLine($"SV{index:D6},Sinh viên {index},student@example.test,Not Specified,2004-01-01,IT,,True");
        }

        var first = records.Catalog.FindStudents("sinh viên", 1);
        var last = records.Catalog.FindStudents(null, 4000);

        Assert.Equal(25, first.Items.Count);
        Assert.True(first.HasNext);
        Assert.False(first.HasPrevious);
        Assert.Equal("SV099999", last.Items[^1].Id);
        Assert.False(last.HasNext);
        Assert.Equal("SV099999", Assert.Single(records.Catalog.FindStudents("sv099999", 1).Items).Id);
    }

    [Fact]
    public async Task ConcurrentRegistrationsAreSerializedAcrossStoreInstances()
    {
        var firstStore = Open();
        var secondStore = Open();
        var results = await Task.WhenAll(
            Task.Run(() => TryRegister(firstStore, CreateStudent("SV01"))),
            Task.Run(() => TryRegister(secondStore, CreateStudent("SV01"))),
            Task.Run(() => TryRegister(secondStore, CreateStudent("SV02"))));

        Assert.Equal(2, results.Count(seen => seen));
        Assert.Equal(2, Open().Catalog.FindStudents(null, 1).Items.Count);
    }

    private static bool TryRegister(CsvTestRepositories records, Student student)
    {
        try
        {
            records.Catalog.Register(student);
            return true;
        }
        catch (AcademicRuleException)
        {
            return false;
        }
    }

    private static Student CreateStudent(string id) =>
        new(id, "Sinh viên thử nghiệm", "student@example.test", new(2004, 1, 1), "IT", "");

    [Fact]
    public void FacultyProfileCodesAreAssignedIndependentlyOfIdentity()
    {
        var faculty = new CsvFacultyRepository(new CsvAcademicStore(folder));
        var first = faculty.CreateWithNextId(new("", "First teacher", "first@example.test", ProfileGender.NotSpecified));
        faculty.Save(new("F03", "Imported teacher", "imported@example.test", ProfileGender.NotSpecified), editing: false);
        var next = faculty.CreateWithNextId(new("", "Next teacher", "next@example.test", ProfileGender.NotSpecified));

        Assert.Equal("F01", first.Id);
        Assert.Equal("F04", next.Id);
        Assert.Equal(3, faculty.Profiles().Count);
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);
}
