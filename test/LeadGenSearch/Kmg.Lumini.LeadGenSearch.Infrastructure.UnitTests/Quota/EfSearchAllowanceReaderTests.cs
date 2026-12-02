using Kmg.Lumini.LeadGenSearch.Infrastructure.Domain;
using Kmg.Lumini.LeadGenSearch.Infrastructure.Quota;
using Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.TestDoubles;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.Quota;

// Spec LG-016, rules 2 and 7. Scripted commands check the SQL's intent; whether it runs against the
// real tables is proved separately, on a disposable PostgreSQL database.
public sealed class EfSearchAllowanceReaderTests
{
    private static readonly Guid OrganizationId = Guid.Parse("4f0c2a5e-8d7b-4c1a-9e3f-2b6d8a0c1e57");
    private static readonly DateOnly Day = new(2026, 11, 6);
    private static readonly DateOnly Month = new(2026, 11, 1);
    private const string Source = "google-places";

    [Fact]
    public async Task ReadAllowance_SuppliedKeys_UsesParameterizedReadOnlyCommands()
    {
        var connection = new ScriptedDbConnection(7, 1234);

        var usage = await EfSearchAllowanceReader.ReadCountersAsync(
            connection, OrganizationId, Day, Source, Month, TestContext.Current.CancellationToken);

        usage.DailyReserved.ShouldBe(7);
        usage.SourceReserved.ShouldBe(1234);
        connection.Commands.Count.ShouldBe(2);

        var daily = connection.Commands[0];
        daily.CommandText.ShouldBe(EfSearchAllowanceReader.ReadDailySql);
        daily.CommandText.ShouldStartWith("SELECT searches FROM");
        daily.CommandText.ShouldContain($"\"{OrganizationDailyUsage.Table}\"");
        daily.Parameters["key"].Value.ShouldBe(OrganizationId);
        daily.Parameters["period"].Value.ShouldBe(Day);

        var source = connection.Commands[1];
        source.CommandText.ShouldBe(EfSearchAllowanceReader.ReadSourceSql);
        source.CommandText.ShouldStartWith("SELECT requests FROM");
        source.CommandText.ShouldContain($"\"{SourceMonthlyUsage.Table}\"");
        source.Parameters["key"].Value.ShouldBe(Source);
        source.Parameters["period"].Value.ShouldBe(Month);

        foreach (var command in connection.Commands)
        {
            command.Parameters.Count.ShouldBe(2);
            command.ScalarExecutions.ShouldBe(1);
            command.NonQueryExecutions.ShouldBe(0);
            command.Disposed.ShouldBeTrue();
            command.CommandText.ShouldNotContain(OrganizationId.ToString());
            command.CommandText.ShouldNotContain(Source);
            foreach (var verb in new[] { "INSERT", "UPDATE", "DELETE", "FOR UPDATE", "LOCK" })
            {
                command.CommandText.ShouldNotContain(verb, Case.Insensitive);
            }
        }
    }

    [Fact]
    public async Task ReadAllowance_MissingRowsOrCancellation_ReturnsZeroOrPropagatesCancellation()
    {
        // No row comes back as null, a NULL column as DBNull: both read as 0.
        var missing = new ScriptedDbConnection(null, DBNull.Value);
        var usage = await EfSearchAllowanceReader.ReadCountersAsync(
            missing, OrganizationId, Day, Source, Month, TestContext.Current.CancellationToken);
        usage.DailyReserved.ShouldBe(0);
        usage.SourceReserved.ShouldBe(0);

        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        // A cancelled read stops at the first command and reports no counts.
        var scripted = new ScriptedDbConnection(7, 1234);
        await Should.ThrowAsync<OperationCanceledException>(() => EfSearchAllowanceReader.ReadCountersAsync(
            scripted, OrganizationId, Day, Source, Month, cancellation.Token));
        scripted.Commands.Count.ShouldBe(1);
        scripted.Commands[0].ScalarExecutions.ShouldBe(0);
        scripted.Commands[0].Disposed.ShouldBeTrue();

        // Through the context: the cancellation reaches the open, and the connection stays closed.
        var options = new DbContextOptionsBuilder<LeadGenSearchWriteDbContext>()
            .UseNpgsql("Host=no-such-host.invalid;Database=none;Username=none;Password=none;Timeout=1")
            .Options;
        await using var context = new LeadGenSearchWriteDbContext(options);
        var reader = new EfSearchAllowanceReader(context);

        await Should.ThrowAsync<OperationCanceledException>(() =>
            reader.ReadAsync(OrganizationId, Day, Source, Month, cancellation.Token));
        context.Database.GetDbConnection().State.ShouldBe(System.Data.ConnectionState.Closed);
    }
}
