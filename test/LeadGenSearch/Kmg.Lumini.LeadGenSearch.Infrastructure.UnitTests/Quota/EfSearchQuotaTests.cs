using Kmg.Lumini.LeadGenSearch.Infrastructure.Domain;
using Kmg.Lumini.LeadGenSearch.Infrastructure.Quota;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.Quota;

// Spec LG-005, rule 9. The upsert itself waits for the integration tier; this checks only that a
// limit of 0 or less refuses before any SQL - over a context whose connection could never open.
public sealed class EfSearchQuotaTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task EfSearchQuota_LimitZeroOrLess_RefusesWithoutSql(int limit)
    {
        var options = new DbContextOptionsBuilder<LeadGenSearchWriteDbContext>()
            .UseNpgsql("Host=no-such-host.invalid;Database=none;Username=none;Password=none;Timeout=1")
            .Options;
        await using var context = new LeadGenSearchWriteDbContext(options);
        var quota = new EfSearchQuota(context);
        var cancellationToken = TestContext.Current.CancellationToken;

        (await quota.TryReserveSearchAsync(Guid.Empty, new DateOnly(2026, 10, 30), limit, cancellationToken)).ShouldBeFalse();
        (await quota.TryReserveSourceRequestAsync("google-places", new DateOnly(2026, 10, 1), limit, cancellationToken)).ShouldBeFalse();

        context.Database.GetDbConnection().State.ShouldBe(System.Data.ConnectionState.Closed);
    }
}
