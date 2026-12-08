namespace Sims.Infrastructure;

internal static class CsvQueries
{
    internal static bool Same(string value, string other) =>
        string.Equals(value, other, StringComparison.OrdinalIgnoreCase);

    internal static bool Contains(string value, string query) =>
        value.Contains(query, StringComparison.OrdinalIgnoreCase);

    internal static string Normalize(string value) => value.ToUpperInvariant();

    internal static int WeekdayOrder(DayOfWeek day) => ((int)day + 6) % 7;
}
