using Sims.Academics;
using static Sims.Academics.Pagination;
using static Sims.Infrastructure.CsvQueries;

namespace Sims.Infrastructure;

internal sealed class CsvAcademicRepository(CsvAcademicStore store, CsvAcademicQueries queries, TimeProvider clock) : IAcademicRecords
{
    public IReadOnlyList<AcademicProgram> Programs() => store.Programs.Read().ToArray();

    public AcademicCounts CountRecords()
    {
        var courseCount = 0;
        var openCount = 0;
        foreach (var course in store.Courses.Read())
        {
            courseCount++;
            if (course.IsActive)
                openCount++;
        }
        var studentCount = 0;
        var activeCount = 0;
        foreach (var student in store.Students.Read())
        {
            studentCount++;
            if (student.IsActive) activeCount++;
        }
        return new(studentCount, courseCount, openCount, activeCount);
    }

    public Page<Student> FindStudents(string? query, int page, string? program = null, bool? isActive = null, StudentPlacementScope? placement = null,
        ProfileGender? gender = null, IReadOnlySet<string>? classStudentIds = null)
    {
        return Paginate(queries.SearchStudents(query).Where(student =>
            (isActive is null || student.IsActive == isActive) && (string.IsNullOrEmpty(program) || Same(student.ProgramCode, program))
            && (placement is null || placement.Includes(student)) && (gender is null || student.Gender == gender)
            && (classStudentIds is null || classStudentIds.Contains(student.Id))), page);
    }

    public Page<Student> FindUnlinkedStudents(string? query, int page, IReadOnlySet<string> linkedIds) =>
        Paginate(queries.SearchStudents(query).Where(student => !linkedIds.Contains(student.Id)), page);

    public Student? FindStudent(string id) => store.Students.Read().FirstOrDefault(student => Same(student.Id, id));

    public IEnumerable<Student> ExportStudents() => store.Students.Read();

    public IEnumerable<Course> ExportCourses() => store.Courses.Read();

    public ImportBatch<Student> ProcessStudentBatch(ImportBatch<Student> batch, bool commit)
    {
        using var writeLock = commit ? store.Writes.Acquire() : null;
        var currentIds = store.Students.Read().Select(student => student.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var activePrograms = store.Programs.Read().Where(program => program.IsActive)
            .Select(program => program.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var accepted = new List<ImportRow<Student>>();
        var errors = batch.Issues.ToList();
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        foreach (var row in batch.Rows)
        {
            var student = row.Value;
            if (!activePrograms.Contains(student.ProgramCode))
                errors.Add(new(row.Line, "Choose an active academic program."));
            else if (student.BirthDate > today)
                errors.Add(new(row.Line, "The date of birth cannot be in the future."));
            else if (!currentIds.Add(student.Id))
                errors.Add(new(row.Line, "This student ID appears more than once or already exists.", Duplicate: true));
            else
                accepted.Add(row);
        }
        if (commit && accepted.Count != 0)
            store.Students.Replace(store.Students.Read().Concat(accepted.Select(row => row.Value)));
        return batch with { Rows = accepted, Issues = errors.OrderBy(error => error.Line).ToArray() };
    }

    public Page<Course> FindCourses(string? query, int page, string? program = null, bool activeOnly = false, bool? isActive = null)
    {
        query = query?.Trim() ?? "";
        return Paginate(store.Courses.Read().Where(course =>
            (!activeOnly || course.IsActive) && (isActive is null || course.IsActive == isActive)
            && (string.IsNullOrEmpty(program) || Same(course.ProgramCode, program))
            && (Contains(course.Code, query) || Contains(course.Title, query))), page);
    }

    public Course? FindCourse(string code) => store.Courses.Read().FirstOrDefault(course => Same(course.Code, code));

    public void Register(Student student)
    {
        using var writeLock = store.Writes.Acquire();
        ValidateStudent(student, requireActiveProgram: true);

        if (FindStudent(student.Id) is not null)
            throw new AcademicRuleException("This student ID already exists.");

        store.Students.Replace(store.Students.Read().Append(student));
    }

    public void UpdateStudent(Student student)
    {
        using var writeLock = store.Writes.Acquire();
        var current = FindStudent(student.Id) ?? throw new AcademicRuleException("The student was not found.");
        var programChanged = !Same(current.ProgramCode, student.ProgramCode);
        ValidateStudent(student, requireActiveProgram: programChanged);
        if (programChanged && store.ClassEnrollments.Read().Any(entry => Same(entry.StudentId, current.Id)))
            throw new AcademicRuleException("Remove this student's class memberships before changing their program.");

        store.Students.Replace(store.Students.Read().Select(existing => Same(existing.Id, current.Id)
            ? student with { Id = current.Id } : existing));
    }

    public void SaveProgram(AcademicProgram program, bool editing)
    {
        using var writeLock = store.Writes.Acquire();
        var existing = store.Programs.Read().FirstOrDefault(item => Same(item.Code, program.Code));
        if (editing)
        {
            if (existing is null)
                throw new AcademicRuleException("The academic program was not found.");
            store.Programs.Replace(store.Programs.Read().Select(item => Same(item.Code, existing.Code)
                ? program with { Code = existing.Code } : item));
            return;
        }
        if (existing is not null)
            throw new AcademicRuleException("This program code already exists.");
        store.Programs.Replace(store.Programs.Read().Append(program));
    }

    public void AddCourse(Course course)
    {
        using var writeLock = store.Writes.Acquire();
        queries.EnsureProgram(course.ProgramCode, requireActive: true);
        if (FindCourse(course.Code) is not null)
            throw new AcademicRuleException("This course code already exists.");

        store.Courses.Replace(store.Courses.Read().Append(course));
    }

    public void UpdateCourse(Course course)
    {
        using var writeLock = store.Writes.Acquire();
        var current = FindCourse(course.Code) ?? throw new AcademicRuleException("The course was not found.");
        var programChanged = !Same(current.ProgramCode, course.ProgramCode);
        queries.EnsureProgram(course.ProgramCode, requireActive: programChanged || (course.IsActive && !current.IsActive));
        if (programChanged && store.Sections.Read().Any(entry => Same(entry.CourseCode, course.Code)))
        {
            throw new AcademicRuleException("The academic program cannot be changed after the course has class sections.");
        }

        store.Courses.Replace(store.Courses.Read().Select(existing => Same(existing.Code, course.Code) ? course : existing));
    }

    private void ValidateStudent(Student student, bool requireActiveProgram)
    {
        queries.EnsureProgram(student.ProgramCode, requireActiveProgram);
        if (student.BirthDate > DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime))
            throw new AcademicRuleException("The date of birth cannot be in the future.");
    }

    public void DeleteStudent(string id)
    {
        using var writeLock = store.Writes.Acquire();
        if (store.Attendance.Read().Any(item => Same(item.StudentId, id)))
            throw new AcademicRuleException("This student has attendance history. Set the student to Inactive to retain the record.");
        var student = FindStudent(id) ?? throw new AcademicRuleException("The student was not found.");
        if (store.Assessments.Submissions.Read().Any(item => Same(item.StudentId, id)))
            throw new AcademicRuleException("This student has assignment submissions. Set the student to Inactive to retain the record.");
        if (!string.IsNullOrWhiteSpace(student.AcademicRecord) || store.Results.Read().Any(item => Same(item.StudentId, id)))
            throw new AcademicRuleException("This student has academic results or academic history. Set the student to Inactive to retain the record.");
        if (store.ClassEnrollments.Read().Any(item => Same(item.StudentId, id)))
            throw new AcademicRuleException("Remove this student's class memberships before deleting the student.");

        store.Students.Replace(store.Students.Read().Where(item => !Same(item.Id, id)));
    }

    public void DeleteProgram(string code)
    {
        using var writeLock = store.Writes.Acquire();
        queries.EnsureProgram(code, requireActive: false);
        if (store.Students.Read().Any(item => Same(item.ProgramCode, code)) || store.Courses.Read().Any(item => Same(item.ProgramCode, code))
            || store.Classes.Read().Any(item => Same(item.ProgramCode, code)))
            throw new AcademicRuleException("This academic program still has students, courses or classes.");

        store.Programs.Replace(store.Programs.Read().Where(item => !Same(item.Code, code)));
    }

    public void DeleteCourse(string code)
    {
        using var writeLock = store.Writes.Acquire();
        if (FindCourse(code) is null)
            throw new AcademicRuleException("The course was not found.");
        if (store.Sections.Read().Any(item => Same(item.CourseCode, code)))
            throw new AcademicRuleException("This course still has class sections. Delete those sections first.");

        store.Courses.Replace(store.Courses.Read().Where(item => !Same(item.Code, code)));
    }
}
