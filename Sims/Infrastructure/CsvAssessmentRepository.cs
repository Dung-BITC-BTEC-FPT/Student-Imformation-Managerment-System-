using Sims.Academics;
using Sims.Application;
using static Sims.Infrastructure.CsvQueries;

namespace Sims.Infrastructure;

internal sealed class CsvAssessmentRepository : IAssessmentQueries, IAssessmentCommands
{
    private readonly CsvAcademicStore data;
    private readonly CsvAcademicQueries queries;
    private readonly ISectionRecords sections;
    private readonly PrivateAssessmentFiles files;
    private readonly TimeProvider clock;
    private readonly ILogger<CsvAssessmentRepository> log;
    private readonly CsvGradeLedger gradeLedger;

    internal CsvAssessmentRepository(CsvAcademicStore data, CsvAcademicQueries queries, ISectionRecords sections,
        PrivateAssessmentFiles files, TimeProvider clock, ILogger<CsvAssessmentRepository> log)
    {
        this.data = data;
        this.queries = queries;
        this.sections = sections;
        this.files = files;
        this.clock = clock;
        this.log = log;
        gradeLedger = new(data.Assessments);
    }

    private CsvAssessmentTables Tables => data.Assessments;

    public IReadOnlyList<SectionEntry> TeachingOptions(AssessmentActor actor) =>
        queries.WithCourseNames(queries.ReadSections().Where(item => CanTeach(actor, item))
            .OrderBy(item => item.TermCode).ThenBy(item => item.ClassCode).ThenBy(item => item.CourseCode).ToArray());

    public IReadOnlyList<AssessmentRow> List(AssessmentActor actor, string? term, Guid? group, string? course, string? search)
    {
        using var gate = data.Writes.Acquire();
        RecoverGrade();
        var context = queries.ReadSections().ToDictionary(item => item.Id);
        var submissions = actor.StudentId is { } studentId
            ? Tables.Submissions.Read().Where(item => Same(item.StudentId, studentId)).ToDictionary(item => item.AssignmentId)
            : [];
        var grades = actor.StudentId is null ? [] : Tables.Grades.Read().ToDictionary(item => item.SubmissionId);
        var titles = data.Courses.Read().ToDictionary(item => item.Code, item => item.Title, StringComparer.OrdinalIgnoreCase);
        var memberships = actor.StudentId is { } id ? queries.ClassIdsForStudentByTerm(id) : null;
        var filter = new AssessmentFilter(term, group, course, search?.Trim());
        return Tables.Assignments.Read()
            .Where(item => context.TryGetValue(item.SectionId, out var section)
                && (memberships is null ? CanReview(actor, section)
                    : item.Status == AssignmentStatus.Published && (submissions.ContainsKey(item.Id)
                        || memberships.TryGetValue(section.TermCode, out var classes) && classes.Contains(section.ClassId)))
                && filter.Matches(item, section))
            .OrderBy(item => item.DueAtUtc).ThenBy(item => item.Title)
            .Select(item =>
            {
                var section = context[item.SectionId];
                var submission = submissions.GetValueOrDefault(item.Id);
                return new AssessmentRow(item, section, titles.GetValueOrDefault(section.CourseCode, section.CourseCode), submission,
                    submission is null ? null : grades.GetValueOrDefault(submission.Id));
            }).ToArray();
    }

    public AssignmentDetails? Details(Guid id, AssessmentActor actor)
    {
        using var gate = data.Writes.Acquire();
        RecoverGrade();
        var assignment = Find(id);
        var section = assignment is null ? null : sections.FindSection(assignment.SectionId);
        if (assignment is null || section is null || !CanRead(actor, assignment, section)) return null;

        var submissions = Tables.Submissions.Read().Where(item => item.AssignmentId == id)
            .ToDictionary(item => item.StudentId, StringComparer.OrdinalIgnoreCase);
        var grades = Tables.Grades.Read().ToDictionary(item => item.SubmissionId);
        var metadata = Tables.Files.Read().ToDictionary(item => item.Id);
        var mine = actor.StudentId is { } studentId ? submissions.GetValueOrDefault(studentId) : null;
        var studentIds = actor.StudentId is { } student
            ? new HashSet<string>([student], StringComparer.OrdinalIgnoreCase)
            : queries.RosterIds(section).Concat(submissions.Keys).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var students = data.Students.Read().Where(item => studentIds.Contains(item.Id)).OrderBy(item => item.Name)
            .Select(item =>
            {
                var submission = submissions.GetValueOrDefault(item.Id);
                return new AssessmentSubmission(item, submission, submission is null ? null : grades.GetValueOrDefault(submission.Id),
                    submission is null ? null : metadata.GetValueOrDefault(submission.FileId));
            }).ToArray();
        var title = data.Courses.Read().First(item => Same(item.Code, section.CourseCode)).Title;
        return new(new(assignment, section, title, mine, mine is null ? null : grades.GetValueOrDefault(mine.Id)),
            assignment.BriefFileId is { } brief ? metadata.GetValueOrDefault(brief) : null, students,
            actor.StudentId is not null, actor.IsAdministrator, actor.StudentId is { } enrolled && sections.IsEnrolled(section.Id, enrolled));
    }

    public Guid Save(AssessmentActor actor, Guid? id, Guid sectionId, string title, string description,
        DateTimeOffset dueAt, decimal maxScore, IFormFile? brief, DateTimeOffset? expectedUpdate)
    {
        using var gate = data.Writes.Acquire();
        RecoverGrade();
        RecoverFiles();
        var previous = id is { } key ? Find(key) ?? throw new AcademicRuleException("The assignment no longer exists.") : null;
        var section = sections.FindSection(previous?.SectionId ?? sectionId);
        if (section is null || !CanTeach(actor, section))
            throw new AcademicRuleException("Choose a subject assigned to your account.");
        if (previous is not null && previous.UpdatedAtUtc != expectedUpdate)
            throw new AcademicRuleException("The assignment changed. Reload the assignment before editing again.");
        var now = clock.GetUtcNow();
        var hasSubmissions = previous is not null && Tables.Submissions.Read().Any(item => item.AssignmentId == previous.Id);
        if (title.Trim().Length is 0 or > 150 || description.Trim().Length is 0 or > 5000)
            throw new AcademicRuleException("Enter a title and description within the allowed lengths.");
        if ((previous is null || dueAt != previous.DueAtUtc) && (dueAt <= now || hasSubmissions && dueAt < previous!.DueAtUtc))
            throw new AcademicRuleException("Choose a future deadline. A deadline with submissions can only be extended.");
        if (maxScore <= 0 || maxScore > 1000 || decimal.Round(maxScore, 2) != maxScore)
            throw new AcademicRuleException("Maximum score must be between 0.01 and 1000 with up to two decimal places.");
        if (hasSubmissions && maxScore != previous!.MaxScore && HasGrades(previous.Id))
            throw new AcademicRuleException("The maximum score is locked because grades have been recorded.");
        var briefId = brief is null ? previous?.BriefFileId : SaveFile(brief, actor.AccountId, now);
        var item = new Assignment(previous?.Id ?? Guid.NewGuid(), section.Id, title.Trim(), description.Trim(), briefId,
            dueAt.ToUniversalTime(), maxScore, previous?.Status ?? AssignmentStatus.Draft, previous?.CreatedBy ?? actor.AccountId,
            previous?.CreatedAtUtc ?? now, now);
        Tables.Assignments.Replace(Tables.Assignments.Read().Where(row => row.Id != item.Id).Append(item));
        RecoverFiles();
        return item.Id;
    }

    public void Publish(Guid id, AssessmentActor actor)
    {
        using var gate = data.Writes.Acquire();
        var assignment = RequireTeaching(id, actor);
        var now = clock.GetUtcNow();
        if (assignment.DueAtUtc <= now)
            throw new AcademicRuleException("Extend the deadline before publishing this assignment.");
        if (assignment.Status == AssignmentStatus.Published) return;
        Tables.Assignments.Replace(Tables.Assignments.Read().Select(item => item.Id == id
            ? item with { Status = AssignmentStatus.Published, UpdatedAtUtc = now } : item));
    }

    public void Delete(Guid id, AssessmentActor actor)
    {
        using var gate = data.Writes.Acquire();
        RequireTeaching(id, actor);
        if (Tables.Submissions.Read().Any(item => item.AssignmentId == id))
            throw new AcademicRuleException("An assignment with submissions cannot be deleted.");
        Tables.Assignments.Replace(Tables.Assignments.Read().Where(item => item.Id != id));
        RecoverFiles();
    }

    public void Submit(Guid id, AssessmentActor actor, IFormFile upload, int expectedVersion)
    {
        using var gate = data.Writes.Acquire();
        RecoverGrade();
        RecoverFiles();
        var assignment = Find(id);
        if (assignment?.Status != AssignmentStatus.Published || actor.StudentId is not { } studentId
            || !sections.IsEnrolled(assignment.SectionId, studentId))
            throw new AcademicRuleException("This assignment is unavailable for submission.");
        var now = clock.GetUtcNow();
        if (now >= assignment.DueAtUtc)
            throw new AcademicRuleException("The submission deadline has passed.");
        var previous = Tables.Submissions.Read().FirstOrDefault(item => item.AssignmentId == id && Same(item.StudentId, studentId));
        if ((previous?.Version ?? 0) != expectedVersion)
            throw new AcademicRuleException("The submission changed. Reload before uploading a replacement.");
        if (previous is not null && Tables.Grades.Read().Any(item => item.SubmissionId == previous.Id))
            throw new AcademicRuleException("The submission has been graded.");
        var fileId = SaveFile(upload, actor.AccountId, now);
        var submittedAt = clock.GetUtcNow();
        if (submittedAt >= assignment.DueAtUtc)
        {
            RecoverFiles();
            throw new AcademicRuleException("The submission deadline passed before the upload could be saved.");
        }
        var replacement = new Submission(previous?.Id ?? Guid.NewGuid(), id, studentId, fileId, submittedAt, expectedVersion + 1);
        Tables.Submissions.Replace(Tables.Submissions.Read().Where(item => item.Id != replacement.Id).Append(replacement));
        RecoverFiles();
    }

    public void SaveGrade(Guid id, Guid submissionId, AssessmentActor actor, int submissionVersion, int gradeVersion,
        decimal score, string feedback, string reason)
    {
        using var gate = data.Writes.Acquire();
        RecoverGrade();
        var assignment = Find(id);
        var section = assignment is null ? null : sections.FindSection(assignment.SectionId);
        if (assignment is null || section is null || !CanReview(actor, section))
            throw new AcademicRuleException("This assignment is unavailable for grading.");
        var submission = Tables.Submissions.Read().FirstOrDefault(item => item.Id == submissionId && item.AssignmentId == id);
        var previous = Tables.Grades.Read().FirstOrDefault(item => item.SubmissionId == submissionId);
        if (submission is null || submission.Version != submissionVersion || (previous?.Version ?? 0) != gradeVersion)
            throw new AcademicRuleException("The submission or grade changed. Reload the page before grading again.");
        if (!files.Exists(submission.FileId))
            throw new AcademicRuleException("The submitted document is unavailable. Restore it before grading.");
        if (score < 0 || score > assignment.MaxScore || decimal.Round(score, 2) != score)
            throw new AcademicRuleException($"Enter a score from 0 to {assignment.MaxScore:0.##}, with up to two decimal places.");
        if (feedback.Length > 4000 || reason.Length > 500 || previous is not null && string.IsNullOrWhiteSpace(reason))
            throw new AcademicRuleException("Enter a reason when changing a grade and keep feedback and reason within the allowed lengths.");
        var now = clock.GetUtcNow();
        var grade = new Grade(previous?.Id ?? Guid.NewGuid(), submission.Id, submission.Version, score, feedback.Trim(),
            actor.AccountId, now, gradeVersion + 1);
        var history = new GradeChange(Guid.NewGuid(), grade.Id, previous?.Score, score, previous?.Feedback ?? "", grade.Feedback,
            actor.AccountId, now, reason.Trim(), grade.Version);
        gradeLedger.Save(grade, history);
    }

    public IReadOnlyList<AssessmentGradeRow> Grades(AssessmentActor actor, string? term, Guid? group, string? course, Guid? assignmentId, string? search)
    {
        using var gate = data.Writes.Acquire();
        RecoverGrade();
        var sectionsById = queries.ReadSections().Where(item => CanReview(actor, item)).ToDictionary(item => item.Id);
        var filter = new AssessmentFilter(term, group, course, null);
        var assignments = Tables.Assignments.Read().Where(item => (assignmentId is null || item.Id == assignmentId)
            && sectionsById.TryGetValue(item.SectionId, out var section) && filter.Matches(item, section)).ToDictionary(item => item.Id);
        var submissions = Tables.Submissions.Read().Where(item => assignments.ContainsKey(item.AssignmentId)).ToDictionary(item => item.Id);
        var students = FindSubmissionStudents(submissions.Values, search);
        return Tables.Grades.Read().Where(grade => submissions.TryGetValue(grade.SubmissionId, out var sub)
                && students.ContainsKey(sub.StudentId))
            .Select(grade =>
            {
                var submission = submissions[grade.SubmissionId];
                var assignment = assignments[submission.AssignmentId];
                return new AssessmentGradeRow(assignment, sectionsById[assignment.SectionId], students[submission.StudentId], submission, grade);
            }).OrderByDescending(item => item.Grade.GradedAtUtc).ToArray();
    }

    public IReadOnlyList<GradeChange> History(Guid gradeId, AssessmentActor actor)
    {
        using var gate = data.Writes.Acquire();
        RecoverGrade();
        if (!actor.IsAdministrator)
        {
            var grade = Tables.Grades.Read().FirstOrDefault(item => item.Id == gradeId);
            var submission = grade is null ? null : Tables.Submissions.Read().FirstOrDefault(item => item.Id == grade.SubmissionId);
            var assignment = submission is null ? null : Find(submission.AssignmentId);
            if (assignment is null || sections.FindSection(assignment.SectionId) is not { } section || !CanTeach(actor, section))
                return [];
        }
        return Tables.History.Read().Where(item => item.GradeId == gradeId).OrderByDescending(item => item.Version).ToArray();
    }

    public IReadOnlyList<SubmissionReviewRow> Submissions(AssessmentActor actor, string? term, Guid? group, string? course,
        Guid? assignmentId, string? search, bool? graded)
    {
        var scope = List(actor, term, group, course, null).Where(item => assignmentId is null || item.Assignment.Id == assignmentId)
            .ToDictionary(item => item.Assignment.Id);
        using var gate = data.Writes.Acquire();
        RecoverGrade();
        var grades = Tables.Grades.Read().ToDictionary(item => item.SubmissionId);
        var submissions = Tables.Submissions.Read().Where(item => scope.ContainsKey(item.AssignmentId)
            && (graded is null || grades.ContainsKey(item.Id) == graded)).ToArray();
        var students = FindSubmissionStudents(submissions, search);
        return submissions.Where(item => students.ContainsKey(item.StudentId))
            .OrderByDescending(item => item.SubmittedAtUtc).Select(item =>
            {
                var row = scope[item.AssignmentId];
                return new SubmissionReviewRow(row.Assignment, row.Section, students[item.StudentId], item, grades.GetValueOrDefault(item.Id));
            }).ToArray();
    }

    private Dictionary<string, Student> FindSubmissionStudents(IEnumerable<Submission> submissions, string? search)
    {
        var ids = submissions.Select(item => item.StudentId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (ids.Count == 0)
            return new(StringComparer.OrdinalIgnoreCase);

        return queries.SearchStudents(search).Where(item => ids.Contains(item.Id))
            .ToDictionary(item => item.Id, StringComparer.OrdinalIgnoreCase);
    }

    public AssessmentOverview Dashboard(AssessmentActor actor, string? term)
    {
        var published = List(actor, term, null, null, null).Where(item => item.Assignment.Status == AssignmentStatus.Published).ToArray();
        var now = clock.GetUtcNow();
        var upcoming = published.Where(item => item.Assignment.DueAtUtc > now
            && (actor.StudentId is null || item.Submission is null)).ToArray();
        if (actor.StudentId is not null)
            return new(upcoming.Length, published.Count(item => item.Submission is not null && item.Grade is null),
                published.Count(item => item.Grade is not null), upcoming.Take(3).ToArray(), []);
        if (published.Length == 0) return new(0, 0, 0, [], []);
        using var gate = data.Writes.Acquire();
        RecoverGrade();
        var ids = published.Select(item => item.Assignment.Id).ToHashSet();
        var submissions = Tables.Submissions.Read().Where(item => ids.Contains(item.AssignmentId)).ToDictionary(item => item.Id);
        var grades = Tables.Grades.Read().Where(item => submissions.ContainsKey(item.SubmissionId)).OrderByDescending(item => item.GradedAtUtc).ToArray();
        var recentGrades = grades.Take(3).ToArray();
        var studentIds = recentGrades.Select(item => submissions[item.SubmissionId].StudentId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var students = studentIds.Count == 0 ? new Dictionary<string, Student>(StringComparer.OrdinalIgnoreCase)
            : data.Students.Read().Where(item => studentIds.Contains(item.Id)).ToDictionary(item => item.Id, StringComparer.OrdinalIgnoreCase);
        var byId = published.ToDictionary(item => item.Assignment.Id);
        var recent = recentGrades.Select(item =>
        {
            var submission = submissions[item.SubmissionId];
            var row = byId[submission.AssignmentId];
            return new AssessmentGradeRow(row.Assignment, row.Section, students[submission.StudentId], submission, item);
        }).ToArray();
        return new(upcoming.Length, submissions.Count - grades.Length, grades.Length, upcoming.Take(3).ToArray(), recent);
    }

    public (PrivateFile File, Stream Stream)? Download(Guid id, Guid? submissionId, AssessmentActor actor)
    {
        using var gate = data.Writes.Acquire();
        var assignment = Find(id);
        var section = assignment is null ? null : sections.FindSection(assignment.SectionId);
        if (assignment is null || section is null || !CanRead(actor, assignment, section)) return null;
        var fileId = assignment.BriefFileId;
        if (submissionId is { } key)
        {
            var submission = Tables.Submissions.Read().FirstOrDefault(item => item.Id == key && item.AssignmentId == id);
            if (submission is null || (actor.StudentId is { } studentId ? !Same(studentId, submission.StudentId) : !CanReview(actor, section)))
                return null;
            fileId = submission.FileId;
        }
        var file = fileId is { } fileKey ? Tables.Files.Read().FirstOrDefault(item => item.Id == fileKey) : null;
        if (file is null) return null;
        try { return (file, files.Open(file)); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    private Assignment? Find(Guid id) => Tables.Assignments.Read().FirstOrDefault(item => item.Id == id);
    private bool HasGrades(Guid id)
    {
        var submissions = Tables.Submissions.Read().Where(item => item.AssignmentId == id).Select(item => item.Id).ToHashSet();
        return Tables.Grades.Read().Any(item => submissions.Contains(item.SubmissionId));
    }

    private bool CanTeach(AssessmentActor actor, Section section) =>
        !actor.IsAdministrator && actor.StudentId is null && Same(section.FacultyId, actor.FacultyId ?? actor.AccountId)
        && (actor.FacultyId is null || data.Faculty.Read().Any(item => Same(item.Id, actor.FacultyId) && item.IsActive));

    private bool CanReview(AssessmentActor actor, Section section) => actor.IsAdministrator || CanTeach(actor, section);

    private bool CanRead(AssessmentActor actor, Assignment assignment, Section section) => CanReview(actor, section)
        || assignment.Status == AssignmentStatus.Published && actor.StudentId is { } studentId
        && (sections.IsEnrolled(section.Id, studentId) || Tables.Submissions.Read().Any(item => item.AssignmentId == assignment.Id && Same(item.StudentId, studentId)));

    private Assignment RequireTeaching(Guid id, AssessmentActor actor)
    {
        var assignment = Find(id);
        if (assignment is null || sections.FindSection(assignment.SectionId) is not { } section || !CanTeach(actor, section))
            throw new AcademicRuleException("The assignment is unavailable for this operation.");
        return assignment;
    }

    private Guid SaveFile(IFormFile upload, string accountId, DateTimeOffset now)
    {
        var file = files.Save(upload, accountId, now);
        Tables.Files.Replace(Tables.Files.Read().Append(file));
        return file.Id;
    }

    private void RecoverFiles()
    {
        try
        {
            var referenced = Tables.Assignments.Read().Where(item => item.BriefFileId is not null).Select(item => item.BriefFileId!.Value)
                .Concat(Tables.Submissions.Read().Select(item => item.FileId)).ToHashSet();
            var metadata = Tables.Files.Read().ToArray();
            if (metadata.Any(item => !referenced.Contains(item.Id)))
                Tables.Files.Replace(metadata.Where(item => referenced.Contains(item.Id)));
            files.Recover(referenced);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.LogWarning("Assessment file cleanup will be retried ({ErrorType}).", error.GetType().Name);
        }
    }

    internal void RecoverInterruptedWrites()
    {
        using var gate = data.Writes.Acquire();
        RecoverGrade();
        RecoverFiles();
    }

    private void RecoverGrade() => gradeLedger.Recover();
}
