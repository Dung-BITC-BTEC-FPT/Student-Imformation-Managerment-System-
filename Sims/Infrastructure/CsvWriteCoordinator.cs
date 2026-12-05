namespace Sims.Infrastructure;

internal sealed class CsvWriteCoordinator(string directory)
{
    internal string LockPath { get; } = Path.Combine(directory, "academic.lock");

    internal FileStream Acquire(bool readOnly = false)
    {
        var deadline = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return new FileStream(LockPath, readOnly ? FileMode.Open : FileMode.OpenOrCreate, readOnly ? FileAccess.Read : FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException error) when ((error.HResult & 0xFFFF) is 32 or 33 or 11
                && deadline.Elapsed < TimeSpan.FromSeconds(2))
            {
                Thread.Sleep(40);
            }
        }
    }
}
