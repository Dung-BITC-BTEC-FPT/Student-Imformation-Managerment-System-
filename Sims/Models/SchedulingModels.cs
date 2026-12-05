using System.ComponentModel.DataAnnotations;
using Sims.Academics;

namespace Sims.Models;

public sealed class TermInput
{
    public bool IsEditing { get; set; }
    [Required, RegularExpression(@"[A-Za-z0-9_-]{2,24}")]
    [Display(Name = "Term code")]
    public string Code { get; set; } = "";

    [Required, StringLength(100)]
    [Display(Name = "Term name")]
    public string Name { get; set; } = "";

    [Required, DataType(DataType.Date)]
    [Display(Name = "Start date")]
    public DateOnly? StartDate { get; set; }

    [Required, DataType(DataType.Date)]
    [Display(Name = "End date")]
    public DateOnly? EndDate { get; set; }
    [Range(1900, 9999), Display(Name = "Academic year")]
    public int? AcademicYear { get; set; }
    [EnumDataType(typeof(SemesterSeason))]
    public SemesterSeason? Season { get; set; }
    [DataType(DataType.Date), Display(Name = "Last teaching day")]
    public DateOnly? TeachingEndDate { get; set; }
}

public sealed class SectionCodeInput
{
    [Required, RegularExpression(@"[A-Za-z0-9_-]{2,30}"), Display(Name = "Section code")]
    public string Code { get; set; } = "";
}

public class MeetingInput
{
    [Required, EnumDataType(typeof(DayOfWeek))]
    [Display(Name = "Day of the week")]
    public DayOfWeek? Day { get; set; }

    [Required, DataType(DataType.Time)]
    [Display(Name = "Start time")]
    public TimeOnly? Start { get; set; }

    [Required, DataType(DataType.Time)]
    [Display(Name = "End time")]
    public TimeOnly? End { get; set; }

    [Required, StringLength(60)]
    public string Room { get; set; } = "";
}

public sealed class CreateMeetingInput : MeetingInput
{
    [Required, Display(Name = "Academic term")]
    public string? TermCode { get; set; }

    [Required, Display(Name = "Class")]
    public Guid? ClassId { get; set; }

    [Required, Display(Name = "Subject")]
    public Guid? SectionId { get; set; }
}

public sealed record ScheduleOption(string Value, string Label);
public sealed record ScheduleChoices(IReadOnlyList<ScheduleOption> Classes, IReadOnlyList<ScheduleOption> Sections,
    string? Course, string? Faculty, IReadOnlyList<string> Rooms, string Guidance);

public sealed record TermSelection(IReadOnlyList<Term> Terms, Term? Selected)
{
    public static TermSelection Load(ITermRecords records, TimeProvider clock, string? code)
    {
        var terms = records.Terms();
        var today = DateOnly.FromDateTime(BusinessTime.Local(clock.GetUtcNow()));
        var selected = string.IsNullOrEmpty(code)
            ? terms.FirstOrDefault(term => term.StartDate <= today && today <= term.EndDate)
                ?? terms.LastOrDefault(term => today < term.StartDate) ?? terms.FirstOrDefault()
            : terms.FirstOrDefault(term => term.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
        return new(terms, selected);
    }
}

public sealed record SectionsPage(TermSelection Selection, Page<SectionEntry>? Sections);
public sealed record TermPage(Term Term, int ClassCount, int SectionCount, int StudentCount, int Lessons, int ScheduledSubjects);
public sealed record SectionPage(Section Section, string CourseName, Term Term, string? FacultyEmail,
    IReadOnlyList<ClassMeeting> Meetings, Page<Student> Roster);
public sealed record TimetablePage(TermSelection Selection, IReadOnlyList<TimetableEntry> Entries, CalendarMonth? Month);
public sealed record FacultyOption(string Id, string Name, string Email, bool IsActive = true);
public sealed class SectionChoice
{
    public bool Selected { get; set; }
    public string CourseCode { get; set; } = "";
    public string? Code { get; set; }
    public string? FacultyId { get; set; }
}
public sealed record SectionCreation(IReadOnlyList<Term> Terms, IReadOnlyList<StudentClass> Classes,
    string? Term, StudentClass? Group, IReadOnlyList<SectionChoice> Rows, IReadOnlyList<FacultyOption> Faculty,
    IReadOnlyList<WorkspaceSubject> Existing, IReadOnlyDictionary<string, string> CourseNames, bool Setup);
