using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.VisualBasic.FileIO;
using Sims.Academics;

namespace Sims.Infrastructure;

internal static class CsvExchange
{
    public static ImportBatch<T> Parse<T>(IFormFile? file, string[] header, int rowLimit, Func<string[], T> map, string[]? legacy = null)
    {
        if (file is null || file.Length == 0 || file.Length > 32 * 1024 * 1024)
            throw new AcademicRuleException("Upload a CSV file no larger than 32 MB.");

        using var stream = file.OpenReadStream();
        using var parser = new TextFieldParser(stream, new UTF8Encoding(false, true))
        {
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = true
        };
        parser.SetDelimiters(",");
        var valid = new List<ImportRow<T>>();
        var errors = new List<ImportIssue>();
        var total = 0;
        try
        {
            if (parser.ReadFields() is not { } columns || (!columns.SequenceEqual(header, StringComparer.OrdinalIgnoreCase)
                && (legacy is null || !columns.SequenceEqual(legacy, StringComparer.OrdinalIgnoreCase))))
                throw new AcademicRuleException($"Use the CSV template with this header: {string.Join(", ", header)}.");

            while (!parser.EndOfData)
            {
                if (++total > rowLimit)
                    throw new AcademicRuleException($"This import supports up to {rowLimit:N0} records per file.");

                var line = parser.LineNumber;
                string[]? fields;
                try
                {
                    fields = parser.ReadFields();
                }
                catch (MalformedLineException)
                {
                    errors.Add(new(line, "Invalid CSV quoting."));
                    continue;
                }
                if (fields is null || fields.Length != columns.Length)
                {
                    errors.Add(new(line, $"Expected {columns.Length} columns."));
                    continue;
                }

                T item;
                try
                {
                    item = map(fields);
                }
                catch (AcademicRuleException error)
                {
                    errors.Add(new(line, error.Message));
                    continue;
                }
                var errorsForRow = new List<ValidationResult>();
                if (Validator.TryValidateObject(item!, new ValidationContext(item!), errorsForRow, validateAllProperties: true))
                    valid.Add(new(line, item));
                else
                    errors.Add(new(line, string.Join(" ", errorsForRow.Select(error => error.ErrorMessage))));
            }
        }
        catch (DecoderFallbackException)
        {
            throw new AcademicRuleException("The CSV is not valid Unicode. Save the file as UTF-8.");
        }
        catch (MalformedLineException)
        {
            throw new AcademicRuleException("The CSV header is malformed.");
        }
        return new(Guid.NewGuid(), total, valid, errors);
    }

    public static async Task ExportAsync(HttpResponse response, string fileName, string[] header,
        IEnumerable<string[]> rows, CancellationToken cancellationToken)
    {
        response.ContentType = "text/csv; charset=utf-8";
        response.Headers.ContentDisposition = $"attachment; filename=\"{fileName}\"";
        await using var writer = new StreamWriter(response.Body, new UTF8Encoding(true), 16384, leaveOpen: true);
        await writer.WriteLineAsync(Encode(header).AsMemory(), cancellationToken);
        foreach (var row in rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await writer.WriteLineAsync(Encode(row.Select(SpreadsheetSafe)).AsMemory(), cancellationToken);
        }
        await writer.FlushAsync(cancellationToken);
    }

    private static string SpreadsheetSafe(string value)
    {
        var trimmed = value.AsSpan().TrimStart();
        return value.Length > 0 && (value[0] is '\t' or '\r' or '\n'
            || (trimmed.Length > 0 && trimmed[0] is '=' or '+' or '-' or '@'))
            ? "'" + value : value;
    }

    private static string Encode(IEnumerable<string> values) =>
        string.Join(",", values.Select(value => "\"" + value.Replace("\"", "\"\"") + "\""));
}
