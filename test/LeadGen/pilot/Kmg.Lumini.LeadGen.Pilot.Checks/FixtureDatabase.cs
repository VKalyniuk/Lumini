using Npgsql;
using NpgsqlTypes;

namespace Kmg.Lumini.LeadGen.Pilot.Checks;

/// <summary>What the inspection of the run's LeadGenSearch schema counted; counts and flags only.</summary>
/// <param name="Tables">The schema's base tables.</param>
/// <param name="ColumnsScanned">The textual, JSON, XML, array and binary columns searched for sentinels.</param>
/// <param name="SentinelOccurrences">The rows of any scanned column that hold any sentinel; must be 0.</param>
/// <param name="SearchRows">Rows of the Search; must be 1.</param>
/// <param name="QueryAndLocationStored">The Search row holds the query and location as entered.</param>
/// <param name="ResultRows">Result rows of the Search.</param>
/// <param name="ResultReferencesMatch">Those rows are exactly the live answer's ranks and place ids.</param>
/// <param name="BusinessIdentityRows">Business identities of the saved place id; must be 1.</param>
/// <param name="LeadRows">Rows of the Lead; must be 1.</param>
/// <param name="LeadReferencesMatch">The Lead row names that business identity and the Search.</param>
/// <param name="NoteStored">The Lead row holds the note as entered.</param>
internal sealed record FixtureInspection(
    long Tables,
    long ColumnsScanned,
    long SentinelOccurrences,
    long SearchRows,
    bool QueryAndLocationStored,
    long ResultRows,
    bool ResultReferencesMatch,
    long BusinessIdentityRows,
    long LeadRows,
    bool LeadReferencesMatch,
    bool NoteStored);

/// <summary>
/// What a refused mutation must leave unchanged (spec LG-037, R3). The fingerprint is compared
/// between two captures only and never reaches a report.
/// </summary>
/// <param name="Searches">Rows of the Search table.</param>
/// <param name="SearchResults">Rows of the Search result table.</param>
/// <param name="BusinessIdentities">Rows of the business identity table.</param>
/// <param name="Leads">Rows of the Lead table.</param>
/// <param name="ReservedSearches">Searches reserved against every organization's daily quota.</param>
/// <param name="SourceRequests">Requests reserved against every source's monthly allowance: the source calls.</param>
/// <param name="LeadFingerprint">A digest of the watched Lead's whole row; empty when the row is gone.</param>
internal sealed record SideEffectCounters(
    long Searches,
    long SearchResults,
    long BusinessIdentities,
    long Leads,
    long ReservedSearches,
    long SourceRequests,
    string LeadFingerprint);

/// <summary>The quota counters a quota case compares before and after its requests (spec LG-038); counts only.</summary>
/// <param name="DailyReserved">Searches reserved against the organization's daily allowance, over all its days.</param>
/// <param name="DailyPeriods">The days the organization has a daily usage row for.</param>
/// <param name="SourceRequests">Requests reserved against every source's monthly allowance.</param>
/// <param name="Searches">The organization's stored Searches.</param>
/// <param name="SourcePeriods">The source and month pairs with a monthly usage row.</param>
internal sealed record QuotaCounters(long DailyReserved, long DailyPeriods, long SourceRequests, long Searches, long SourcePeriods);

/// <summary>One stored Search of a budgets case (spec LG-040, R2): its stored status, reason and counts; no content.</summary>
internal sealed record StoredRun(int Status, int Reason, int SourceRequests, long Results, long DistinctPlaces);

/// <summary>The period keys the quota stored (spec LG-038, R4); compared, never reported.</summary>
/// <param name="Days">The days of one organization's daily usage rows.</param>
/// <param name="Months">The months of the source monthly usage rows.</param>
internal sealed record QuotaPeriodKeys(IReadOnlyList<DateOnly> Days, IReadOnlyList<DateOnly> Months);

/// <summary>
/// The rows one organization of the cleanup suite owns, by the exact ids the suite seeded (spec
/// LG-039, R3). The fingerprint is compared between two captures only and never reaches a report.
/// </summary>
/// <param name="Searches">The seeded Searches still stored in the organization.</param>
/// <param name="SearchResults">The result rows of those Searches.</param>
/// <param name="Leads">The seeded Leads still stored in the organization.</param>
/// <param name="Fingerprint">A digest of those Search, result and Lead rows as stored.</param>
internal sealed record OwnedRows(long Searches, long SearchResults, long Leads, string Fingerprint)
{
    /// <summary>Every owned row still stored; 0 once the organization's cleanup completed.</summary>
    public long Remaining => Searches + SearchResults + Leads;
}

/// <summary>One organization's daily usage rows (spec LG-039, R3); counts only.</summary>
/// <param name="Days">The days the organization has a daily usage row for.</param>
/// <param name="Searches">The searches those rows reserved.</param>
/// <param name="ContentColumns">The daily usage table's text, JSON, XML, array and binary columns; must be 0.</param>
internal sealed record DailyUsageRows(long Days, long Searches, long ContentColumns);

/// <summary>What the retention suite wrote through the BFF and expects to find stored.</summary>
internal sealed record ExpectedWrites(
    Guid SearchId,
    string Query,
    string Location,
    IReadOnlyList<(int Rank, string PlaceId)> Results,
    Guid LeadId,
    string LeadPlaceId,
    string Note);

/// <summary>
/// The read-only inspection of the run's own LeadGenSearch schema (spec LG-036, R2). The tables and
/// columns come from the catalog, never from a list kept here, so a table or column added later is
/// searched too; every identifier is quoted, every value a parameter. Nothing is written, and no
/// row, value or column name leaves this class, only counts.
/// </summary>
internal static class FixtureDatabase
{
    public const string Schema = "leadgensearch";

    // Every column whose content can hold text: character, JSON, XML, arrays and binary payloads.
    private const string CatalogSql = """
        SELECT c.table_name, c.column_name, c.data_type
        FROM information_schema.columns c
        JOIN information_schema.tables t
          ON t.table_schema = c.table_schema AND t.table_name = c.table_name
        WHERE c.table_schema = @schema
          AND t.table_type = 'BASE TABLE'
          AND c.data_type IN ('text', 'character varying', 'character', 'json', 'jsonb', 'xml', 'ARRAY', 'bytea')
        ORDER BY c.table_name, c.ordinal_position
        """;

    private const string TablesSql = """
        SELECT count(*)
        FROM information_schema.tables
        WHERE table_schema = @schema AND table_type = 'BASE TABLE'
        """;

    public static async Task<FixtureInspection> InspectAsync(
        string connectionString,
        IReadOnlyList<string> sentinels,
        ExpectedWrites expected,
        CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, cancellationToken);
        await using (var readOnly = new NpgsqlCommand("SET TRANSACTION READ ONLY", connection, transaction))
        {
            await readOnly.ExecuteNonQueryAsync(cancellationToken);
        }

        var tables = await ScalarAsync(connection, transaction, TablesSql, cancellationToken, ("schema", Schema));

        var columns = new List<(string Table, string Column, string Type)>();
        await using (var catalog = Command(connection, transaction, CatalogSql, ("schema", Schema)))
        await using (var reader = await catalog.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                columns.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2)));
            }
        }

        var lowered = sentinels.Select(sentinel => sentinel.ToLowerInvariant()).ToArray();
        long occurrences = 0;
        foreach (var (table, column, type) in columns)
        {
            var text = type == "bytea" ? $"encode({Quote(column)}, 'escape')" : $"{Quote(column)}::text";
            var sql = $"""
                SELECT count(*) FROM {Quote(Schema)}.{Quote(table)}
                WHERE EXISTS (SELECT 1 FROM unnest(@sentinels) AS s(v) WHERE strpos(lower({text}), s.v) > 0)
                """;
            await using var scan = Command(connection, transaction, sql);
            scan.Parameters.Add(new NpgsqlParameter("sentinels", NpgsqlDbType.Array | NpgsqlDbType.Text) { Value = lowered });
            occurrences += Convert.ToInt64(await scan.ExecuteScalarAsync(cancellationToken));
        }

        var searchRows = await ScalarAsync(connection, transaction,
            $"SELECT count(*) FROM {Table("searches")} WHERE id = @id", cancellationToken, ("id", expected.SearchId));
        var queryAndLocation = await ScalarAsync(connection, transaction,
            $"SELECT count(*) FROM {Table("searches")} WHERE id = @id AND query = @query AND location = @location",
            cancellationToken, ("id", expected.SearchId), ("query", expected.Query), ("location", expected.Location));

        var results = new List<(int Rank, string PlaceId)>();
        await using (var command = Command(connection, transaction,
            $"SELECT rank, source_place_id FROM {Table("search_results")} WHERE search_id = @id ORDER BY rank", ("id", expected.SearchId)))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add((reader.GetInt32(0), reader.GetString(1)));
            }
        }

        var identities = await ScalarAsync(connection, transaction,
            $"SELECT count(*) FROM {Table("business_identities")} WHERE source_place_id = @place", cancellationToken, ("place", expected.LeadPlaceId));
        var leadRows = await ScalarAsync(connection, transaction,
            $"SELECT count(*) FROM {Table("leads")} WHERE id = @id", cancellationToken, ("id", expected.LeadId));
        var leadReferences = await ScalarAsync(connection, transaction,
            $"""
            SELECT count(*) FROM {Table("leads")} l
            JOIN {Table("business_identities")} b ON b.id = l.business_id
            WHERE l.id = @id AND l.source_search_id = @search AND b.source_place_id = @place
            """,
            cancellationToken, ("id", expected.LeadId), ("search", expected.SearchId), ("place", expected.LeadPlaceId));
        var note = await ScalarAsync(connection, transaction,
            $"SELECT count(*) FROM {Table("leads")} WHERE id = @id AND note = @note", cancellationToken, ("id", expected.LeadId), ("note", expected.Note));

        await transaction.RollbackAsync(cancellationToken);

        return new FixtureInspection(
            tables,
            columns.Count,
            occurrences,
            searchRows,
            queryAndLocation == 1,
            results.Count,
            results.SequenceEqual(expected.Results),
            identities,
            leadRows,
            leadReferences == 1,
            note == 1);
    }

    /// <summary>
    /// How many of <paramref name="seeds"/> the run's schema holds as stored: a Search row and a Lead
    /// row with their ids, both in the seed's organization (spec LG-037, R1).
    /// </summary>
    public static async Task<long> StoredSeedsAsync(
        string connectionString,
        IReadOnlyList<(Guid SearchId, Guid LeadId, Guid OrganizationId)> seeds,
        CancellationToken cancellationToken)
    {
        await using var connection = await ReadOnlyAsync(connectionString, cancellationToken);
        var transaction = connection.Transaction;

        long stored = 0;
        foreach (var (searchId, leadId, organizationId) in seeds)
        {
            var search = await ScalarAsync(connection.Connection, transaction,
                $"SELECT count(*) FROM {Table("searches")} WHERE id = @id AND organization_id = @organization",
                cancellationToken, ("id", searchId), ("organization", organizationId));
            var lead = await ScalarAsync(connection.Connection, transaction,
                $"SELECT count(*) FROM {Table("leads")} WHERE id = @id AND organization_id = @organization",
                cancellationToken, ("id", leadId), ("organization", organizationId));
            stored += search == 1 && lead == 1 ? 1 : 0;
        }

        await transaction.RollbackAsync(cancellationToken);
        return stored;
    }

    /// <summary>
    /// The counters a refused mutation must leave as they were (spec LG-037, R3): the rows of every
    /// Search, result, business identity and Lead table, the searches reserved against organization
    /// quotas and the requests reserved against sources, and whether <paramref name="leadId"/>'s row
    /// still exists unchanged. The row's fingerprint is compared, never returned.
    /// </summary>
    public static async Task<SideEffectCounters> CountersAsync(
        string connectionString,
        Guid leadId,
        CancellationToken cancellationToken)
    {
        await using var connection = await ReadOnlyAsync(connectionString, cancellationToken);
        var transaction = connection.Transaction;
        var open = connection.Connection;

        var counters = new SideEffectCounters(
            await ScalarAsync(open, transaction, $"SELECT count(*) FROM {Table("searches")}", cancellationToken),
            await ScalarAsync(open, transaction, $"SELECT count(*) FROM {Table("search_results")}", cancellationToken),
            await ScalarAsync(open, transaction, $"SELECT count(*) FROM {Table("business_identities")}", cancellationToken),
            await ScalarAsync(open, transaction, $"SELECT count(*) FROM {Table("leads")}", cancellationToken),
            await ScalarAsync(open, transaction, $"SELECT coalesce(sum(searches), 0) FROM {Table("organization_daily_usage")}", cancellationToken),
            await ScalarAsync(open, transaction, $"SELECT coalesce(sum(requests), 0) FROM {Table("source_monthly_usage")}", cancellationToken),
            string.Empty);

        await using (var command = Command(open, transaction,
            $"SELECT md5(row_to_json(l)::text) FROM {Table("leads")} l WHERE l.id = @id", ("id", leadId)))
        {
            counters = counters with { LeadFingerprint = await command.ExecuteScalarAsync(cancellationToken) as string ?? string.Empty };
        }

        await transaction.RollbackAsync(cancellationToken);
        return counters;
    }

    /// <summary>
    /// The quota counters of one organization and of the source (spec LG-038, R1 to R3): the
    /// searches reserved against the organization's daily allowance over every day it has a row
    /// for, how many days that is, the requests reserved against every source's monthly allowance,
    /// the organization's stored Searches, and how many source and month rows there are.
    /// </summary>
    public static async Task<QuotaCounters> QuotaCountersAsync(
        string connectionString,
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        await using var connection = await ReadOnlyAsync(connectionString, cancellationToken);
        var transaction = connection.Transaction;
        var open = connection.Connection;

        var counters = new QuotaCounters(
            await ScalarAsync(open, transaction,
                $"SELECT coalesce(sum(searches), 0) FROM {Table("organization_daily_usage")} WHERE organization_id = @organization",
                cancellationToken, ("organization", organizationId)),
            await ScalarAsync(open, transaction,
                $"SELECT count(*) FROM {Table("organization_daily_usage")} WHERE organization_id = @organization",
                cancellationToken, ("organization", organizationId)),
            await ScalarAsync(open, transaction, $"SELECT coalesce(sum(requests), 0) FROM {Table("source_monthly_usage")}", cancellationToken),
            await ScalarAsync(open, transaction,
                $"SELECT count(*) FROM {Table("searches")} WHERE organization_id = @organization",
                cancellationToken, ("organization", organizationId)),
            await ScalarAsync(open, transaction, $"SELECT count(*) FROM {Table("source_monthly_usage")}", cancellationToken));

        await transaction.RollbackAsync(cancellationToken);
        return counters;
    }

    /// <summary>
    /// How many of <paramref name="searchIds"/> are stored as Searches of <paramref name="organizationId"/>
    /// with the stored status <paramref name="status"/> (spec LG-038, R1 and R3).
    /// </summary>
    public static async Task<long> StoredSearchesAsync(
        string connectionString,
        Guid organizationId,
        IReadOnlyList<Guid> searchIds,
        int status,
        CancellationToken cancellationToken)
    {
        await using var connection = await ReadOnlyAsync(connectionString, cancellationToken);
        var transaction = connection.Transaction;

        var stored = await ScalarAsync(connection.Connection, transaction,
            $"SELECT count(*) FROM {Table("searches")} WHERE id = ANY(@ids) AND organization_id = @organization AND status = @status",
            cancellationToken, ("ids", searchIds.ToArray()), ("organization", organizationId), ("status", status));

        await transaction.RollbackAsync(cancellationToken);
        return stored;
    }

    /// <summary>
    /// The Searches of <paramref name="organizationId"/> whose query carries <paramref name="callId"/>,
    /// as the budgets suite's synthetic queries do (spec LG-040, R2): each with its stored status,
    /// reason and source request count, its result rows and their distinct place ids. A query is
    /// matched, never read back.
    /// </summary>
    public static async Task<IReadOnlyList<StoredRun>> StoredRunsAsync(
        string connectionString,
        Guid organizationId,
        Guid callId,
        CancellationToken cancellationToken)
    {
        await using var connection = await ReadOnlyAsync(connectionString, cancellationToken);
        var transaction = connection.Transaction;

        await using var command = Command(connection.Connection, transaction,
            $"""
            SELECT s.status, s.incomplete_reason, s.provider_request_count,
                   (SELECT count(*) FROM {Table("search_results")} r WHERE r.search_id = s.id),
                   (SELECT count(DISTINCT r.source_place_id) FROM {Table("search_results")} r WHERE r.search_id = s.id)
            FROM {Table("searches")} s
            WHERE s.organization_id = @organization AND strpos(s.query, @marker) > 0
            """,
            ("organization", organizationId), ("marker", callId.ToString("N")));

        var runs = new List<StoredRun>();
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                runs.Add(new StoredRun(
                    reader.GetInt32(0),
                    reader.GetInt32(1),
                    reader.GetInt32(2),
                    reader.GetInt64(3),
                    reader.GetInt64(4)));
            }
        }

        await transaction.RollbackAsync(cancellationToken);
        return runs;
    }

    /// <summary>
    /// The period keys the quota stored (spec LG-038, R4): the days of <paramref name="organizationId"/>'s
    /// daily usage rows and the months of every source's monthly usage rows, each in ascending order.
    /// </summary>
    public static async Task<QuotaPeriodKeys> QuotaPeriodKeysAsync(
        string connectionString,
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        await using var connection = await ReadOnlyAsync(connectionString, cancellationToken);
        var transaction = connection.Transaction;
        var open = connection.Connection;

        var keys = new QuotaPeriodKeys(
            await DatesAsync(open, transaction,
                $"SELECT day FROM {Table("organization_daily_usage")} WHERE organization_id = @organization ORDER BY day",
                cancellationToken, ("organization", organizationId)),
            await DatesAsync(open, transaction,
                $"SELECT month FROM {Table("source_monthly_usage")} ORDER BY month",
                cancellationToken));

        await transaction.RollbackAsync(cancellationToken);
        return keys;
    }

    /// <summary>
    /// The rows of <paramref name="searchIds"/> and <paramref name="leadIds"/> stored in
    /// <paramref name="organizationId"/> (spec LG-039, R2 and R3): exact ids, never a whole table.
    /// </summary>
    public static async Task<OwnedRows> OwnedRowsAsync(
        string connectionString,
        Guid organizationId,
        IReadOnlyList<Guid> searchIds,
        IReadOnlyList<Guid> leadIds,
        CancellationToken cancellationToken)
    {
        await using var connection = await ReadOnlyAsync(connectionString, cancellationToken);
        var transaction = connection.Transaction;
        var open = connection.Connection;
        var searches = searchIds.ToArray();
        var leads = leadIds.ToArray();

        var rows = new OwnedRows(
            await ScalarAsync(open, transaction,
                $"SELECT count(*) FROM {Table("searches")} WHERE id = ANY(@searches) AND organization_id = @organization",
                cancellationToken, ("searches", searches), ("organization", organizationId)),
            await ScalarAsync(open, transaction,
                $"SELECT count(*) FROM {Table("search_results")} WHERE search_id = ANY(@searches)",
                cancellationToken, ("searches", searches)),
            await ScalarAsync(open, transaction,
                $"SELECT count(*) FROM {Table("leads")} WHERE id = ANY(@leads) AND organization_id = @organization",
                cancellationToken, ("leads", leads), ("organization", organizationId)),
            string.Empty);

        var fingerprintSql = $"""
            SELECT md5(
                coalesce((SELECT string_agg(row_to_json(s)::text, '|' ORDER BY s.id) FROM {Table("searches")} s WHERE s.id = ANY(@searches)), '')
                || '#' || coalesce((SELECT string_agg(row_to_json(r)::text, '|' ORDER BY r.search_id, r.rank) FROM {Table("search_results")} r WHERE r.search_id = ANY(@searches)), '')
                || '#' || coalesce((SELECT string_agg(row_to_json(l)::text, '|' ORDER BY l.id) FROM {Table("leads")} l WHERE l.id = ANY(@leads)), ''))
            """;
        await using (var command = Command(open, transaction, fingerprintSql, ("searches", searches), ("leads", leads)))
        {
            rows = rows with { Fingerprint = await command.ExecuteScalarAsync(cancellationToken) as string ?? string.Empty };
        }

        await transaction.RollbackAsync(cancellationToken);
        return rows;
    }

    /// <summary>
    /// The distinct business identities <paramref name="leadIds"/> reference (spec LG-039, R1);
    /// compared, never reported.
    /// </summary>
    public static async Task<IReadOnlyList<Guid>> LeadIdentitiesAsync(
        string connectionString,
        IReadOnlyList<Guid> leadIds,
        CancellationToken cancellationToken)
    {
        await using var connection = await ReadOnlyAsync(connectionString, cancellationToken);
        var transaction = connection.Transaction;

        var identities = new List<Guid>();
        await using (var command = Command(connection.Connection, transaction,
            $"SELECT DISTINCT business_id FROM {Table("leads")} WHERE id = ANY(@leads) ORDER BY business_id", ("leads", leadIds.ToArray())))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                identities.Add(await reader.GetFieldValueAsync<Guid>(0, cancellationToken));
            }
        }

        await transaction.RollbackAsync(cancellationToken);
        return identities;
    }

    /// <summary>How many of <paramref name="identityIds"/> are stored as business identities (spec LG-039, R3).</summary>
    public static async Task<long> StoredIdentitiesAsync(
        string connectionString,
        IReadOnlyList<Guid> identityIds,
        CancellationToken cancellationToken)
    {
        await using var connection = await ReadOnlyAsync(connectionString, cancellationToken);
        var transaction = connection.Transaction;

        var stored = await ScalarAsync(connection.Connection, transaction,
            $"SELECT count(*) FROM {Table("business_identities")} WHERE id = ANY(@identities)",
            cancellationToken, ("identities", identityIds.ToArray()));

        await transaction.RollbackAsync(cancellationToken);
        return stored;
    }

    /// <summary>
    /// <paramref name="organizationId"/>'s daily usage rows and the content columns of their table,
    /// listed from the catalog (spec LG-039, R3).
    /// </summary>
    public static async Task<DailyUsageRows> DailyUsageAsync(
        string connectionString,
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        await using var connection = await ReadOnlyAsync(connectionString, cancellationToken);
        var transaction = connection.Transaction;
        var open = connection.Connection;

        var usage = new DailyUsageRows(
            await ScalarAsync(open, transaction,
                $"SELECT count(*) FROM {Table("organization_daily_usage")} WHERE organization_id = @organization",
                cancellationToken, ("organization", organizationId)),
            await ScalarAsync(open, transaction,
                $"SELECT coalesce(sum(searches), 0) FROM {Table("organization_daily_usage")} WHERE organization_id = @organization",
                cancellationToken, ("organization", organizationId)),
            await ScalarAsync(open, transaction,
                """
                SELECT count(*) FROM information_schema.columns
                WHERE table_schema = @schema AND table_name = 'organization_daily_usage'
                  AND data_type IN ('text', 'character varying', 'character', 'json', 'jsonb', 'xml', 'ARRAY', 'bytea')
                """,
                cancellationToken, ("schema", Schema)));

        await transaction.RollbackAsync(cancellationToken);
        return usage;
    }

    /// <summary>A connection to the run's database inside one read-only, repeatable-read transaction.</summary>
    private static async Task<ReadOnlyConnection> ReadOnlyAsync(string connectionString, CancellationToken cancellationToken)
    {
        var connection = new NpgsqlConnection(connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, cancellationToken);
            await using (var readOnly = new NpgsqlCommand("SET TRANSACTION READ ONLY", connection, transaction))
            {
                await readOnly.ExecuteNonQueryAsync(cancellationToken);
            }

            return new ReadOnlyConnection(connection, transaction);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    /// <summary>An open connection and its read-only transaction, disposed together.</summary>
    private sealed record ReadOnlyConnection(NpgsqlConnection Connection, NpgsqlTransaction Transaction) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await Transaction.DisposeAsync();
            await Connection.DisposeAsync();
        }
    }

    /// <summary>A PostgreSQL quoted identifier: in double quotes, each double quote doubled.</summary>
    private static string Quote(string identifier) => "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";

    private static string Table(string name) => $"{Quote(Schema)}.{Quote(name)}";

    private static NpgsqlCommand Command(NpgsqlConnection connection, NpgsqlTransaction transaction, string sql, params (string Name, object Value)[] parameters)
    {
        var command = new NpgsqlCommand(sql, connection, transaction);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return command;
    }

    private static async Task<long> ScalarAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        await using var command = Command(connection, transaction, sql, parameters);
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
    }

    private static async Task<IReadOnlyList<DateOnly>> DatesAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        await using var command = Command(connection, transaction, sql, parameters);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var dates = new List<DateOnly>();
        while (await reader.ReadAsync(cancellationToken))
        {
            dates.Add(await reader.GetFieldValueAsync<DateOnly>(0, cancellationToken));
        }

        return dates;
    }
}
