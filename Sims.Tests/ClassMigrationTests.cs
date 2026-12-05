using Sims.Academics;
using Sims.Infrastructure;

namespace Sims.Tests;

public sealed class ClassMigrationTests : IDisposable
{
    private readonly string path = Directory.CreateTempSubdirectory("sims-migration-").FullName;

    [Fact]
    public void MigratesSectionAndPreservesMeetingAndResultIdsOnRepeatedStartup()
    {
        var section = Guid.NewGuid();
        var meeting = Guid.NewGuid();
        var result = Guid.NewGuid();
        WriteLegacy(section, meeting, result);
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var store = new CsvTestRepositories(path);
            Assert.Equal(section, Assert.Single(store.Classes.Classes()).Id);
            Assert.Equal(section, store.Sections.FindSection(section)!.Id);
            Assert.Equal(meeting, Assert.Single(store.Schedule.MeetingsFor(section)).Id);
            Assert.Contains(result.ToString(), File.ReadAllText(Path.Combine(path, "academic-records.csv")));
            Assert.Equal("S01", Assert.Single(store.Sections.SectionRoster(section, 1).Items).Id);
        }
        Assert.Contains("ClassId", File.ReadLines(Path.Combine(path, "sections.csv")).First());
        Assert.Contains("OTHER", File.ReadAllText(Path.Combine(path, "legacy-section-schema", "unmapped-course-assignments.txt")));
    }

    [Fact]
    public void AmbiguousRosterIsReportedBeforeActivatingTheNewSchema()
    {
        var section = Guid.NewGuid();
        WriteLegacy(section, Guid.NewGuid(), Guid.NewGuid());
        var second = Guid.NewGuid();
        File.AppendAllText(Path.Combine(path, "sections.csv"), $"{second},SEC02,TERM,IT01,F01\n");
        File.AppendAllText(Path.Combine(path, "section-enrollments.csv"), $"{second},S01\n");
        Assert.Throws<InvalidDataException>(() => new CsvTestRepositories(path));
        Assert.Contains("TermCode", File.ReadLines(Path.Combine(path, "sections.csv")).First());
        Assert.False(File.Exists(Path.Combine(path, "classes.csv")));
        Assert.Contains("Ambiguous roster", File.ReadAllText(Path.Combine(path, "legacy-section-schema", "migration-errors.txt")));
    }

    [Fact]
    public void InterruptedMigrationKeepsTheOldSchemaAndCanBeRetried()
    {
        var section = Guid.NewGuid();
        WriteLegacy(section, Guid.NewGuid(), Guid.NewGuid());
        var blocked = Path.Combine(path, "class-enrollments.csv");
        Directory.CreateDirectory(blocked);
        var error = Record.Exception(() => new CsvTestRepositories(path));
        Assert.True(error is IOException or UnauthorizedAccessException);
        Assert.Contains("TermCode", File.ReadLines(Path.Combine(path, "sections.csv")).First());
        Assert.True(File.Exists(Path.Combine(path, "section-enrollments.csv")));
        Directory.Delete(blocked);
        var store = new CsvTestRepositories(path);
        Assert.Equal(section, Assert.Single(store.Classes.Classes()).Id);
        Assert.Equal("S01", Assert.Single(store.Sections.SectionRoster(section, 1).Items).Id);
    }

    private void WriteLegacy(Guid section, Guid meeting, Guid result)
    {
        Write("students.csv", "Id,Name,Email,BirthDate,ProgramCode,AcademicRecord\nS01,Student,s01@example.test,2004-01-01,IT,\n");
        Write("courses.csv", "Code,Title,ProgramCode,IsActive\nIT01,Programming,IT,True\n");
        Write("terms.csv", "Code,Name,StartDate,EndDate\nTERM,Demo,2026-01-01,2026-03-31\n");
        Write("sections.csv", $"Id,Code,TermCode,CourseCode,FacultyId\n{section},SEC01,TERM,IT01,F01\n");
        Write("section-enrollments.csv", $"SectionId,StudentId\n{section},S01\n");
        Write("meetings.csv", $"Id,SectionId,Day,Start,End,Room\n{meeting},{section},Monday,09:00,10:00,Room A\n");
        Write("academic-records.csv", $"Id,StudentId,SectionId,Result,Remarks,UpdatedBy,UpdatedAtUtc\n{result},S01,{section},Pass,Demo,F01,2026-01-01T00:00:00.0000000+00:00\n");
        Write("enrollments.csv", "StudentId,CourseCode,AssignedAtUtc\nS01,IT01,2026-01-01T00:00:00.0000000+00:00\nS01,OTHER,2026-01-01T00:00:00.0000000+00:00\n");
    }

    private void Write(string file, string contents) => File.WriteAllText(Path.Combine(path, file), contents);
    public void Dispose() => Directory.Delete(path, recursive: true);
}
