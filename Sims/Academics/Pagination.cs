namespace Sims.Academics;

internal static class Pagination
{
    private const int PageSize = 25;

    internal static Page<T> Paginate<T>(IEnumerable<T> results, int page)
    {
        page = Math.Clamp(page, 1, int.MaxValue / PageSize);
        var rows = results.Skip((page - 1) * PageSize).Take(PageSize + 1).ToList();
        var hasNext = rows.Count > PageSize;
        if (hasNext)
            rows.RemoveAt(PageSize);
        return new(rows, page, hasNext);
    }
}
