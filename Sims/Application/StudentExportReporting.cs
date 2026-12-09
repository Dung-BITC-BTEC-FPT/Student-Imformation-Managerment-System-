using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Sims.Academics;

namespace Sims.Application;

// An application service keeps report orchestration outside MVC controllers.
public interface IStudentReportService
{
    StudentReportFile Generate(string format);
}

public sealed record StudentReportFile(byte[] Content, string FileName, string ContentType);

public interface IStudentDocumentExporter
{
    byte[] Export(string[] headings, IReadOnlyList<string[]> rows);
}

// GoF Factory Method: a concrete creator decides which exporter to instantiate.
public abstract class StudentReportCreator
{
    public abstract string Format { get; }
    public abstract string FileExtension { get; }
    public abstract string ContentType { get; }
    protected abstract IStudentDocumentExporter CreateExporter();

    public StudentReportFile Generate(string[] headings, IReadOnlyList<string[]> rows)
        => new(CreateExporter().Export(headings, rows), "students." + FileExtension, ContentType);
}

public sealed class ExcelStudentReportCreator : StudentReportCreator
{
    public override string Format => "excel";
    public override string FileExtension => "xlsx";
    public override string ContentType => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    protected override IStudentDocumentExporter CreateExporter() => new ExcelStudentDocumentExporter();
}

public sealed class PdfStudentReportCreator : StudentReportCreator
{
    public override string Format => "pdf";
    public override string FileExtension => "pdf";
    public override string ContentType => "application/pdf";
    protected override IStudentDocumentExporter CreateExporter() => new PdfStudentDocumentExporter();
}

public sealed class StudentReportService(IStudentDirectory directory, IEnumerable<StudentReportCreator> creators) : IStudentReportService
{
    private static readonly string[] Headings = ["Student ID", "Full name", "Email", "Program", "Status"];
    public StudentReportFile Generate(string format)
    {
        var creator = creators.FirstOrDefault(item => string.Equals(item.Format, format, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException("Unsupported report format.", nameof(format));

        // A paginated report is deliberately bounded; CSV remains the streaming full-data export.
        var limit = creator.Format == "pdf" ? 5_000 : 25_000;
        var students = directory.ExportStudents().Take(limit + 1).ToArray();
        if (students.Length > limit)
            throw new AcademicRuleException($"The {creator.Format.ToUpperInvariant()} report supports at most {limit:N0} students. Use CSV for larger datasets.");

        var rows = students.Select(student => new[]
        {
            student.Id, student.Name, student.Email, student.ProgramCode, student.IsActive ? "Active" : "Inactive"
        }).ToArray();
        return creator.Generate(Headings, rows);
    }
}

public sealed class ExcelStudentDocumentExporter : IStudentDocumentExporter
{
    public byte[] Export(string[] headings, IReadOnlyList<string[]> rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Students");
        for (var column = 0; column < headings.Length; column++)
            sheet.Cell(1, column + 1).Value = headings[column];

        for (var row = 0; row < rows.Count; row++)
            for (var column = 0; column < headings.Length; column++)
            {
                var value = rows[row][column];
                // Export untrusted fields as literal text, never as spreadsheet formulas.
                sheet.Cell(row + 2, column + 1).SetValue(value);
                // SetValue(string) retains text values rather than evaluating formulas.
            }

        var headingRange = sheet.Range(1, 1, 1, headings.Length);
        headingRange.Style.Font.Bold = true;
        headingRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#DBEAFE");
        sheet.SheetView.FreezeRows(1);
        sheet.Columns(1, headings.Length).Width = 24;
        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return output.ToArray();
    }
}

public sealed class PdfStudentDocumentExporter : IStudentDocumentExporter
{
    public byte[] Export(string[] headings, IReadOnlyList<string[]> rows)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        return Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(24);
            page.DefaultTextStyle(style => style.FontSize(8));
            page.Header().PaddingBottom(12).Text("SIMS - Student report").Bold().FontSize(17);
            page.Content().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    foreach (var _ in headings)
                        columns.RelativeColumn();
                });
                table.Header(header =>
                {
                    foreach (var heading in headings)
                        header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text(heading).Bold();
                });
                foreach (var row in rows)
                    foreach (var value in row)
                        table.Cell().BorderBottom(0.4f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(value);
            });
            page.Footer().AlignRight().Text(text =>
            {
                text.Span("Page ");
                text.CurrentPageNumber();
            });
        })).GeneratePdf();
    }
}
