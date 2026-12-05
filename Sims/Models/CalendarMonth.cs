using Sims.Academics;

namespace Sims.Models;

public sealed record CalendarMonth(DateOnly Selected, DateOnly First, int LeadingDays, int Days,
    DateOnly? Previous, DateOnly? Next, IReadOnlyDictionary<DayOfWeek, IReadOnlyList<TimetableEntry>> Meetings)
{
    public static CalendarMonth Build(Term term, DateOnly date, IReadOnlyList<TimetableEntry> entries)
    {
        var selected = date < term.StartDate ? term.StartDate : date > term.EndDate ? term.EndDate : date;
        var first = new DateOnly(selected.Year, selected.Month, 1);
        var last = new DateOnly(selected.Year, selected.Month, DateTime.DaysInMonth(selected.Year, selected.Month));
        var weekdays = entries.GroupBy(entry => entry.Meeting.Day)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<TimetableEntry>)group.ToArray());
        return new(selected, first, ((int)first.DayOfWeek + 6) % 7, last.Day,
            first > term.StartDate ? first.AddDays(-1) : null,
            last < term.EndDate ? last.AddDays(1) : null, weekdays);
    }
}
