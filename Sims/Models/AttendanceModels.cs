using System.ComponentModel.DataAnnotations;
using Sims.Academics;

namespace Sims.Models;

public sealed class AttendanceMarkInput
{
    [Required] public string StudentId { get; set; } = "";
    [EnumDataType(typeof(AttendanceStatus))] public AttendanceStatus Status { get; set; }
}

public sealed record AttendanceDayPage(TermSelection Selection, DateOnly Date, DateOnly Today, IReadOnlyList<TimetableEntry> Lessons);
public sealed record AttendanceHistoryPage(TermSelection Selection, IReadOnlyList<StudentAttendance> Items);
