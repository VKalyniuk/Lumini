using Kmg.Lumini.LeadGenSearch.Application.Searches;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests.Searches;

public class SourceMonthTests
{
    private static readonly TimeZoneInfo Pacific = SourceZone.Resolve().Zone;

    private static DateTimeOffset Utc(int year, int month, int day, int hour, int minute = 0) =>
        new(year, month, day, hour, minute, 0, TimeSpan.Zero);

    [Fact]
    public void SourceMonth_Of_UtcEarlyFirstOfMonth_IsThePreviousPacificMonth()
    {
        // 05:00 UTC on 1 November is 22:00 on 31 October in Pacific daylight time.
        SourceMonth.Of(Utc(2026, 11, 1, 5), Pacific).ShouldBe(new DateOnly(2026, 10, 1));
    }

    [Fact]
    public void SourceMonth_Of_PacificMidnight_IsTheNewMonth()
    {
        // 07:00 UTC on 1 July is midnight in Pacific daylight time (UTC-7).
        SourceMonth.Of(Utc(2026, 7, 1, 6, 59), Pacific).ShouldBe(new DateOnly(2026, 6, 1));
        SourceMonth.Of(Utc(2026, 7, 1, 7), Pacific).ShouldBe(new DateOnly(2026, 7, 1));
    }

    [Fact]
    public void SourceMonth_Of_DuringPst_UsesEightHourOffset()
    {
        // In winter the zone is Pacific standard time (UTC-8): February starts at 08:00 UTC.
        SourceMonth.Of(Utc(2026, 2, 1, 7, 59), Pacific).ShouldBe(new DateOnly(2026, 1, 1));
        SourceMonth.Of(Utc(2026, 2, 1, 8), Pacific).ShouldBe(new DateOnly(2026, 2, 1));
    }
}
