using Sims.Academics;
using static Sims.Infrastructure.CsvQueries;
using static Sims.Academics.ScheduleConflictValidator;

namespace Sims.Infrastructure;

internal sealed class CsvScheduleRepository(CsvAcademicStore store, CsvAcademicQueries queries) : IScheduleRecords
{
    public IReadOnlyList<ClassMeeting> MeetingsFor(Guid sectionId) => store.Meetings.Read()
        .Where(meeting => meeting.SectionId == sectionId)
        .OrderBy(meeting => WeekdayOrder(meeting.Day)).ThenBy(meeting => meeting.Start).ToArray();

    public IReadOnlyList<ClassMeeting> MeetingsForSections(IReadOnlySet<Guid> sectionIds) =>
        sectionIds.Count == 0 ? [] : store.Meetings.Read().Where(item => sectionIds.Contains(item.SectionId)).ToArray();

    public void SaveMeeting(ClassMeeting meeting, bool editing = false)
    {
        using var writeLock = store.Writes.Acquire();
        var section = queries.RequireSection(meeting.SectionId);
        var term = queries.RequireTerm(section.TermCode);
        if (meeting.Id == Guid.Empty || !Enum.IsDefined(meeting.Day) || meeting.Start >= meeting.End || string.IsNullOrWhiteSpace(meeting.Room)
            || meeting.Start.Ticks % TimeSpan.TicksPerMinute != 0 || meeting.End.Ticks % TimeSpan.TicksPerMinute != 0)
            throw new AcademicRuleException("Enter a valid weekday, room, and end time after the start time.");
        if (!HasWeekday(term.StartDate, term.LastTeachingDate, meeting.Day))
            throw new AcademicRuleException("This weekday does not occur during the teaching period.");

        var existing = store.Meetings.Read().FirstOrDefault(row => row.Id == meeting.Id);
        if (editing && existing?.SectionId != section.Id)
            throw new AcademicRuleException("The meeting was not found in this section.");
        if (!editing && existing is not null)
            throw new AcademicRuleException("This meeting already exists.");
        if (existing is not null && (existing.Day != meeting.Day || existing.Start != meeting.Start || existing.End != meeting.End)
            && store.Attendance.Read().Any(item => item.MeetingId == meeting.Id))
            throw new AcademicRuleException("Day and time are locked after attendance has been recorded.");

        var calendar = queries.OverlappingMeetings(term, queries.ReadSections());
        var conflicts = calendar.Where(item => item.Meeting.Id != meeting.Id
            && Overlaps(term, meeting, item.Term, item.Meeting)).ToArray();
        CheckSlot(section, meeting, conflicts);

        if (queries.HasSharedStudents(section, conflicts.Select(item => item.Section)))
            throw new AcademicRuleException("This time conflicts with an enrolled student's timetable.");

        store.Meetings.Replace(editing
            ? store.Meetings.Read().Select(row => row.Id == meeting.Id ? meeting : row)
            : store.Meetings.Read().Append(meeting));
    }

    public void RemoveMeeting(Guid sectionId, Guid meetingId)
    {
        using var writeLock = store.Writes.Acquire();
        queries.RequireSection(sectionId);
        if (!store.Meetings.Read().Any(meeting => meeting.SectionId == sectionId && meeting.Id == meetingId))
            throw new AcademicRuleException("The meeting was not found in this section.");
        if (store.Attendance.Read().Any(item => item.MeetingId == meetingId))
            throw new AcademicRuleException("A lesson with attendance records cannot be deleted.");
        store.Meetings.Replace(store.Meetings.Read().Where(meeting => meeting.SectionId != sectionId || meeting.Id != meetingId));
    }

    public IReadOnlyList<TimetableEntry> Timetable(Term term, string? studentId = null, string? facultyId = null)
    {
        var studentClasses = studentId is null ? null : queries.ClassIdsForStudent(studentId, term);
        var selected = queries.ReadSections().Where(section => Same(section.TermCode, term.Code)
            && (studentClasses is null || studentClasses.Contains(section.ClassId))
            && (facultyId is null || section.FacultyId == facultyId)).ToArray();
        if (selected.Length == 0)
            return [];

        var entries = queries.WithCourseNames(selected).ToDictionary(entry => entry.Section.Id);
        return store.Meetings.Read().Where(meeting => entries.ContainsKey(meeting.SectionId))
            .OrderBy(meeting => WeekdayOrder(meeting.Day)).ThenBy(meeting => meeting.Start)
            .ThenBy(meeting => entries[meeting.SectionId].Section.Code, StringComparer.OrdinalIgnoreCase)
            .Select(meeting => new TimetableEntry(entries[meeting.SectionId], meeting)).ToArray();
    }
}
