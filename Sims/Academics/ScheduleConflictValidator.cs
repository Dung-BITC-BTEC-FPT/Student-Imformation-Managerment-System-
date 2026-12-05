namespace Sims.Academics;

internal static class ScheduleConflictValidator
{
    public static bool Overlaps(Term term, ClassMeeting meeting, Term otherTerm, ClassMeeting other) =>
        meeting.Day == other.Day && meeting.Start < other.End && other.Start < meeting.End
        && HasWeekday(term.StartDate > otherTerm.StartDate ? term.StartDate : otherTerm.StartDate,
            term.LastTeachingDate < otherTerm.LastTeachingDate ? term.LastTeachingDate : otherTerm.LastTeachingDate, meeting.Day);

    public static bool HasWeekday(DateOnly start, DateOnly end, DayOfWeek day) =>
        end.DayNumber - start.DayNumber >= ((int)day - (int)start.DayOfWeek + 7) % 7;

    public static void CheckSlot(Section section, ClassMeeting meeting, IReadOnlyList<SectionMeeting> conflicting)
    {
        if (conflicting.FirstOrDefault(item => item.Section.Id == section.Id) is { } subject)
            throw new AcademicRuleException($"This subject already has a meeting at this time. {Describe(subject)}");
        if (conflicting.FirstOrDefault(item => item.Section.ClassId == section.ClassId) is { } group)
            throw new AcademicRuleException($"This class already has a meeting at this time. {Describe(group)}");
        if (conflicting.FirstOrDefault(item => string.Equals(item.Meeting.Room, meeting.Room, StringComparison.OrdinalIgnoreCase)) is { } room)
            throw new AcademicRuleException($"{meeting.Room} is already booked at this time. {Describe(room)}");
        if (conflicting.FirstOrDefault(item => item.Section.FacultyId == section.FacultyId) is { } teacher)
            throw new AcademicRuleException($"The assigned teacher is already teaching at this time. {Describe(teacher)}");
    }

    private static string Describe(SectionMeeting item) =>
        $"{item.Section.CourseCode} · {item.Section.ClassCode} · {item.Meeting.Day}, {item.Meeting.Start:HH:mm}–{item.Meeting.End:HH:mm}.";
}

internal sealed record SectionMeeting(Term Term, Section Section, ClassMeeting Meeting);
