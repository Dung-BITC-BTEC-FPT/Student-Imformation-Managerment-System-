using System.Text;
using Microsoft.VisualBasic.FileIO;

namespace Sims.Infrastructure;

internal sealed class CsvTable<T>(
    string path, 
    string[] columns, 
    Func<string[], T> decode, 
    Func<T, string[]> encode,
    string[]? legacyColumns = null, 
    string[]? olderColumns = null)
{
    internal string Name => Path.GetFileName(path);

    public IEnumerable<T> Read() => ReadRows(report: null, warn: null);

    internal IEnumerable<T> Inspect(Action<string> report, Action<string> warn) => ReadRows(report, warn);

    private IEnumerable<T> ReadRows(Action<string>? report, Action<string>? warn)
    {
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete, 65536, FileOptions.SequentialScan);
        using var parser = new TextFieldParser(stream, Encoding.UTF8)
        {
            TextFieldType = FieldType.Delimited,
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false
        };
        parser.SetDelimiters(",");

        var header = parser.ReadFields();
        if (header is null || (!header.SequenceEqual(columns) && (legacyColumns is null || !header.SequenceEqual(legacyColumns))
            && (olderColumns is null || !header.SequenceEqual(olderColumns))))
            throw new InvalidDataException($"{Name}: invalid CSV header.");
        if (header.Length != columns.Length)
            warn?.Invoke($"{Name}: supported legacy header. The next normal write will use the current header.");

        while (!parser.EndOfData)
        {
            var line = parser.LineNumber;
            T record;
            try
            {
                var fields = parser.ReadFields();
                if (fields is null || fields.Length != header.Length)
                    throw new InvalidDataException("Incorrect field count.");
                record = decode(fields);
            }
            catch (Exception error) when (error is FormatException or ArgumentException or OverflowException or InvalidDataException or MalformedLineException)
            {
                var reason = error is InvalidDataException ? "Incorrect field count."
                    : error is MalformedLineException ? "Invalid CSV quoting."
                    : "Invalid field type or format.";
                if (report is null)
                    throw new InvalidDataException($"{Name}, line {line}: {reason}", error);
                report($"{Name}, line {line}: {reason}");
                if (error is MalformedLineException) yield break;
                continue;
            }
            yield return record;
        }
    }

    public void Initialize(IEnumerable<T> initialRows)
    {
        if (!File.Exists(path))
            Replace(initialRows);
    }

    public void Replace(IEnumerable<T> rows)
    {
        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true);
                WriteRow(writer, columns);
                foreach (var row in rows)
                    WriteRow(writer, encode(row));
                writer.Flush();
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    private static void WriteRow(TextWriter writer, IEnumerable<string> fields)
    {
        writer.WriteLine(string.Join(",", fields.Select(field =>
            "\"" + field.Replace("\"", "\"\"") + "\"")));
    }
}
