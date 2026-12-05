using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Sims.Academics;
using Sims.Models;
using static Sims.Infrastructure.CsvQueries;

namespace Sims.Infrastructure;

internal sealed class CsvAttendanceRepository(CsvAcademicStore store, CsvAcademicQueries queries, TimeProvider clock) : IAttendanceRecords
{
    internal static CsvTable<AttendanceEntry> CreateTable(string directory) => new(Path.Combine(directory, "attendance.csv"),
        ["MeetingId", "Date", "StudentId", "Status", "RecordedBy", "RecordedAtUtc"],
        row => new(Guid.Parse(row[0]), DateOnly.ParseExact(row[1], "yyyy-MM-dd", CultureInfo.InvariantCulture), row[2],
            Enum.Parse<AttendanceStatus>(row[3]), row[4], DateTimeOffset.ParseExact(row[5], "O", CultureInfo.InvariantCulture)),
        row => [row.MeetingId.ToString("D"), row.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), row.StudentId,
            row.Status.ToString(), row.RecordedBy, row.RecordedAt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)]);

    public AttendanceSheet ReadSheet(Guid meetingId, DateOnly date, string? facultyId)
    {
        using var gate = store.Writes.Acquire();
        return Load(meetingId, date, facultyId);
    }

    private AttendanceSheet Load(Guid meetingId, DateOnly date, string? facultyId)
    {
        var meeting = store.Meetings.Read().FirstOrDefault(item => item.Id == meetingId)
            ?? throw new AcademicRuleException("This lesson could not be found.");
        var section = queries.RequireSection(meeting.SectionId);
        var term = queries.RequireTerm(section.TermCode);
        if (facultyId is not null && !Same(facultyId, section.FacultyId))
            throw new AcademicRuleException("This lesson could not be found.");
        if (date < term.StartDate || date > term.LastTeachingDate || date.DayOfWeek != meeting.Day
            || date > DateOnly.FromDateTime(BusinessTime.Local(clock.GetUtcNow())))
            throw new AcademicRuleException("Choose a scheduled teaching date up to today.");
        var roster = queries.RosterIds(section).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var recorded = store.Attendance.Read().Where(item => item.MeetingId == meetingId && item.Date == date)
            .ToDictionary(item => item.StudentId, StringComparer.OrdinalIgnoreCase);
        roster.UnionWith(recorded.Keys);
        var students = store.Students.Read().Where(item => roster.Contains(item.Id))
            .OrderBy(item => item.Name).ThenBy(item => item.Id).Select(item => new AttendanceStudent(item, recorded.GetValueOrDefault(item.Id)?.Status))
            .ToArray();
        var title = queries.WithCourseNames([section]).Single();
        var revision = string.Join('\n', roster.Order(StringComparer.OrdinalIgnoreCase).Select(id => recorded.TryGetValue(id, out var row)
            ? FormattableString.Invariant($"{id}|{row.Status}|{row.RecordedAt:O}") : id));
        return new(new(new(title, meeting), date), students, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(revision))));
    }

    public void Record(Guid meetingId, DateOnly date, string? facultyId, string actorId, string revision, IReadOnlyList<AttendanceMark> marks)
    {
        using var gate = store.Writes.Acquire();
        var sheet = Load(meetingId, date, facultyId);
        if (revision != sheet.Revision)
            throw new AcademicRuleException("This attendance sheet changed. Review the current entries and try again.");
        var eligible = sheet.Students.Select(item => item.Student.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (eligible.Count == 0 || marks.Count != eligible.Count
            || marks.Any(item => !Enum.IsDefined(item.Status) || !eligible.Remove(item.StudentId)))
            throw new AcademicRuleException("Choose an attendance status for every student on the roster.");
        var now = clock.GetUtcNow();
        var updated = marks.Select(item => new AttendanceEntry(meetingId, date, item.StudentId.ToUpperInvariant(), item.Status, actorId, now));
        store.Attendance.Replace(store.Attendance.Read().Where(item => item.MeetingId != meetingId || item.Date != date).Concat(updated));
    }

    public IReadOnlyList<StudentAttendance> History(string studentId, string? termCode)
    {
        var rows = store.Attendance.Read().Where(item => Same(item.StudentId, studentId)).ToArray();
        if (rows.Length == 0) return [];
        var ids = rows.Select(item => item.MeetingId).ToHashSet();
        var meetings = store.Meetings.Read().Where(item => ids.Contains(item.Id)).ToDictionary(item => item.Id);
        var sectionIds = meetings.Values.Select(item => item.SectionId).ToHashSet();
        var sections = queries.WithCourseNames(queries.ReadSections().Where(item => sectionIds.Contains(item.Id)
            && (termCode is null || Same(item.TermCode, termCode))).ToArray()).ToDictionary(item => item.Section.Id);
        return rows.Where(item => meetings.TryGetValue(item.MeetingId, out var meeting) && sections.ContainsKey(meeting.SectionId))
            .OrderByDescending(item => item.Date).ThenBy(item => meetings[item.MeetingId].Start)
            .Select(item => new StudentAttendance(new(new(sections[meetings[item.MeetingId].SectionId], meetings[item.MeetingId]), item.Date), item.Status))
            .ToArray();
    }
}
