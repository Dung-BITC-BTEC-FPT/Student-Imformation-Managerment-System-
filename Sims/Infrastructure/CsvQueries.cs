using Sims.Academics;

namespace Sims.Infrastructure;

internal static class CsvQueries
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

    internal static bool Same(string value, string other) =>
        string.Equals(value, other, StringComparison.OrdinalIgnoreCase);

    internal static bool Contains(string value, string query) =>
        value.Contains(query, StringComparison.OrdinalIgnoreCase);

    internal static string Normalize(string value) => value.ToUpperInvariant();

    internal static int WeekdayOrder(DayOfWeek day) => ((int)day + 6) % 7;
}
