using Sims.Academics;

namespace Sims.Application;

// The application layer coordinates student registration and updates.
// Validation and CSV transaction invariants remain in the repository contract.
public interface IStudentRecordService
{
    void Save(Student student, bool editing);
}

public sealed class StudentRecordService(IStudentRecords records) : IStudentRecordService
{
    public void Save(Student student, bool editing)
    {
        if (editing)
            records.UpdateStudent(student);
        else
            records.Register(student);
    }
}
