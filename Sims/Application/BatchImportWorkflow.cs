using Sims.Academics;

namespace Sims.Application;

public sealed class BatchImportWorkflow(ImportPreviews previews)
{
    public ImportBatch<T> Preview<TInput, T>(string owner, ImportBatch<TInput> parsed,
        Func<TInput, T> convert, Func<ImportBatch<T>, bool, ImportBatch<T>> process)
    {
        var entries = parsed.Rows.Select(row => new ImportRow<T>(row.Line, convert(row.Value))).ToArray();
        var batch = process(new(parsed.Id, parsed.Total, entries, parsed.Issues), false);
        previews.Set(owner, batch);
        return batch;
    }

    public ImportBatch<T>? Confirm<T>(string owner, Guid batchId, Func<ImportBatch<T>, bool, ImportBatch<T>> process)
    {
        var batch = previews.Get<T>(owner, batchId, consume: true);
        return batch is null ? null : process(batch, true);
    }
}
