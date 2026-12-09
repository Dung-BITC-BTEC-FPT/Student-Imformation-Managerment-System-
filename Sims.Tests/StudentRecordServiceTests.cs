using Moq;
using Sims.Academics;
using Sims.Application;

namespace Sims.Tests;

public sealed class StudentRecordServiceTests
{
    private static Student StudentRecord() => new("SV01", "Student", "student@example.test", new(2004, 1, 1), "IT", "");

    [Fact]
    public void RegisterDelegatesOnceAndDoesNotUpdate()
    {
        var repository = new Mock<IStudentRecords>();
        var service = new StudentRecordService(repository.Object);
        var student = StudentRecord();

        service.Save(student, editing: false);

        repository.Verify(x => x.Register(student), Times.Once);
        repository.Verify(x => x.UpdateStudent(It.IsAny<Student>()), Times.Never);
    }

    [Fact]
    public void EditDelegatesOnceAndDoesNotRegister()
    {
        var repository = new Mock<IStudentRecords>();
        var service = new StudentRecordService(repository.Object);
        var student = StudentRecord();

        service.Save(student, editing: true);

        repository.Verify(x => x.UpdateStudent(student), Times.Once);
        repository.Verify(x => x.Register(It.IsAny<Student>()), Times.Never);
    }
}
