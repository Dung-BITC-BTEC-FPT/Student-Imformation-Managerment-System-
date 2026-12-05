namespace Sims.Academics;

public enum AttendanceStatus { Present = 1, Late, Absent, Excused }

public sealed record AttendanceEntry(Guid MeetingId, DateOnly Date, string StudentId, AttendanceStatus Status, string RecordedBy, DateTimeOffset RecordedAt);

public sealed record AttendanceMark(string StudentId, AttendanceStatus Status);

public sealed record AttendanceLesson(TimetableEntry Entry, DateOnly Date);

public sealed record AttendanceStudent(Student Student, AttendanceStatus? Status);

public sealed record AttendanceSheet(AttendanceLesson Lesson, IReadOnlyList<AttendanceStudent> Students, string Revision);

public sealed record StudentAttendance(AttendanceLesson Lesson, AttendanceStatus Status);

public interface IAttendanceRecords
{
    AttendanceSheet ReadSheet(Guid meetingId, DateOnly date, string? facultyId);
    void Record(Guid meetingId, DateOnly date, string? facultyId, string actorId, string revision, IReadOnlyList<AttendanceMark> marks);
    IReadOnlyList<StudentAttendance> History(string studentId, string? termCode);
}
