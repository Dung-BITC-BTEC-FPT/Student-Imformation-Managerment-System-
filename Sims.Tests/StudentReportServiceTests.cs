using Moq;
using Sims.Academics;
using Sims.Application;

namespace Sims.Tests;

public sealed class StudentReportServiceTests
{
    private static Student StudentRecord(string id) =>
        new(id, "Nguyễn Văn A", "student@example.test", new DateOnly(2004, 1, 1), "IT", "");

    [Fact]
    public void ExcelReportUsesMockedDirectoryAndProducesXlsx()
    {
        var directory = new Mock<IStudentDirectory>();
        directory.Setup(x => x.ExportStudents()).Returns([StudentRecord("SV01")]);
        var service = new StudentReportService(directory.Object, [new ExcelStudentReportCreator(), new PdfStudentReportCreator()]);

        var result = service.Generate("excel");

        Assert.Equal("students.xlsx", result.FileName);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", result.ContentType);
        Assert.True(result.Content.Length > 100);
        Assert.Equal((byte)'P', result.Content[0]);
        Assert.Equal((byte)'K', result.Content[1]);
        directory.Verify(x => x.ExportStudents(), Times.Once);
    }

    [Fact]
    public void PdfReportProducesPdfDocument()
    {
        var directory = new Mock<IStudentDirectory>();
        directory.Setup(x => x.ExportStudents()).Returns([StudentRecord("SV01")]);
        var service = new StudentReportService(directory.Object, [new PdfStudentReportCreator()]);

        var result = service.Generate("pdf");

        Assert.Equal("students.pdf", result.FileName);
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(result.Content, 0, 4));
        directory.Verify(x => x.ExportStudents(), Times.Once);
    }

    [Fact]
    public void UnknownFormatDoesNotReadStudentData()
    {
        var directory = new Mock<IStudentDirectory>();
        var service = new StudentReportService(directory.Object, [new ExcelStudentReportCreator()]);

        Assert.Throws<ArgumentException>(() => service.Generate("docx"));
        directory.Verify(x => x.ExportStudents(), Times.Never);
    }

    [Fact]
    public void ExcessivelyLargePdfReportIsRejected()
    {
        var directory = new Mock<IStudentDirectory>();
        directory.Setup(x => x.ExportStudents()).Returns(Enumerable.Range(0, 5001).Select(x => StudentRecord($"SV{x:D6}")));
        var service = new StudentReportService(directory.Object, [new PdfStudentReportCreator()]);

        Assert.Throws<AcademicRuleException>(() => service.Generate("pdf"));
    }
}
