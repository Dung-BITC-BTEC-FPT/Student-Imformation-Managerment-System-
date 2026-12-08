using Sims.Academics;

namespace Sims.Application;

public interface IAssessmentQueries
{
    IReadOnlyList<SectionEntry> TeachingOptions(AssessmentActor actor);
    IReadOnlyList<AssessmentRow> List(AssessmentActor actor, string? term, Guid? group, string? course, string? search);
    AssignmentDetails? Details(Guid id, AssessmentActor actor);
    IReadOnlyList<AssessmentGradeRow> Grades(AssessmentActor actor, string? term, Guid? group, string? course, Guid? assignmentId, string? search);
    IReadOnlyList<GradeChange> History(Guid gradeId, AssessmentActor actor);
    IReadOnlyList<SubmissionReviewRow> Submissions(AssessmentActor actor, string? term, Guid? group, string? course,
        Guid? assignmentId, string? search, bool? graded);
    AssessmentOverview Dashboard(AssessmentActor actor, string? term);
    (PrivateFile File, Stream Stream)? Download(Guid id, Guid? submissionId, AssessmentActor actor);
}

public interface IAssessmentCommands
{
    Guid Save(AssessmentActor actor, Guid? id, Guid sectionId, string title, string description,
        DateTimeOffset dueAt, decimal maxScore, IFormFile? brief, DateTimeOffset? expectedUpdate);
    void Publish(Guid id, AssessmentActor actor);
    void Delete(Guid id, AssessmentActor actor);
    void Submit(Guid id, AssessmentActor actor, IFormFile upload, int expectedVersion);
    void SaveGrade(Guid id, Guid submissionId, AssessmentActor actor, int submissionVersion, int gradeVersion,
        decimal score, string feedback, string reason);
}

internal readonly record struct AssessmentFilter(string? Term, Guid? ClassId, string? Course, string? Search)
{
    internal bool Matches(Assignment assignment, Section section) =>
        (string.IsNullOrEmpty(Term) || string.Equals(section.TermCode, Term, StringComparison.OrdinalIgnoreCase))
        && (ClassId is null || section.ClassId == ClassId)
        && (string.IsNullOrEmpty(Course) || string.Equals(section.CourseCode, Course, StringComparison.OrdinalIgnoreCase))
        && (string.IsNullOrEmpty(Search) || assignment.Title.Contains(Search, StringComparison.OrdinalIgnoreCase)
            || section.CourseCode.Contains(Search, StringComparison.OrdinalIgnoreCase));
}
