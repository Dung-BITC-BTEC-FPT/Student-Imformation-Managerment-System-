namespace Sims.Academics;

public enum ResultGrade { Pass, Fail }

public sealed record AcademicResult(Guid Id, string StudentId, Guid SectionId, ResultGrade Result, string Remarks,
    string UpdatedBy, DateTimeOffset UpdatedAt);
public sealed record AcademicResultEntry(AcademicResult Record, SectionEntry Section);
public sealed record AcademicResultFilter(string? Query, string? Term, Guid? ClassId, string? Course, ResultGrade? Grade);

public interface IAcademicResults
{
    AcademicResult? FindResult(Guid sectionId, string studentId);
    IReadOnlyDictionary<string, AcademicResult> RosterResults(Guid sectionId, IEnumerable<string> studentIds);
    Page<AcademicResultEntry> ResultsFor(string studentId, int page);
    Page<AcademicResultEntry> SearchResults(AcademicResultFilter filter, int page);
    (int Passed, int Failed) SummaryFor(string studentId);
    (int Passed, int Failed) SummaryForSections(IReadOnlySet<Guid> sectionIds);
    void SaveResult(Guid sectionId, string studentId, string facultyId, ResultGrade grade, string remarks, string? accountId = null);
}
