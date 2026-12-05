using Sims.Academics;
using static Sims.Infrastructure.CsvQueries;
using static Sims.Academics.ScheduleConflictValidator;

namespace Sims.Infrastructure;

internal sealed class CsvTermRepository(CsvAcademicStore store, CsvAcademicQueries queries) : ITermRecords
{
    public IReadOnlyList<Term> Terms() => store.Terms.Read().OrderByDescending(term => term.StartDate).ToArray();

    public Term? FindTerm(string code) => store.Terms.Read().FirstOrDefault(term => Same(term.Code, code));

    public void AddTerm(Term term)
    {
        using var writeLock = store.Writes.Acquire();
        ValidateTerm(term);
        if (FindTerm(term.Code) is not null)
            throw new AcademicRuleException("This term code already exists.");

        store.Terms.Replace(store.Terms.Read().Append(term));
    }

    public void UpdateTerm(Term term)
    {
        using var writeLock = store.Writes.Acquire();
        var current = queries.RequireTerm(term.Code);
        ValidateTerm(term);
        if (term.StartDate != current.StartDate || term.EndDate != current.EndDate || term.LastTeachingDate != current.LastTeachingDate
            || term.AcademicYear != current.AcademicYear || term.Season != current.Season)
        {
            var termSections = queries.ReadSections().Where(item => Same(item.TermCode, current.Code)).ToDictionary(item => item.Id);
            if ((current.Season is not null || term.Season is not null) && HasDependencies(current.Code))
                throw new AcademicRuleException("The dates and season are locked because this semester already has academic records.");
            var existingMeetings = store.Meetings.Read().Where(item => termSections.ContainsKey(item.SectionId)).ToArray();
            var meetingIds = existingMeetings.Select(item => item.Id).ToHashSet();
            if (store.Attendance.Read().Any(item => meetingIds.Contains(item.MeetingId)
                && (item.Date < term.StartDate || item.Date > term.LastTeachingDate)))
                throw new AcademicRuleException("These term dates would exclude recorded attendance.");
            var otherCalendar = queries.OverlappingMeetings(term, queries.ReadSections().Where(item => !Same(item.TermCode, current.Code)));
            foreach (var meeting in existingMeetings)
            {
                if (!HasWeekday(term.StartDate, term.LastTeachingDate, meeting.Day))
                    throw new AcademicRuleException("The new dates exclude a weekday with an existing meeting.");
                var overlaps = otherCalendar.Where(other => Overlaps(term, meeting, other.Term, other.Meeting)).ToArray();
                if (overlaps.Any(other => Same(meeting.Room, other.Meeting.Room)
                    || termSections[meeting.SectionId].FacultyId == other.Section.FacultyId)
                    || queries.HasSharedStudents(termSections[meeting.SectionId], overlaps.Select(other => other.Section)))
                {
                    throw new AcademicRuleException("These term dates would create a room, faculty or student conflict.");
                }
            }
        }
        store.Terms.Replace(store.Terms.Read().Select(item => Same(item.Code, current.Code) ? term with { Code = current.Code } : item));
    }

    public void DeleteTerm(string code)
    {
        using var writeLock = store.Writes.Acquire();
        var term = queries.RequireTerm(code);
        if (store.Classes.Read().Any(item => Same(item.StartTermCode, term.Code)))
            throw new AcademicRuleException("Delete this term's classes before deleting the term.");
        if (HasDependencies(term.Code))
            throw new AcademicRuleException("A semester with teaching assignments or membership history cannot be deleted.");

        store.Terms.Replace(store.Terms.Read().Where(item => !Same(item.Code, term.Code)));
    }

    private bool HasDependencies(string code) => store.Classes.Read().Any(item => Same(item.StartTermCode, code))
        || queries.ReadSections().Any(item => Same(item.TermCode, code))
        || store.ClassEnrollments.Read().Any(item => Same(item.StartTermCode, code) || Same(item.EndTermCodeExclusive, code));

    private void ValidateTerm(Term term)
    {
        if (term.StartDate > term.EndDate)
            throw new AcademicRuleException("The end date must be on or after the start date.");
        if (term.AcademicYear is null && term.Season is null && term.TeachingEndDate is null) return;
        if (term.AcademicYear is < 1900 or > 9999 || term.AcademicYear is null || term.Season is null
            || !Enum.IsDefined(term.Season.Value) || term.StartDate.Year != term.AcademicYear || term.EndDate.Year != term.AcademicYear
            || term.TeachingEndDate is null || term.LastTeachingDate < term.StartDate || term.LastTeachingDate >= term.EndDate)
            throw new AcademicRuleException("Choose an academic year, season and teaching dates followed by a semester break.");
        if (store.Terms.Read().Any(other => !Same(other.Code, term.Code)
            && (other.AcademicYear == term.AcademicYear && other.Season == term.Season
                || other.StartDate <= term.EndDate && term.StartDate <= other.EndDate)))
            throw new AcademicRuleException("This season already exists for the academic year, or its dates overlap another semester.");
    }
}
