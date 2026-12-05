using System.ComponentModel.DataAnnotations;
using Sims.Academics;

namespace Sims.Models;

public sealed record StudentClassCourse(Section Section, string CourseName, string? Faculty, int Lessons = 0);
public sealed record StudentClassPage(TermSelection Selection, StudentClass? Group, string? Program, int Size,
    IReadOnlyList<StudentClassCourse> Courses);
public sealed record FacultyClassPage(TermSelection Selection, IReadOnlyList<StudentClass> Classes,
    StudentClass? Selected, IReadOnlyList<Section> Sections, bool Results, IReadOnlyList<FacultyClassRow>? Summary = null,
    IReadOnlyDictionary<string, string>? CourseNames = null);
public sealed record FacultyClassRow(StudentClass Group, IReadOnlyList<string> Subjects, int Students, int UpcomingLessons);
public sealed record FacultyStudentRow(Student Student, StudentClass? Class, string ProgramName);
public sealed record FacultyStudentsPage(Page<FacultyStudentRow> Students, IReadOnlyList<StudentClass> Classes,
    IReadOnlyList<SectionEntry> Sections, Guid? ClassId, Guid? SectionId, string? Query, TermSelection Selection);
public sealed record AcademicResultsDirectory(Page<AcademicResultEntry> Rows, AcademicResultFilter Filter,
    IReadOnlyList<Term> Terms, IReadOnlyList<StudentClass> Classes, IReadOnlyList<Course> Courses,
    SectionEntry? Subject = null, Page<FacultyStudent>? Roster = null);

public sealed record PortalClasses(TermSelection Selection, Page<StudentClassCourse>? Sections);
public sealed record FacultyStudent(Student Student, AcademicResult? Result);
public sealed record FacultyStudentProfile(Student Student, string ProgramName);
public sealed record FacultySection(Section Section, string CourseName, Page<FacultyStudent> Students);
public sealed record ResultsPage(Student Student, Page<AcademicResultEntry> Results);

public sealed class ResultInput
{
    public Guid SectionId { get; set; }

    [Required]
    public string StudentId { get; set; } = "";

    [Required, EnumDataType(typeof(ResultGrade)), Display(Name = "Result")]
    public ResultGrade? Grade { get; set; }

    [StringLength(2000)]
    public string? Remarks { get; set; }
}
