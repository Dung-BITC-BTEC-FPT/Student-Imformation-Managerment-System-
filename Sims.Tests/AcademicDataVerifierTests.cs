using System.Security.Cryptography;
using Sims.Academics;
using Sims.Infrastructure;

namespace Sims.Tests;

public sealed class AcademicDataVerifierTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("sims-verify-").FullName;

    [Fact]
    public void ReadOnlyModeReportsMissingFilesWithoutCreatingThem()
    {
        var store = new CsvAcademicStore(directory, initialize: false);
        var result = new AcademicDataVerifier(store).Verify(null);
        Assert.Equal(16, result.Errors.Count);
        Assert.Empty(Directory.EnumerateFileSystemEntries(directory));
    }

    [Fact]
    public void LegacyProgramHeaderIsReportedWithoutCreatingFalseOrphans()
    {
        var store = new CsvAcademicStore(directory);
        File.WriteAllText(Path.Combine(directory, "programs.csv"), "Code,Name\nIT,Computing\n");
        store.Students.Replace([new("S01", "Test student", "s01@example.test", new(2004, 1, 1), "IT", "")]);
        var before = Fingerprints();
        var report = new AcademicDataVerifier(store).Verify(null);
        Assert.Empty(report.Errors);
        Assert.Contains("programs.csv: supported legacy header.", Assert.Single(report.Warnings));
        Assert.Equal(before, Fingerprints());
    }

    [Fact]
    public void ReportsDuplicateOrphanAndIdentityProblemsWithoutChangingFiles()
    {
        var store = new CsvAcademicStore(directory);
        var classId = Guid.NewGuid();
        var sectionId = Guid.NewGuid();
        var orphan = Guid.NewGuid();
        store.Students.Replace([new("S01", "Test student", "s01@example.test", new(2004, 1, 1), "IT", "")]);
        store.Terms.Replace([new("T1", "Term", new(2027, 1, 1), new(2027, 2, 1))]);
        store.Courses.Replace([new("C1", "Course", "IT", true)]);
        store.Classes.Replace([new(classId, "C-A", "Class", "IT", "T1")]);
        store.ClassEnrollments.Replace([new(classId, "S01")]);
        store.Sections.Replace([new(sectionId, "SEC", "T1", "C1", "F1", classId)]);
        var identity = new AcademicIdentityReferences(new HashSet<string> { "F1" }, [("student-account", "S01")]);
        var verifier = new AcademicDataVerifier(store);
        Assert.Empty(verifier.Verify(identity).Errors);

        const string duplicate = "s01,Duplicate,duplicate@example.test,Not Specified,2004-01-01,IT,,True";
        File.AppendAllLines(Path.Combine(directory, "students.csv"), [duplicate, "broken,row"]);
        store.Sections.Replace(store.Sections.Read().Append(new(orphan, "ORPHAN", "T1", "C1", "F404", Guid.NewGuid())));
        store.Results.Replace([new(Guid.NewGuid(), "S02", sectionId, ResultGrade.Pass, "", "Former faculty", DateTimeOffset.UtcNow)]);
        store.Meetings.Replace([
            new(Guid.NewGuid(), sectionId, DayOfWeek.Monday, new(9, 0), new(10, 0), "Room A"),
            new(Guid.NewGuid(), sectionId, DayOfWeek.Monday, new(9, 30), new(10, 30), "Room B")
        ]);
        var before = Fingerprints();
        var report = verifier.Verify(identity);
        Assert.Contains(report.Errors, issue => issue.Contains("students.csv") && issue.Contains("Duplicate key"));
        Assert.Contains(report.Errors, issue => issue.Contains("Incorrect field count"));
        Assert.Contains(report.Errors, issue => issue.Contains(orphan.ToString()) && issue.Contains("Unknown class"));
        Assert.Contains(report.Errors, issue => issue.Contains("F404") && issue.Contains("Faculty"));
        Assert.Contains(report.Errors, issue => issue.Contains("not enrolled"));
        Assert.Contains(report.Errors, issue => issue.Contains("already has a meeting"));
        Assert.Equal(before, Fingerprints());
    }

    private string[] Fingerprints() => Directory.GetFiles(directory).Order(StringComparer.Ordinal)
        .Select(file => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)))).ToArray();

    public void Dispose() => Directory.Delete(directory, recursive: true);
}
