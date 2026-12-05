using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;
using Sims.Academics;
using Sims.Identity;
using static Sims.Infrastructure.CsvQueries;

namespace Sims.Infrastructure;

internal sealed record AcademicIdentityReferences(IReadOnlySet<string> Faculty, IReadOnlyList<(string Id, string? StudentId)> StudentLinks,
    IReadOnlyList<(string Id, string? ProfileId)>? FacultyLinks = null)
{
    internal static async Task<AcademicIdentityReferences> LoadAsync(IdentityDatabase database)
    {
        var faculty = await (from membership in database.UserRoles.AsNoTracking()
                             join user in database.Users on membership.UserId equals user.Id
                             join role in database.Roles on membership.RoleId equals role.Id
                             where role.Name == Roles.Faculty
                             select new { user.Id, user.FacultyId }).ToListAsync();
        var links = await (from membership in database.UserRoles.AsNoTracking()
                           join user in database.Users on membership.UserId equals user.Id
                           join role in database.Roles on membership.RoleId equals role.Id
                           where role.Name == Roles.Student
                           select new { user.Id, user.StudentId }).ToListAsync();
        return new(faculty.Select(item => item.Id).ToHashSet(StringComparer.Ordinal), links.Select(user => (user.Id, (string?)user.StudentId)).ToArray(),
            faculty.Select(user => (user.Id, (string?)user.FacultyId)).ToArray());
    }
}

internal sealed class AcademicDataVerifier(CsvAcademicStore store)
{
    internal async Task<int> RunAsync(IdentityDatabase database, TextWriter output)
    {
        List<string> identityErrors = [];
        AcademicIdentityReferences? identity = null;
        try { identity = await AcademicIdentityReferences.LoadAsync(database); }
        catch (Exception error) when (error is System.Data.Common.DbException or TimeoutException or InvalidOperationException)
        {
            identityErrors.Add($"Identity: connection or schema unavailable ({error.GetType().Name}).");
        }

        var report = Verify(identity);
        await output.WriteLineAsync("SIMS ACADEMIC DATA VERIFICATION");
        await output.WriteLineAsync("Pause SIMS writers when verifying across CSV and Identity.");
        foreach (var (table, records) in report.TableCounts)
            await output.WriteLineAsync($"{table}: {records} readable records");
        await output.WriteLineAsync($"Identity: {(identity is null ? "not verified" : "read successfully")}");
        foreach (var warning in report.Warnings)
            await output.WriteLineAsync($"WARNING {warning}");
        foreach (var issue in report.Errors.Concat(identityErrors))
            await output.WriteLineAsync($"ERROR {issue}");
        var errors = report.Errors.Count + identityErrors.Count;
        await output.WriteLineAsync($"Errors: {errors}. Warnings: {report.Warnings.Count}.");
        await output.WriteLineAsync($"Status: {(errors == 0 ? "PASS" : identity is null ? "INCOMPLETE" : "FAIL")}");
        return errors == 0 ? 0 : 1;
    }

    internal IntegrityReport Verify(AcademicIdentityReferences? identity)
    {
        var report = new IntegrityReport();
        FileStream? readLock = null;
        if (File.Exists(store.Writes.LockPath))
        {
            try { readLock = store.Writes.Acquire(readOnly: true); }
            catch (IOException)
            {
                report.Errors.Add("academic.lock: an exclusive read could not be started. Pause writes and try again.");
                return report;
            }
        }
        else
            report.Warnings.Add("academic.lock does not exist. CSV consistency requires an offline copy or paused writers.");

        using (readLock)
        {
            if (File.Exists(CsvClassJournal.PathFor(store)))
                report.Errors.Add("academic.lock.pending-class: a class write is awaiting recovery.");
            if (File.Exists(store.Assessments.GradeJournal))
                report.Errors.Add("assessment-grade.pending: a grade write is awaiting recovery.");
            CheckTables(report, identity);
        }
        return report;
    }

    private void CheckTables(IntegrityReport report, AcademicIdentityReferences? identity)
    {
        var codes = StringComparer.OrdinalIgnoreCase;
        var programs = report.Read(store.Programs, item => item.Code, codes);
        var students = report.Read(store.Students, item => item.Id, codes);
        var faculty = report.Read(store.Faculty, item => item.Id, codes);
        var courses = report.Read(store.Courses, item => item.Code, codes);
        var terms = report.Read(store.Terms, item => item.Code, codes);
        var classes = report.Read(store.Classes, item => item.Id);
        var roster = report.Read(store.ClassEnrollments, item => (item.ClassId, Normalize(item.StudentId), Normalize(item.StartTermCode)));
        var sections = report.Read(store.Sections, item => item.Id);
        var meetings = report.Read(store.Meetings, item => item.Id);
        var attendance = report.Read(store.Attendance, item => (item.MeetingId, item.Date, Normalize(item.StudentId)));
        var results = report.Read(store.Results, item => item.Id);
        var classCodes = new HashSet<string>(codes);
        var sectionCodes = new HashSet<(string, string)>();
        var sectionCourses = new HashSet<(Guid, string, string)>();
        var grades = new HashSet<(Guid, string)>();

        foreach (var student in students.Values)
            if (!programs.ContainsKey(student.ProgramCode))
                report.Error(store.Students, student.Id, $"Unknown program {student.ProgramCode}.");
        foreach (var course in courses.Values)
            if (!programs.ContainsKey(course.ProgramCode))
                report.Error(store.Courses, course.Code, $"Unknown program {course.ProgramCode}.");
        foreach (var term in terms.Values)
        {
            if (term.EndDate < term.StartDate || term.LastTeachingDate < term.StartDate || term.LastTeachingDate > term.EndDate)
                report.Error(store.Terms, term.Code, "Invalid teaching dates.");
            if (term.Season is not null && (!Enum.IsDefined(term.Season.Value) || term.AcademicYear != term.StartDate.Year
                || term.AcademicYear != term.EndDate.Year || term.LastTeachingDate >= term.EndDate))
                report.Error(store.Terms, term.Code, "Invalid academic year, season or semester break.");
        }
        var modernTerms = terms.Values.Where(item => item.Season is not null).OrderBy(item => item.StartDate).ToArray();
        foreach (var term in modernTerms)
            if (terms.Values.Any(other => other.Code != term.Code && (other.AcademicYear == term.AcademicYear && other.Season == term.Season
                || other.StartDate <= term.EndDate && term.StartDate <= other.EndDate)))
                report.Error(store.Terms, term.Code, "Duplicate season or overlapping semester.");
        foreach (var group in classes.Values)
        {
            if (!programs.ContainsKey(group.ProgramCode))
                report.Error(store.Classes, group.Id, $"Unknown program {group.ProgramCode}.");
            if (!terms.ContainsKey(group.TermCode))
                report.Error(store.Classes, group.Id, $"Unknown term {group.TermCode}.");
            if (!classCodes.Add(group.Code))
                report.Error(store.Classes, group.Id, $"Duplicate persistent class code {group.Code}.");
        }
        var intervals = new List<(ClassEnrollment Member, DateOnly Start, DateOnly End)>();
        foreach (var (key, member) in roster)
        {
            if (!classes.TryGetValue(member.ClassId, out var group) || !students.TryGetValue(member.StudentId, out var student))
            {
                report.Error(store.ClassEnrollments, key, "Class or student does not exist.");
                continue;
            }
            if (!Same(group.ProgramCode, student.ProgramCode))
                report.Error(store.ClassEnrollments, key, "Student and class belong to different programs.");
            var startCode = member.StartTermCode.Length == 0 ? group.StartTermCode : member.StartTermCode;
            var endCode = member.EndTermCodeExclusive;
            if (!terms.TryGetValue(startCode, out var start) || !terms.TryGetValue(group.StartTermCode, out var classStart)
                || start.StartDate < classStart.StartDate || (endCode.Length > 0 && (!terms.TryGetValue(endCode, out var end) || end.StartDate <= start.StartDate)))
            { report.Error(store.ClassEnrollments, key, "Invalid membership semester range."); continue; }
            var upper = endCode.Length == 0 ? DateOnly.MaxValue : terms[endCode].StartDate;
            if (member.StartTermCode.Length == 0)
                upper = roster.Values.Where(item => item.ClassId != member.ClassId && Same(item.StudentId, member.StudentId))
                    .Select(item => item.StartTermCode.Length > 0 ? item.StartTermCode : classes.GetValueOrDefault(item.ClassId)?.StartTermCode)
                    .Where(code => code is not null && terms.ContainsKey(code) && terms[code].StartDate > start.StartDate)
                    .Select(code => terms[code!].StartDate).DefaultIfEmpty(upper).Min();
            intervals.Add((member, start.StartDate, upper));
        }
        foreach (var group in intervals.GroupBy(item => item.Member.StudentId, codes))
        {
            var end = DateOnly.MinValue;
            foreach (var item in group.OrderBy(item => item.Start))
            {
                if (item.Start < end)
                    report.Error(store.ClassEnrollments, item.Member.StudentId, "Student already belongs to a class in this semester range.");
                if (end < item.End) end = item.End;
            }
        }
        foreach (var section in sections.Values)
        {
            if (!classes.TryGetValue(section.ClassId, out var group))
                report.Error(store.Sections, section.Id, $"Unknown class {section.ClassId}.");
            if (!courses.TryGetValue(section.CourseCode, out var course))
                report.Error(store.Sections, section.Id, $"Unknown course {section.CourseCode}.");
            else if (group is not null && !Same(course.ProgramCode, group.ProgramCode))
                report.Error(store.Sections, section.Id, "Course and class belong to different programs.");
            if (string.IsNullOrWhiteSpace(section.FacultyId) || identity is not null && !faculty.ContainsKey(section.FacultyId) && !identity.Faculty.Contains(section.FacultyId))
                report.Error(store.Sections, section.Id, $"Unknown Faculty account or incorrect role ({section.FacultyId}).");
            var termCode = section.TermCode.Length == 0 ? group?.StartTermCode ?? "" : section.TermCode;
            if (!terms.TryGetValue(termCode, out var term) || group is not null && terms.TryGetValue(group.StartTermCode, out var first) && term.StartDate < first.StartDate)
                report.Error(store.Sections, section.Id, "Invalid teaching semester for this class.");
            if (!sectionCodes.Add((Normalize(termCode), Normalize(section.Code))))
                report.Error(store.Sections, section.Id, $"Duplicate section code {section.Code} in term {termCode}.");
            if (!sectionCourses.Add((section.ClassId, Normalize(termCode), Normalize(section.CourseCode))))
                report.Error(store.Sections, section.Id, "Duplicate course within this class and semester.");
        }
        bool OnRoster(Section section, string studentId)
        {
            var termCode = section.TermCode.Length == 0 ? classes.GetValueOrDefault(section.ClassId)?.StartTermCode ?? "" : section.TermCode;
            return terms.TryGetValue(termCode, out var term) && intervals.Any(item => item.Member.ClassId == section.ClassId
                && Same(item.Member.StudentId, studentId) && item.Start <= term.StartDate && term.StartDate < item.End);
        }
        foreach (var result in results.Values)
        {
            if (!students.ContainsKey(result.StudentId))
                report.Error(store.Results, result.Id, $"Unknown student {result.StudentId}.");
            if (!sections.TryGetValue(result.SectionId, out var section))
                report.Error(store.Results, result.Id, $"Unknown section {result.SectionId}.");
            else if (!OnRoster(section, result.StudentId))
                report.Error(store.Results, result.Id, "Student is not enrolled in the section's class.");
            if (!grades.Add((result.SectionId, Normalize(result.StudentId))))
                report.Error(store.Results, result.Id, "Duplicate result for this student and section.");
            if (!Enum.IsDefined(result.Result))
                report.Error(store.Results, result.Id, "Invalid result grade.");
        }
        foreach (var (key, item) in attendance)
        {
            if (!students.ContainsKey(item.StudentId) || !Enum.IsDefined(item.Status) || string.IsNullOrWhiteSpace(item.RecordedBy)
                || !meetings.TryGetValue(item.MeetingId, out var meeting) || !sections.TryGetValue(meeting.SectionId, out var section))
            { report.Error(store.Attendance, key, "Student, lesson or attendance status is invalid."); continue; }
            var code = section.TermCode.Length == 0 ? classes.GetValueOrDefault(section.ClassId)?.StartTermCode ?? "" : section.TermCode;
            if (!terms.TryGetValue(code, out var term) || item.Date < term.StartDate || item.Date > term.LastTeachingDate
                || meeting.Day != item.Date.DayOfWeek || !OnRoster(section, item.StudentId))
                report.Error(store.Attendance, key, "Attendance falls outside the scheduled teaching date or student roster.");
        }
        if (identity is not null)
        {
            var linkedFaculty = new HashSet<string>(codes);
            foreach (var (id, profileId) in identity.FacultyLinks ?? [])
            {
                if (profileId is null) report.Warnings.Add($"Identity account {id}: legacy Faculty account awaiting profile migration.");
                else if (!faculty.ContainsKey(profileId) || !linkedFaculty.Add(profileId))
                    report.Errors.Add($"Identity account {id}: missing or duplicate linked faculty profile {profileId}.");
            }
            var linkedStudents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (id, studentId) in identity.StudentLinks)
            {
                if (studentId is null || !students.ContainsKey(studentId))
                    report.Errors.Add($"Identity account {id}: unknown student {studentId ?? "(unlinked)"}.");
                else if (!linkedStudents.Add(studentId))
                    report.Errors.Add($"Identity account {id}: student {studentId} is linked to more than one account.");
            }
        }

        CheckMeetings(report, meetings.Values, sections, classes, terms, intervals);
        CheckAssessments(report, sections, OnRoster);
    }

    private void CheckMeetings(IntegrityReport report, IEnumerable<ClassMeeting> meetings, Dictionary<Guid, Section> sections,
        Dictionary<Guid, StudentClass> classes, Dictionary<string, Term> terms,
        IReadOnlyList<(ClassEnrollment Member, DateOnly Start, DateOnly End)> roster)
    {
        var calendar = new List<SectionMeeting>();
        foreach (var meeting in meetings)
        {
            if (!sections.TryGetValue(meeting.SectionId, out var section))
            {
                report.Error(store.Meetings, meeting.Id, $"Unknown section {meeting.SectionId}.");
                continue;
            }
            if (!Enum.IsDefined(meeting.Day) || meeting.Start >= meeting.End || string.IsNullOrWhiteSpace(meeting.Room))
            {
                report.Error(store.Meetings, meeting.Id, "Invalid weekday, time range or room.");
                continue;
            }
            if (!classes.TryGetValue(section.ClassId, out var group) || !terms.TryGetValue(section.TermCode.Length == 0 ? group.StartTermCode : section.TermCode, out var term))
                continue;
            if (!ScheduleConflictValidator.HasWeekday(term.StartDate, term.LastTeachingDate, meeting.Day))
                report.Error(store.Meetings, meeting.Id, "The weekday does not occur during the term.");
            calendar.Add(new(term, section, meeting));
        }

        var studentsByClass = roster.ToLookup(item => item.Member.ClassId);
        IEnumerable<string> Attendees(SectionMeeting entry) => studentsByClass[entry.Section.ClassId]
            .Where(item => item.Start <= entry.Term.StartDate && entry.Term.StartDate < item.End).Select(item => item.Member.StudentId);
        foreach (var day in calendar.GroupBy(item => item.Meeting.Day))
        {
            var ordered = day.OrderBy(item => item.Meeting.Start).ToArray();
            for (var i = 0; i < ordered.Length; i++)
            {
                var first = ordered[i];
                for (var j = i + 1; j < ordered.Length && ordered[j].Meeting.Start < first.Meeting.End; j++)
                {
                    var second = ordered[j];
                    if (!ScheduleConflictValidator.Overlaps(first.Term, first.Meeting, second.Term, second.Meeting))
                        continue;
                    var pair = $"{first.Meeting.Id}, {second.Meeting.Id}";
                    try { ScheduleConflictValidator.CheckSlot(first.Section, first.Meeting, [second]); }
                    catch (AcademicRuleException error) { report.Error(store.Meetings, pair, error.Message); }
                    if (first.Section.ClassId != second.Section.ClassId
                        && Attendees(first).Intersect(Attendees(second), StringComparer.OrdinalIgnoreCase).Any())
                        report.Error(store.Meetings, pair, "A student attends both overlapping classes.");
                }
            }
        }
    }

    private void CheckAssessments(IntegrityReport report, Dictionary<Guid, Section> sections, Func<Section, string, bool> onRoster)
    {
        var tables = store.Assessments;
        var assignments = report.Read(tables.Assignments, item => item.Id);
        var submissions = report.Read(tables.Submissions, item => item.Id);
        var grades = report.Read(tables.Grades, item => item.Id);
        var history = report.Read(tables.History, item => item.Id);
        var metadata = report.Read(tables.Files, item => item.Id);
        var referenced = new HashSet<Guid>();
        void CheckFile(Guid id)
        {
            if (!referenced.Add(id) || !metadata.ContainsKey(id)) report.Error(tables.Files, id, "Duplicate reference or missing file metadata.");
        }
        foreach (var item in assignments.Values)
        {
            if (!sections.ContainsKey(item.SectionId) || !Enum.IsDefined(item.Status) || item.MaxScore is <= 0 or > 1000
                || decimal.Round(item.MaxScore, 2) != item.MaxScore || item.CreatedAtUtc > item.UpdatedAtUtc)
                report.Error(tables.Assignments, item.Id, "Invalid section, status, scale, or timestamps.");
            if (item.BriefFileId is { } brief) CheckFile(brief);
        }
        var submissionKeys = new HashSet<(Guid, string)>();
        foreach (var item in submissions.Values)
        {
            if (!submissionKeys.Add((item.AssignmentId, Normalize(item.StudentId))) || item.Version < 1
                || !assignments.TryGetValue(item.AssignmentId, out var assignment) || item.SubmittedAtUtc >= assignment.DueAtUtc
                || assignment.Status != AssignmentStatus.Published || !sections.TryGetValue(assignment.SectionId, out var section)
                || !onRoster(section, item.StudentId))
                report.Error(tables.Submissions, item.Id, "Invalid assignment, roster, deadline, version or duplicate submission.");
            CheckFile(item.FileId);
        }
        var gradeKeys = new HashSet<Guid>();
        var historyByGrade = history.Values.ToLookup(item => item.GradeId);
        foreach (var item in grades.Values)
        {
            if (!gradeKeys.Add(item.SubmissionId) || !submissions.TryGetValue(item.SubmissionId, out var submission)
                || submission.Version != item.SubmissionVersion || !assignments.TryGetValue(submission.AssignmentId, out var assignment)
                || item.Score < 0 || item.Score > assignment.MaxScore || decimal.Round(item.Score, 2) != item.Score)
                report.Error(tables.Grades, item.Id, "Invalid submission, version, score or duplicate grade.");
            var changes = historyByGrade[item.Id].OrderBy(change => change.Version).ToArray();
            if (changes.Length == 0 || changes.Length != item.Version || changes[^1].NewScore != item.Score
                || changes[^1].NewFeedback != item.Feedback
                || changes.Where((change, index) => change.Version != index + 1 || index > 0
                    && (change.PreviousScore != changes[index - 1].NewScore || change.PreviousFeedback != changes[index - 1].NewFeedback
                        || string.IsNullOrWhiteSpace(change.Reason))).Any())
                report.Error(tables.History, item.Id, "Grade history does not match the current grade.");
        }
        foreach (var change in history.Values.Where(item => !grades.ContainsKey(item.GradeId)))
            report.Error(tables.History, change.Id, "Unknown grade.");
        var files = new PrivateAssessmentFiles(Path.Combine(store.DataDirectory, "assessment-files"), PrivateAssessmentFiles.DefaultMaxBytes);
        foreach (var item in metadata.Values)
        {
            if (!referenced.Contains(item.Id)) report.Error(tables.Files, item.Id, "Metadata has no assignment or submission reference.");
            try
            {
                using var stream = files.Open(item);
                if (stream.Length != item.Size || Convert.ToHexString(SHA256.HashData(stream)) != item.Sha256)
                    report.Error(tables.Files, item.Id, "File size or checksum does not match.");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            { report.Error(tables.Files, item.Id, "Private file is missing or unreadable."); }
        }
        foreach (var (id, pending) in files.StoredFiles())
            if (pending || !metadata.ContainsKey(id)) report.Error(tables.Files, id, "Unreferenced private file or incomplete upload.");
    }

    private static string Normalize(string code) => code.ToUpperInvariant();
}

internal sealed class IntegrityReport
{
    internal List<string> Errors { get; } = [];
    internal List<string> Warnings { get; } = [];
    internal Dictionary<string, int> TableCounts { get; } = [];

    internal Dictionary<TKey, T> Read<TKey, T>(CsvTable<T> table, Func<T, TKey> keyFor, IEqualityComparer<TKey>? comparer = null)
        where TKey : notnull
    {
        var items = new Dictionary<TKey, T>(comparer);
        var readable = 0;
        try
        {
            foreach (var item in table.Inspect(Errors.Add, Warnings.Add))
            {
                readable++;
                var key = keyFor(item);
                if (key is Guid id && id == Guid.Empty || key is string code && string.IsNullOrWhiteSpace(code))
                    Error(table, key, "Primary key cannot be empty.");
                else if (!items.TryAdd(key, item))
                    Error(table, key, "Duplicate key.");
            }
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or MalformedLineException)
        {
            Errors.Add($"{table.Name}: {(error is InvalidDataException ? "Invalid CSV header." : "File missing, unreadable or malformed.")}");
        }
        TableCounts[table.Name] = readable;
        return items;
    }

    internal void Error<T>(CsvTable<T> table, object key, string message) =>
        Errors.Add($"{table.Name}, {key}: {message}");
}
