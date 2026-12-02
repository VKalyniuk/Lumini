using System.Data.Common;
using Kmg.Lumini.LeadGenSearch.Application.Searches;
using Kmg.Lumini.LeadGenSearch.Infrastructure.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Quota;

/// <summary>
/// The usage counters in the service's own schema (spec LG-005, rule 9). Each reservation is one
/// atomic <c>INSERT ... ON CONFLICT DO UPDATE ... WHERE n &lt; limit RETURNING n</c>, run at once on
/// the write context's connection, outside the command's commit: no row back means refused.
/// </summary>
/// <remarks>
/// The statement runs on the connection itself, not through the context's retrying execution
/// strategy: a retry after a lost answer could count one reservation twice. A limit of 0 or less
/// refuses without running SQL.
/// </remarks>
internal sealed class EfSearchQuota(LeadGenSearchWriteDbContext context) : ISearchQuota
{
    private const string ReserveSearchSql =
        $"""
        INSERT INTO "{LeadGenSearchSchema.Name}"."{OrganizationDailyUsage.Table}" AS existing (organization_id, day, searches)
        VALUES (@key, @period, 1)
        ON CONFLICT (organization_id, day) DO UPDATE SET searches = existing.searches + 1
        WHERE existing.searches < @limit
        RETURNING searches
        """;

    private const string ReserveSourceRequestSql =
        $"""
        INSERT INTO "{LeadGenSearchSchema.Name}"."{SourceMonthlyUsage.Table}" AS existing (source, month, requests)
        VALUES (@key, @period, 1)
        ON CONFLICT (source, month) DO UPDATE SET requests = existing.requests + 1
        WHERE existing.requests < @limit
        RETURNING requests
        """;

    public Task<bool> TryReserveSearchAsync(
        Guid organizationId,
        DateOnly day,
        int limit,
        CancellationToken cancellationToken = default) =>
        ReserveAsync(ReserveSearchSql, organizationId, day, limit, cancellationToken);

    public Task<bool> TryReserveSourceRequestAsync(
        string source,
        DateOnly month,
        int limit,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(source);
        return ReserveAsync(ReserveSourceRequestSql, source, month, limit, cancellationToken);
    }

    private async Task<bool> ReserveAsync(
        string sql,
        object key,
        DateOnly period,
        int limit,
        CancellationToken cancellationToken)
    {
        if (limit <= 0)
        {
            return false;
        }

        await context.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await using var command = context.Database.GetDbConnection().CreateCommand();
            command.CommandText = sql;
            AddParameter(command, "key", key);
            AddParameter(command, "period", period);
            AddParameter(command, "limit", limit);

            // The insert's first row is 1, within any limit of 1 or more; an update past the
            // limit matches no row and returns none.
            return await command.ExecuteScalarAsync(cancellationToken) is not null and not DBNull;
        }
        finally
        {
            await context.Database.CloseConnectionAsync();
        }
    }

    private static void AddParameter(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
