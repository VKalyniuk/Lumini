using System.Data.Common;
using System.Globalization;
using Kmg.Lumini.LeadGenSearch.Application.Searches;
using Kmg.Lumini.LeadGenSearch.Infrastructure.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Quota;

/// <summary>
/// Reads the counters <see cref="EfSearchQuota"/> writes, without reserving anything (spec LG-016,
/// rule 2): two parameterized <c>SELECT</c>s, one after the other, on the write context's primary
/// connection. A counter with no row reads 0.
/// </summary>
/// <remarks>
/// The scoped context is not safe for concurrent commands, so the reads are sequential. No
/// transaction is started and nothing is tracked or saved; two reads need not agree on one
/// instant, and a reservation in between makes the snapshot stale, never wrong about a key.
/// </remarks>
internal sealed class EfSearchAllowanceReader(LeadGenSearchWriteDbContext context) : ISearchAllowanceReader
{
    internal const string ReadDailySql =
        $"""
        SELECT searches FROM "{LeadGenSearchSchema.Name}"."{OrganizationDailyUsage.Table}"
        WHERE organization_id = @key AND day = @period
        """;

    internal const string ReadSourceSql =
        $"""
        SELECT requests FROM "{LeadGenSearchSchema.Name}"."{SourceMonthlyUsage.Table}"
        WHERE source = @key AND month = @period
        """;

    public async Task<SearchAllowanceUsage> ReadAsync(
        Guid organizationId,
        DateOnly day,
        string source,
        DateOnly month,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(source);

        await context.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            return await ReadCountersAsync(
                context.Database.GetDbConnection(), organizationId, day, source, month, cancellationToken);
        }
        finally
        {
            await context.Database.CloseConnectionAsync();
        }
    }

    /// <summary>The two reads over an open connection; separate so the commands can be checked without a database.</summary>
    internal static async Task<SearchAllowanceUsage> ReadCountersAsync(
        DbConnection connection,
        Guid organizationId,
        DateOnly day,
        string source,
        DateOnly month,
        CancellationToken cancellationToken)
    {
        var dailyReserved = await ReadCountAsync(connection, ReadDailySql, organizationId, day, cancellationToken);
        var sourceReserved = await ReadCountAsync(connection, ReadSourceSql, source, month, cancellationToken);
        return new SearchAllowanceUsage(dailyReserved, sourceReserved);
    }

    private static async Task<int> ReadCountAsync(
        DbConnection connection,
        string sql,
        object key,
        DateOnly period,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        AddParameter(command, "key", key);
        AddParameter(command, "period", period);

        return await command.ExecuteScalarAsync(cancellationToken) is { } value and not DBNull
            ? Convert.ToInt32(value, CultureInfo.InvariantCulture)
            : 0;
    }

    private static void AddParameter(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
