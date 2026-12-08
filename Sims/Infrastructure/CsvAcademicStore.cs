using System.Globalization;
using Sims.Academics;

namespace Sims.Infrastructure;

internal sealed class CsvAcademicStore
{
    internal CsvTable<AcademicProgram> Programs { get; }
    internal CsvTable<Student> Students { get; }
    internal CsvTable<FacultyProfile> Faculty { get; }
    internal CsvTable<Course> Courses { get; }
    internal CsvTable<Term> Terms { get; }
    internal CsvTable<StudentClass> Classes { get; }
    internal CsvTable<ClassEnrollment> ClassEnrollments { get; }
    internal CsvTable<Section> Sections { get; }
    internal CsvTable<ClassMeeting> Meetings { get; }
    internal CsvTable<AttendanceEntry> Attendance { get; }
    internal CsvTable<AcademicResult> Results { get; }
    internal CsvTable<Enrollment> LegacyAssignments { get; }
    internal CsvTable<SectionEnrollment> LegacyEnrollments { get; }
    internal CsvWriteCoordinator Writes { get; }
    internal CsvAssessmentTables Assessments { get; }
    internal string DataDirectory { get; }

    internal CsvAcademicStore(string directory, bool allowLegacyMigration = true, bool initialize = true)
    {
        Writes = new(directory);
        DataDirectory = directory;
        Assessments = new(directory);
        Programs = new(Path.Combine(directory, "programs.csv"), ["Code", "Name", "IsActive"],
            row => new(row[0], row[1], row.Length == 2 || bool.Parse(row[2])),
            program => [program.Code, program.Name, program.IsActive.ToString()], ["Code", "Name"]);
        Students = new(Path.Combine(directory, "students.csv"),
            ["Id", "Name", "Email", "Gender", "BirthDate", "ProgramCode", "AcademicRecord", "IsActive"],
            row => row.Length == 8 ? new(row[0], row[1], row[2], ParseDate(row[4]), row[5], row[6], bool.Parse(row[7]), ProfileGenders.Parse(row[3]))
                : new(row[0], row[1], row[2], ParseDate(row[3]), row[4], row[5], row.Length == 6 || bool.Parse(row[6])),
            student => [student.Id, student.Name, student.Email, ProfileGenders.Label(student.Gender), FormatDate(student.BirthDate), student.ProgramCode,
                student.AcademicRecord, student.IsActive.ToString()],
            ["Id", "Name", "Email", "BirthDate", "ProgramCode", "AcademicRecord", "IsActive"],
            ["Id", "Name", "Email", "BirthDate", "ProgramCode", "AcademicRecord"]);
        Courses = new(
            Path.Combine(directory, "courses.csv"), 
            ["Code", "Title", "ProgramCode", "IsActive"],
            row => new(row[0], row[1], row[2], 
                bool.Parse(row[3])),
            course => [course.Code, course.Title, 
                course.ProgramCode, course.IsActive.ToString()]);
        Faculty = new(Path.Combine(directory, "faculty.csv"), ["Id", "Name", "Email", "Gender", "IsActive"],
            row => new(row[0], row[1], row[2], ProfileGenders.Parse(row[3]), bool.Parse(row[4])),
            item => [item.Id, item.Name, item.Email, ProfileGenders.Label(item.Gender), item.IsActive.ToString()]);
        LegacyAssignments = new(Path.Combine(directory, "enrollments.csv"),
            ["StudentId", "CourseCode", "AssignedAtUtc"],
            row => new(row[0], row[1], DateTimeOffset.ParseExact(row[2], "O", CultureInfo.InvariantCulture)),
            enrollment => [enrollment.StudentId, enrollment.CourseCode,
                enrollment.AssignedAt.ToString("O", CultureInfo.InvariantCulture)]);

        Terms = new(Path.Combine(directory, "terms.csv"), ["Code", "Name", "AcademicYear", "Season", "StartDate", "TeachingEndDate", "EndDate"],
            row => row.Length == 4 ? new(row[0], row[1], ParseDate(row[2]), ParseDate(row[3]))
                : new(row[0], row[1], ParseDate(row[4]), ParseDate(row[6]),
                    row[2].Length == 0 ? null : int.Parse(row[2], CultureInfo.InvariantCulture),
                    row[3].Length == 0 ? null : Enum.Parse<SemesterSeason>(row[3]), row[5].Length == 0 ? null : ParseDate(row[5])),
            term => [term.Code, term.Name, term.AcademicYear?.ToString(CultureInfo.InvariantCulture) ?? "", term.Season?.ToString() ?? "",
                FormatDate(term.StartDate), term.TeachingEndDate is { } last ? FormatDate(last) : "", FormatDate(term.EndDate)],
            ["Code", "Name", "StartDate", "EndDate"]);
        Sections = new(Path.Combine(directory, "sections.csv"), ["Id", "Code", "ClassId", "TermCode", "CourseCode", "FacultyId"],
            row => row.Length == 5 ? new(Guid.Parse(row[0]), row[1], "", row[3], row[4], Guid.Parse(row[2]))
                : new(Guid.Parse(row[0]), row[1], row[3], row[4], row[5], Guid.Parse(row[2])),
            section => [section.Id.ToString(), section.Code, section.ClassId.ToString(), section.TermCode, section.CourseCode, section.FacultyId],
            ["Id", "Code", "ClassId", "CourseCode", "FacultyId"]);
        Meetings = new(Path.Combine(directory, "meetings.csv"), ["Id", "SectionId", "Day", "Start", "End", "Room"],
            row => new(Guid.Parse(row[0]), Guid.Parse(row[1]), Enum.Parse<DayOfWeek>(row[2]),
                ParseTime(row[3]), ParseTime(row[4]), row[5]),
            meeting => [meeting.Id.ToString(), meeting.SectionId.ToString(), meeting.Day.ToString(),
                FormatTime(meeting.Start), FormatTime(meeting.End), meeting.Room]);
        LegacyEnrollments = new(Path.Combine(directory, "section-enrollments.csv"), ["SectionId", "StudentId"],
            row => new(Guid.Parse(row[0]), row[1]), enrollment => [enrollment.SectionId.ToString(), enrollment.StudentId]);
        Results = CsvAcademicResults.CreateTable(directory);
        Attendance = CsvAttendanceRepository.CreateTable(directory);
        Classes = new(Path.Combine(directory, "classes.csv"), ["Id", "Code", "Name", "ProgramCode", "StartTermCode", "Status"],
            row => new(Guid.Parse(row[0]), row[1], row[2], row[3], row[4], row.Length == 5 ? ClassStatus.Active : Enum.Parse<ClassStatus>(row[5])),
            item => [item.Id.ToString(), item.Code, item.Name, item.ProgramCode, item.StartTermCode, item.Status.ToString()],
            ["Id", "Code", "Name", "ProgramCode", "TermCode"]);
        ClassEnrollments = new(Path.Combine(directory, "class-enrollments.csv"), ["ClassId", "StudentId", "StartTermCode", "EndTermCodeExclusive"],
            row => row.Length == 2 ? new(Guid.Parse(row[0]), row[1]) : new(Guid.Parse(row[0]), row[1], row[2], row[3]),
            item => [item.ClassId.ToString(), item.StudentId, item.StartTermCode, item.EndTermCodeExclusive], ["ClassId", "StudentId"]);

        if (!initialize) return;
        Directory.CreateDirectory(directory);
        using var writeLock = Writes.Acquire();
        Programs.Initialize([
            new("IT", "Information Technology"),
            new("BUS", "Business Administration"),
            new("DES", "Graphic Design")
        ]);
        Students.Initialize([]);
        Faculty.Initialize([]);
        Courses.Initialize([]);
        Terms.Initialize([]);
        Meetings.Initialize([]);
        Attendance.Initialize([]);
        Results.Initialize([]);
        new CsvMigrationService(this).UpgradeSectionSchema(directory, allowLegacyMigration);
        Classes.Initialize([]);
        ClassEnrollments.Initialize([]);
        Sections.Initialize([]);
        Assessments.Initialize();
        CsvClassJournal.Recover(this);
    }

    private static DateOnly ParseDate(string value) => DateOnly.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string FormatDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static TimeOnly ParseTime(string value) => TimeOnly.ParseExact(value, "HH:mm", CultureInfo.InvariantCulture);
    private static string FormatTime(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);
}
