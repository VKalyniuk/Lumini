namespace Kmg.Lumini.LeadGenSearch.Application.Searches;

/// <summary>The zone of <see cref="SourceMonth"/>, resolved once at startup.</summary>
public sealed record SourceZone(TimeZoneInfo Zone)
{
    /// <summary>Finds <see cref="SourceMonth.ZoneId"/> in the host's zone data.</summary>
    /// <exception cref="InvalidOperationException">
    /// The host has no data for the zone. The service refuses to start rather than count the month
    /// in UTC, which would reset the allowance hours away from the source's own reset.
    /// </exception>
    public static SourceZone Resolve()
    {
        try
        {
            return new SourceZone(TimeZoneInfo.FindSystemTimeZoneById(SourceMonth.ZoneId));
        }
        catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            throw new InvalidOperationException(
                $"The time zone '{SourceMonth.ZoneId}' is not available on this host; the monthly source allowance cannot be counted without it.",
                exception);
        }
    }
}
