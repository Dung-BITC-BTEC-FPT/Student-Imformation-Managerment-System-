using System.Text.Json;
using Sims.Academics;

namespace Sims.Infrastructure;

internal sealed class CsvGradeLedger(CsvAssessmentTables tables)
{
    private sealed record PendingGrade(Grade Grade, GradeChange History);

    // Call under the academic write lock so the current score and its audit trail share one commit.
    internal void Save(Grade grade, GradeChange history)
    {
        var temporary = tables.GradeJournal + ".tmp";
        using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, new PendingGrade(grade, history));
            stream.Flush(flushToDisk: true);
        }
        File.Move(temporary, tables.GradeJournal);
        Recover();
    }

    internal void Recover()
    {
        if (!File.Exists(tables.GradeJournal)) return;
        PendingGrade operation;
        using (var stream = File.OpenRead(tables.GradeJournal))
            operation = JsonSerializer.Deserialize<PendingGrade>(stream) ?? throw new InvalidDataException("Invalid pending grade operation.");
        if (!tables.History.Read().Any(item => item.Id == operation.History.Id))
            tables.History.Replace(tables.History.Read().Append(operation.History));
        tables.Grades.Replace(tables.Grades.Read().Where(item => item.Id != operation.Grade.Id).Append(operation.Grade));
        File.Delete(tables.GradeJournal);
    }
}
