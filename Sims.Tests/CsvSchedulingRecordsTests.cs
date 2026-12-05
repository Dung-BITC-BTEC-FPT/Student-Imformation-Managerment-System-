using Sims.Academics;
using Sims.Infrastructure;

namespace Sims.Tests;

public sealed class CsvSchedulingRecordsTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("sims-schedule-").FullName;
    private CsvTestRepositories Open() => new(folder);

    [Fact]
    public void ChangingTermDatesRechecksConflictsAcrossTerms()
    {
        var records = Open();
        records.Catalog.AddCourse(new("IT01", "Programming", "IT", true));
        var january = new Term("JAN", "January", new(2027, 1, 1), new(2027, 1, 31));
        var march = new Term("MAR", "March", new(2027, 3, 1), new(2027, 3, 31));
        records.Terms.AddTerm(january);
        records.Terms.AddTerm(march);
        var first = AddSection(records, "A01", january.Code, "IT01", "faculty-one");
        var second = AddSection(records, "B01", march.Code, "IT01", "faculty-two");
        records.Schedule.SaveMeeting(Meeting(first, 9, 10, "Lab 1"));
        records.Schedule.SaveMeeting(Meeting(second, 9, 10, "Lab 1"));

        Assert.Throws<AcademicRuleException>(() => records.Terms.UpdateTerm(january with { EndDate = march.EndDate }));
        Assert.Equal(january, Open().Terms.FindTerm(january.Code));
        records.Terms.UpdateTerm(january with { Name = "January revised", EndDate = new(2027, 2, 15) });
        Assert.Equal("January revised", Open().Terms.FindTerm(january.Code)?.Name);
    }

    [Fact]
    public void WeeklyConflictsCheckRoomsFacultyAndOverlappingTermDates()
    {
        var records = Open();
        records.Terms.AddTerm(new("SPRING", "Spring", new(2027, 1, 11), new(2027, 4, 30)));
        records.Terms.AddTerm(new("OVERLAP", "Overlap", new(2027, 4, 1), new(2027, 6, 1)));
        records.Terms.AddTerm(new("FALL", "Fall", new(2027, 8, 1), new(2027, 12, 1)));
        records.Catalog.AddCourse(new("IT01", "Programming", "IT", true));
        var first = AddSection(records, "A01", "SPRING", "IT01", "faculty-one");
        var overlapping = AddSection(records, "B01", "OVERLAP", "IT01", "faculty-two");
        var later = AddSection(records, "C01", "FALL", "IT01", "faculty-one");
        records.Schedule.SaveMeeting(Meeting(first, 9, 10, "Lab 1"));

        Assert.Throws<AcademicRuleException>(() => records.Terms.AddTerm(new("BAD", "Invalid", new(2027, 2, 1), new(2027, 1, 1))));
        Assert.Throws<AcademicRuleException>(() => AddSection(records, "a01", "SPRING", "IT01", "faculty-two"));
        Assert.Throws<AcademicRuleException>(() => records.Schedule.SaveMeeting(Meeting(overlapping, 9, 10, "lab 1")));
        Assert.Throws<AcademicRuleException>(() => records.Schedule.SaveMeeting(Meeting(first, 9, 10, "Lab 2")));
        records.Schedule.SaveMeeting(Meeting(overlapping, 9, 10, "Lab 2"));
        Assert.Throws<AcademicRuleException>(() => records.Sections.SetSectionFaculty(overlapping.Id, "faculty-one"));
        records.Schedule.SaveMeeting(Meeting(overlapping, 10, 11, "Lab 1"));
        records.Schedule.SaveMeeting(Meeting(later, 9, 10, "Lab 1"));

        Assert.Equal(2, Open().Schedule.MeetingsFor(overlapping.Id).Count);
        Assert.Equal("faculty-two", Open().Sections.FindSection(overlapping.Id)?.FacultyId);
    }

    [Fact]
    public void EnrollmentPreservesCourseEligibilityAndRejectsConflictingSections()
    {
        var records = Open();
        var term = new Term("SPRING", "Spring", new(2027, 1, 11), new(2027, 4, 30));
        records.Terms.AddTerm(term);
        records.Catalog.AddCourse(new("IT01", "Programming", "IT", true));
        records.Catalog.AddCourse(new("IT02", "Databases", "IT", true));
        records.Catalog.Register(new("S01", "First Student", "s01@example.test", new(2004, 1, 1), "IT", ""));
        var group = Guid.NewGuid();
        records.Classes.SaveClass(new(group, "IT-A", "Class A", "IT", term.Code), false, []);
        var first = new Section(Guid.NewGuid(), "A01", term.Code, "IT01", "faculty-one", group);
        var second = new Section(Guid.NewGuid(), "B01", term.Code, "IT02", "faculty-two", group);
        records.Sections.AddSections(group, [first, second]);
        records.Schedule.SaveMeeting(Meeting(first, 9, 10, "Lab 1"));
        Assert.Throws<AcademicRuleException>(() => records.Schedule.SaveMeeting(Meeting(second, 9, 10, "Lab 2")));
        var otherMeeting = Meeting(second, 10, 11, "Lab 2");
        records.Schedule.SaveMeeting(otherMeeting);
        records.Classes.AddClassStudents(group, ["S01"]);
        Assert.Throws<AcademicRuleException>(() => records.Classes.AddClassStudents(group, ["S01"]));
        var duplicate = Guid.NewGuid();
        records.Classes.SaveClass(new(duplicate, "IT-B", "Class B", "IT", term.Code), false, []);
        Assert.Throws<AcademicRuleException>(() => records.Classes.AddClassStudents(duplicate, ["S01"]));

        records.Schedule.SaveMeeting(otherMeeting, editing: true);
        Assert.Equal(new TimeOnly(10, 0), Assert.Single(Open().Schedule.MeetingsFor(second.Id)).Start);
        Assert.Equal(2, Open().Schedule.Timetable(term, studentId: "S01").Count);
        Assert.Empty(Open().Schedule.Timetable(term, studentId: "S02"));
        Assert.Equal("IT02", Assert.Single(Open().Schedule.Timetable(term, facultyId: "faculty-two")).Section.Section.CourseCode);
        Assert.Equal("S01", Assert.Single(Open().Sections.SectionRoster(second.Id, 1).Items).Id);

        records.Schedule.RemoveMeeting(second.Id, otherMeeting.Id);
        records.Classes.RemoveClassStudent(group, "S01");
        Assert.Empty(Open().Schedule.Timetable(term, studentId: "S01"));
        Assert.Empty(Open().Sections.SectionRoster(first.Id, 1).Items);
        Assert.Empty(Open().Sections.CoursesForStudent("S01", 1).Items);
    }

    [Fact]
    public void ClassEnrollmentRejectsMixedProgramsAndConflictsAcrossTerms()
    {
        var records = Open();
        records.Terms.AddTerm(new("T1", "First", new(2027, 1, 1), new(2027, 4, 1)));
        records.Terms.AddTerm(new("T2", "Second", new(2027, 2, 1), new(2027, 4, 10)));
        records.Catalog.AddCourse(new("IT01", "Programming", "IT", true));
        records.Catalog.Register(new("S01", "Student", "s01@example.test", new(2004, 1, 1), "IT", ""));
        records.Catalog.Register(new("S02", "Business student", "s02@example.test", new(2004, 1, 1), "BUS", ""));
        var first = AddSection(records, "SEC1", "T1", "IT01", "faculty-one");
        var second = AddSection(records, "SEC2", "T2", "IT01", "faculty-two");
        var firstMeeting = Meeting(first, 9, 10, "Lab 1");
        records.Schedule.SaveMeeting(firstMeeting);
        records.Schedule.SaveMeeting(Meeting(second, 9, 10, "Lab 2"));
        Assert.Throws<AcademicRuleException>(() => records.Classes.AddClassStudents(first.ClassId, ["S01", "S02"]));
        Assert.Empty(records.Sections.SectionRoster(first.Id, 1).Items);
        records.Classes.AddClassStudents(first.ClassId, ["S01"]);
        Assert.Throws<AcademicRuleException>(() => records.Classes.AddClassStudents(second.ClassId, ["S01"]));
        Assert.Throws<AcademicRuleException>(() => records.Classes.TransferStudent(first.ClassId, second.ClassId, "S01", "T2"));
        records.Schedule.SaveMeeting(firstMeeting with { Start = new(8, 0), End = new(9, 0) }, editing: true);
        records.Classes.TransferStudent(first.ClassId, second.ClassId, "S01", "T2");
        Assert.Equal(2, records.Classes.ClassesForStudent("S01").Count);
        Assert.Equal(first.ClassId, records.Classes.ClassForStudent("S01", "T1")?.Id);
        Assert.Equal(second.ClassId, records.Classes.ClassForStudent("S01", "T2")?.Id);
    }

    private static Section AddSection(CsvTestRepositories records, string code, string term, string course, string faculty)
    {
        var classId = Guid.NewGuid();
        records.Classes.SaveClass(new(classId, code, code, "IT", term), false, []);
        var section = new Section(Guid.NewGuid(), code, term, course, faculty, classId);
        records.Sections.AddSection(section);
        return section;
    }

    private static ClassMeeting Meeting(Section section, int startHour, int endHour, string room) =>
        new(Guid.NewGuid(), section.Id, DayOfWeek.Monday, new(startHour, 0), new(endHour, 0), room);

    public void Dispose() => Directory.Delete(folder, recursive: true);
}

