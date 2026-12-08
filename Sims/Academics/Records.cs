using System.ComponentModel.DataAnnotations;

namespace Sims.Academics;

public enum ProfileGender
{
    [Display(Name = "Not Specified")] NotSpecified,
    Female,
    Male,
    Other
}

public static class ProfileGenders
{
    public static string Label(ProfileGender gender) => gender == ProfileGender.NotSpecified ? "Not Specified" : gender.ToString();

    public static ProfileGender Parse(string value)
    {
        var normalized = value.Replace(" ", "", StringComparison.Ordinal);
        if (Enum.TryParse<ProfileGender>(normalized, true, out var gender) && Enum.IsDefined(gender)) return gender;
        throw new FormatException("Invalid gender.");
    }
}

public sealed record AcademicProgram(string Code, string Name, bool IsActive = true);
public sealed record Student(string Id, string Name, string Email, DateOnly BirthDate,
    string ProgramCode, string AcademicRecord, bool IsActive = true, ProfileGender Gender = ProfileGender.NotSpecified);
public sealed record FacultyProfile(string Id, string Name, string Email, ProfileGender Gender, bool IsActive = true);
public interface IFacultyRecords
{
    IReadOnlyList<FacultyProfile> Profiles();
    FacultyProfile? Find(string id);
    FacultyProfile CreateWithNextId(FacultyProfile profile);
    void Save(FacultyProfile profile, bool editing);
    void Delete(string id);
    ImportBatch<FacultyProfile> Import(ImportBatch<FacultyProfile> batch, bool commit);
}
public sealed record Course(string Code, string Title, string ProgramCode, bool IsActive);
public sealed record Enrollment(string StudentId, string CourseCode, DateTimeOffset AssignedAt);
public sealed record AcademicCounts(int Students, int Courses, int OpenCourses, int ActiveStudents);
public sealed record StudentPlacementScope(IReadOnlySet<string> Programs, IReadOnlySet<string> Assigned)
{
    public bool Includes(Student student) => student.IsActive && Programs.Contains(student.ProgramCode) && !Assigned.Contains(student.Id);
}

public sealed record Page<T>(IReadOnlyList<T> Items, int Number, bool HasNext)
{
    public bool HasPrevious => Number > 1;
}

public sealed class AcademicRuleException(string message) : Exception(message);

public interface IStudentDirectory
{
    Page<Student> FindStudents(string? query, int page, string? program = null, bool? isActive = null, StudentPlacementScope? placement = null,
        ProfileGender? gender = null, IReadOnlySet<string>? classStudentIds = null);
    Page<Student> FindUnlinkedStudents(string? query, int page, IReadOnlySet<string> linkedIds);
    Student? FindStudent(string id);
    IEnumerable<Student> ExportStudents();
}

public interface IStudentRecords : IStudentDirectory
{
    void Register(Student student);
    void UpdateStudent(Student student);
    void DeleteStudent(string id);
}

public interface ICourseRecords
{
    Page<Course> FindCourses(string? query, int page, string? program = null, bool activeOnly = false, bool? isActive = null);
    Course? FindCourse(string code);
    void AddCourse(Course course);
    void UpdateCourse(Course course);
    void DeleteCourse(string code);
    IEnumerable<Course> ExportCourses();
}

public interface IProgramRecords
{
    IReadOnlyList<AcademicProgram> Programs();
    void SaveProgram(AcademicProgram program, bool editing);
    void DeleteProgram(string code);
}

public interface IStudentImport
{
    ImportBatch<Student> ProcessStudentBatch(ImportBatch<Student> batch, bool commit);
}

public interface IAcademicRecords : IStudentRecords, ICourseRecords, IProgramRecords, IStudentImport
{
    AcademicCounts CountRecords();
}
