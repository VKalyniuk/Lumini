using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;

namespace Kmg.Lumini.LeadGenSearch.Application.Searches;

/// <summary>
/// The configured search allowance of the caller's active organization, read without reserving
/// anything (spec LG-016, rules 1 to 6).
/// </summary>
/// <remarks>
/// <para>
/// The clock is read once, and the UTC day, the source month and both resets all come from that
/// one instant. A limit of 0 or less is disabled, not unlimited; a limit lowered below what is
/// already reserved keeps the reserved count and only clamps what remains to 0.
/// </para>
/// <para>
/// The source counter is shared by every organization, so only its coarse state leaves this
/// handler. The snapshot promises no admission: a concurrent search may reserve right after the
/// read, and a failed or cancelled read fails the query rather than answer with zero usage.
/// </para>
/// </remarks>
internal sealed class GetAllowance(
    ISearchAllowanceReader reader,
    ICallerContext callerContext,
    SearchOptions options,
    SourceZone sourceZone,
    TimeProvider clock) : IQueryHandler<GetSearchAllowanceQuery, SearchAllowanceDto>
{
    public async Task<SearchAllowanceDto> Handle(GetSearchAllowanceQuery request, CancellationToken cancellationToken)
    {
        // The same per-request context the gate resolved null from, so both mean one organization.
        var organizationId = await callerContext.ActiveOrganizationAsync(cancellationToken)
            ?? throw new ForbiddenException("The caller has no membership in this application.");

        var capturedAt = clock.GetUtcNow();
        var day = DateOnly.FromDateTime(capturedAt.UtcDateTime);
        var month = SourceMonth.Of(capturedAt, sourceZone.Zone);

        var usage = await reader.ReadAsync(organizationId, day, IBusinessSource.GooglePlaces, month, cancellationToken);

        var dailyLimit = Math.Max(0, options.DailySearchesPerOrganization);
        var sourceLimit = options.MonthlySourceRequests;

        return new SearchAllowanceDto
        {
            OrganizationId = organizationId,
            CapturedAt = capturedAt,
            DailyLimit = dailyLimit,
            DailyReserved = usage.DailyReserved,
            DailyRemaining = Math.Max(0, dailyLimit - usage.DailyReserved),
            DailyResetsAt = new DateTimeOffset(day.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
            SourceState = sourceLimit <= 0 ? SourceAllowanceState.Disabled
                : usage.SourceReserved >= sourceLimit ? SourceAllowanceState.Exhausted
                : SourceAllowanceState.Available,
            SourceResetsAt = StartOfMonth(month.AddMonths(1), sourceZone.Zone),
            MaxResults = options.MaxResults,
            MaxSourceRequests = options.MaxSourceRequests,
            Timeout = options.Timeout,
        };
    }

    /// <summary>Local midnight of <paramref name="month"/>'s first day in <paramref name="zone"/>, with the offset in force then.</summary>
    private static DateTimeOffset StartOfMonth(DateOnly month, TimeZoneInfo zone)
    {
        var local = month.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, zone.GetUtcOffset(local));
    }
}
