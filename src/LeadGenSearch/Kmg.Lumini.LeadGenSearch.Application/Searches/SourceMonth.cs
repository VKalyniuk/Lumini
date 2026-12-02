namespace Kmg.Lumini.LeadGenSearch.Application.Searches;

/// <summary>
/// The month a source request counts in (spec LG-005, rule 8): the calendar month in the
/// source's zone, where its free usage resets, keyed by its first day.
/// </summary>
public static class SourceMonth
{
    /// <summary>Google's free usage resets at midnight Pacific time on the first of the month.</summary>
    public const string ZoneId = "America/Los_Angeles";

    /// <summary>The first day of the month that <paramref name="utcNow"/> falls in, in <paramref name="zone"/>.</summary>
    public static DateOnly Of(DateTimeOffset utcNow, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(utcNow, zone);
        return new DateOnly(local.Year, local.Month, 1);
    }
}
