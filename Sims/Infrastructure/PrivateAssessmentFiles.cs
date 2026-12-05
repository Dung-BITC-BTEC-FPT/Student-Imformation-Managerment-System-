using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Sims.Academics;

namespace Sims.Infrastructure;

internal sealed class PrivateAssessmentFiles(string directory, long maxBytes)
{
    internal const long DefaultMaxBytes = 20 * 1024 * 1024;
    internal const long MaxRequestBytes = 51 * 1024 * 1024;
    internal const string Pdf = "application/pdf";
    internal const string Docx = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    private const long MaxExpandedBytes = 100 * 1024 * 1024;

    internal PrivateFile Save(IFormFile upload, string accountId, DateTimeOffset now)
    {
        var name = Path.GetFileName(upload.FileName.Replace('\\', '/'));
        if (name.Length is 0 or > 200 || name.Any(char.IsControl))
            throw new AcademicRuleException("Choose a file with a valid filename.");
        var type = Path.GetExtension(name).ToLowerInvariant() switch
        {
            ".pdf" => Pdf,
            ".docx" => Docx,
            _ => throw new AcademicRuleException("Choose a PDF or DOCX file.")
        };
        if (upload.Length <= 0 || upload.Length > maxBytes)
            throw new AcademicRuleException($"Choose a non-empty file of at most {maxBytes / (1024 * 1024)} MB.");

        Directory.CreateDirectory(directory);
        var id = Guid.NewGuid();
        var temporary = Path.Combine(directory, id.ToString("N") + ".pending");
        try
        {
            long size;
            string hash;
            using (var input = upload.OpenReadStream())
            using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            {
                var buffer = new byte[65536];
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if (output.Length + read > maxBytes)
                        throw new AcademicRuleException("The file exceeds the upload limit.");
                    output.Write(buffer, 0, read);
                }
                size = output.Length;
                output.Position = 0;
                if (!(type == Pdf ? IsPdf(output) : IsDocx(output)))
                    throw new AcademicRuleException("The file content does not match a valid PDF or DOCX document.");
                output.Position = 0;
                hash = Convert.ToHexString(SHA256.HashData(output));
                output.Flush(flushToDisk: true);
            }
            File.Move(temporary, FilePath(id));
            return new(id, name, type, size, hash, accountId, now);
        }
        finally { File.Delete(temporary); }
    }

    internal Stream Open(PrivateFile file) =>
        new FileStream(FilePath(file.Id), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);

    internal bool Exists(Guid id) => File.Exists(FilePath(id));

    internal IEnumerable<(Guid Id, bool Pending)> StoredFiles()
    {
        if (!Directory.Exists(directory)) yield break;
        foreach (var path in Directory.EnumerateFiles(directory))
        {
            var extension = Path.GetExtension(path);
            if (extension is ".blob" or ".pending" && Guid.TryParseExact(Path.GetFileNameWithoutExtension(path), "N", out var id))
                yield return (id, extension == ".pending");
        }
    }

    internal void Recover(IReadOnlySet<Guid> referenced)
    {
        if (!Directory.Exists(directory)) return;
        foreach (var path in Directory.EnumerateFiles(directory))
        {
            var extension = Path.GetExtension(path);
            if (Guid.TryParseExact(Path.GetFileNameWithoutExtension(path), "N", out var id)
                && (extension == ".pending" || extension == ".blob" && !referenced.Contains(id)))
                File.Delete(path);
        }
    }

    private string FilePath(Guid id) => Path.Combine(directory, id.ToString("N") + ".blob");

    private static bool IsPdf(Stream stream)
    {
        Span<byte> signature = stackalloc byte[8];
        if (stream.Length < 20 || stream.Read(signature) != signature.Length || !signature[..5].SequenceEqual("%PDF-"u8)
            || signature[5] is not ((byte)'1' or (byte)'2') || signature[6] != '.' || signature[7] is < (byte)'0' or > (byte)'9')
            return false;
        var tail = new byte[(int)Math.Min(stream.Length, 1024)];
        stream.Seek(-tail.Length, SeekOrigin.End);
        stream.ReadExactly(tail);
        var suffix = Encoding.ASCII.GetString(tail).TrimEnd();
        var marker = suffix.LastIndexOf("startxref", StringComparison.Ordinal);
        if (marker < 0 || !suffix.EndsWith("%%EOF", StringComparison.Ordinal)
            || !long.TryParse(suffix.AsSpan(marker + 9, suffix.Length - marker - 14).Trim(),
                NumberStyles.None, CultureInfo.InvariantCulture, out var crossReference)
            || crossReference < 8 || crossReference >= stream.Length - 5)
            return false;
        stream.Position = crossReference;
        var prefix = new byte[(int)Math.Min(stream.Length - crossReference, 1024)];
        stream.ReadExactly(prefix);
        var reference = Encoding.ASCII.GetString(prefix);
        var dictionary = reference.IndexOf("stream", StringComparison.Ordinal);
        return reference.StartsWith("xref", StringComparison.Ordinal)
            || char.IsAsciiDigit(reference[0]) && dictionary > 0 && reference[..dictionary].Contains("/XRef", StringComparison.Ordinal);
    }

    private static bool IsDocx(Stream stream)
    {
        try
        {
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
            if (archive.Entries.Count is 0 or > 1000) return false;
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long expanded = 0;
            foreach (var entry in archive.Entries)
            {
                var name = entry.FullName;
                if (name.StartsWith('/') || name.Contains('\\') || name.Contains(':')
                    || name.Split('/').Any(part => part is "." or "..") || !names.Add(name)
                    || entry.Length > MaxExpandedBytes - expanded || name.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase))
                    return false;
                expanded += entry.Length;
            }
            return HasWordContentType(archive)
                && HasXmlRoot(archive, "_rels/.rels", "Relationships", "http://schemas.openxmlformats.org/package/2006/relationships")
                && HasXmlRoot(archive, "word/document.xml", "document", "http://schemas.openxmlformats.org/wordprocessingml/2006/main",
                    "http://purl.oclc.org/ooxml/wordprocessingml/main");
        }
        catch (Exception error) when (error is InvalidDataException or XmlException or IOException or NotSupportedException) { return false; }
    }

    private static bool HasWordContentType(ZipArchive archive)
    {
        const string ns = "http://schemas.openxmlformats.org/package/2006/content-types";
        const string wordType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml";
        if (archive.GetEntry("[Content_Types].xml") is not { Length: > 0 and <= 256 * 1024 } entry) return false;
        using var stream = entry.Open();
        using var xml = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = 256 * 1024 });
        xml.MoveToContent();
        if (xml.LocalName != "Types" || xml.NamespaceURI != ns) return false;
        var found = false;
        while (xml.Read())
            if (xml.NodeType == XmlNodeType.Element && xml.LocalName == "Override" && xml.NamespaceURI == ns
                && xml.GetAttribute("PartName") == "/word/document.xml" && xml.GetAttribute("ContentType") == wordType)
                found = true;
        return found;
    }

    private static bool HasXmlRoot(ZipArchive archive, string path, string localName, params string[] namespaces)
    {
        if (archive.GetEntry(path) is not { Length: > 0 and <= 16 * 1024 * 1024 } entry) return false;
        using var stream = entry.Open();
        using var xml = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = 16 * 1024 * 1024 });
        xml.MoveToContent();
        if (xml.LocalName != localName || !namespaces.Contains(xml.NamespaceURI, StringComparer.Ordinal)) return false;
        while (xml.Read()) { }
        return true;
    }
}
