using Microsoft.Extensions.Caching.Memory;
using Sims.Academics;

namespace Sims.Infrastructure;

public sealed class ImportPreviews : IDisposable
{
    private readonly MemoryCache cache = new(new MemoryCacheOptions { SizeLimit = 10 });
    private readonly object sync = new();

    public void Set<T>(string owner, ImportBatch<T> batch)
    {
        lock (sync)
            cache.Set((owner, typeof(T)), batch, Options());
    }

    public ImportBatch<T>? Get<T>(string owner, Guid id, bool consume)
    {
        lock (sync)
        {
            var key = (owner, typeof(T));
            if (!cache.TryGetValue(key, out ImportBatch<T>? batch) || batch?.Id != id)
                return null;
            if (consume)
                cache.Remove(key);
            return batch;
        }
    }

    private static MemoryCacheEntryOptions Options() => new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10),
        Size = 1
    };

    public void Dispose() => cache.Dispose();
}
