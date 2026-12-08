using System.Globalization;
using Sims.Academics;
using static Sims.Academics.Pagination;
using static Sims.Infrastructure.CsvQueries;

namespace Sims.Infrastructure;

internal sealed class CsvAcademicResults(CsvAcademicStore store, CsvAcademicQueries queries, IStudentDirectory records, ISectionRecords sections, TimeProvider clock) : IAcademicResults
{
    private CsvTable<AcademicResult> Results => store.Results;

    public AcademicResult? FindResult(Guid sectionId, string studentId) => Results.Read()
        .FirstOrDefault(item => item.SectionId == sectionId && Same(item.StudentId, studentId));

    public (int Passed, int Failed) SummaryFor(string studentId) =>
        Summarize(Results.Read().Where(item => Same(item.StudentId, studentId)));

    public (int Passed, int Failed) SummaryForSections(IReadOnlySet<Guid> sectionIds) =>
        sectionIds.Count == 0 ? (0, 0) : Summarize(Results.Read().Where(item => sectionIds.Contains(item.SectionId)));

    private static (int Passed, int Failed) Summarize(IEnumerable<AcademicResult> results)
    {
        var passed = 0;
        var failed = 0;
        foreach (var item in results)
        {
            if (item.Result == ResultGrade.Pass) passed++;
            else if (item.Result == ResultGrade.Fail) failed++;
        }
        return (passed, failed);
    }

    public IReadOnlyDictionary<string, AcademicResult> RosterResults(Guid sectionId, IEnumerable<string> studentIds)
    {
        var ids = studentIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var matches = new Dictionary<string, AcademicResult>(StringComparer.OrdinalIgnoreCase);
        if (ids.Count == 0)
            return matches;
        foreach (var item in Results.Read())
        {
            if (item.SectionId == sectionId && ids.Remove(item.StudentId))
                matches.Add(item.StudentId, item);
            if (ids.Count == 0)
                break;
        }
        return matches;
    }

    public Page<AcademicResultEntry> ResultsFor(string studentId, int page)
    {
        var entries = Paginate(Results.Read().Where(result => Same(studentId, result.StudentId)), page);
        var ids = entries.Items.Select(item => item.SectionId).ToHashSet();
        var details = queries.WithCourseNames(queries.ReadSections().Where(item => ids.Contains(item.Id)).ToArray())
            .ToDictionary(item => item.Section.Id);
        return new(entries.Items.Select(item => new AcademicResultEntry(item,
            details.TryGetValue(item.SectionId, out var section) ? section
                : throw new InvalidDataException($"academic-records.csv: result {item.Id} references missing section {item.SectionId}."))
            ).ToArray(), entries.Number, entries.HasNext);
    }

    public Page<AcademicResultEntry> SearchResults(AcademicResultFilter filter, int page)
    {
        var allSections = queries.ReadSections().ToDictionary(item => item.Id);
        var selected = allSections.Values.Where(item => (string.IsNullOrEmpty(filter.Term) || Same(item.TermCode, filter.Term))
            && (filter.ClassId is null || item.ClassId == filter.ClassId)
            && (string.IsNullOrEmpty(filter.Course) || Same(item.CourseCode, filter.Course))).ToArray();
        var bySection = queries.WithCourseNames(selected).ToDictionary(item => item.Section.Id);
        var studentIds = string.IsNullOrWhiteSpace(filter.Query) ? null
            : queries.SearchStudents(filter.Query).Select(item => item.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var rows = Paginate(Results.Read().Select(item => allSections.ContainsKey(item.SectionId) ? item
                : throw new InvalidDataException($"academic-records.csv: result {item.Id} references missing section {item.SectionId}."))
            .Where(item => bySection.ContainsKey(item.SectionId)
            && (studentIds is null || studentIds.Contains(item.StudentId)) && (filter.Grade is null || item.Result == filter.Grade)), page);
        return new(rows.Items.Select(item => new AcademicResultEntry(item, bySection[item.SectionId])).ToArray(), rows.Number, rows.HasNext);
    }

    public void SaveResult(Guid sectionId, string studentId, string facultyId, ResultGrade grade, string remarks, string? accountId = null)
    {
        using var writeLock = store.Writes.Acquire();
        var section = queries.RequireSection(sectionId);
        if (section.FacultyId != facultyId)
            throw new AcademicRuleException("This class is no longer assigned to your account.");
        var student = records.FindStudent(studentId);
        if (student is null || !sections.IsEnrolled(sectionId, student.Id))
            throw new AcademicRuleException("The student is not enrolled in this class.");
        if (!Enum.IsDefined(grade) || remarks.Length > 2000)
            throw new AcademicRuleException("Choose a valid result and enter up to 2,000 characters for remarks.");

        var existing = FindResult(sectionId, student.Id);
        var entry = new AcademicResult(existing?.Id ?? Guid.NewGuid(), student.Id, sectionId, grade, remarks,
            accountId ?? facultyId, clock.GetUtcNow());
        Results.Replace(existing is null ? Results.Read().Append(entry)
            : Results.Read().Select(item => item.Id == existing.Id ? entry : item));
    }

    internal static CsvTable<AcademicResult> CreateTable(string directory) =>
        new(Path.Combine(directory, "academic-records.csv"),
            ["Id", "StudentId", "SectionId", "Result", "Remarks", "UpdatedBy", "UpdatedAtUtc"],
            row => new(Guid.Parse(row[0]), row[1], Guid.Parse(row[2]), Enum.Parse<ResultGrade>(row[3]),
                row[4], row[5], DateTimeOffset.ParseExact(row[6], "O", CultureInfo.InvariantCulture)),
            result => [result.Id.ToString(), result.StudentId, result.SectionId.ToString(), result.Result.ToString(),
                result.Remarks, result.UpdatedBy, result.UpdatedAt.ToString("O", CultureInfo.InvariantCulture)]);
}
