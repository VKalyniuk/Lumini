using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using Kmg.Lumini.LeadGenSearch.Domain.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.LeadGenSearch.Application.Searches;

/// <summary>
/// Runs a search in the organization the request names, or in the caller's active organization
/// when it names none, stores it and answers with the live results (spec LG-005, rules 1 to 10).
/// </summary>
/// <remarks>
/// <para>
/// A source the deployment has not recorded as permitted refuses the run before anything else,
/// so it reserves nothing and calls no source (spec LG-011, rule 2); the switch is read on every
/// run. The input is checked next, so a refused input reserves nothing. Then one search of the
/// organization's day is reserved, and one request of the source's month before each page; a
/// reservation counts once it is made, whatever happens after it. The source is read page by page
/// until it has no next page, the search has <see cref="SearchOptions.MaxResults"/> results or
/// <see cref="SearchOptions.MaxSourceRequests"/> requests were made; those two caps are the
/// planned volume, so reaching either completes the search even when the source names a next page.
/// </para>
/// <para>
/// A next page whose token this run already sent - compared exactly, as the source wrote it - is
/// a source that makes no progress (spec LG-023): the search keeps the page that names it and stops
/// as <see cref="SearchIncompleteReason.SourceUnavailable"/> before reserving or sending the repeated
/// request. A planned cap reached by the same page takes precedence. The tokens live only in this
/// run and are never logged or stored.
/// </para>
/// <para>
/// One deadline covers every page. When it passes, or the source fails, the search ends early and
/// is still stored. When the request itself is cancelled, nothing is stored and the cancellation
/// goes on to the caller. Storing uses the request's token, never the deadline's.
/// </para>
/// </remarks>
internal sealed class RunSearch(
    ISearchRepository searches,
    ISearchQuota quota,
    IBusinessSource source,
    ISourceUsagePolicy sourceUsage,
    ICallerContext callerContext,
    SearchOptions options,
    SourceZone sourceZone,
    TimeProvider clock,
    ILogger<RunSearch> logger) : ICommandHandler<RunSearchCommand, SearchRunDto>
{
    /// <summary>The most businesses the source answers in one page.</summary>
    internal const int PageSize = 20;

    public async Task<SearchRunDto> Handle(RunSearchCommand request, CancellationToken cancellationToken)
    {
        if (!sourceUsage.CanRunSearch)
        {
            throw new BusinessRuleException("Search is not available: running a new search is turned off.");
        }

        // The same per-request context the gate resolved null from, so both mean one organization.
        var organizationId = request.OrganizationId
            ?? await callerContext.ActiveOrganizationAsync(cancellationToken)
            ?? throw new ForbiddenException("The caller has no membership in this application.");

        var startedAt = clock.GetUtcNow();
        var search = Search.Start(organizationId, request.Query, request.Location, startedAt);

        var limit = options.DailySearchesPerOrganization;
        if (!await quota.TryReserveSearchAsync(organizationId, DateOnly.FromDateTime(startedAt.UtcDateTime), limit, cancellationToken))
        {
            throw new BusinessRuleException(
                $"Your organization has reached its limit of {limit} searches for today. You can search again after 00:00 UTC.");
        }

        var query = new BusinessSourceQuery($"{search.Query} in {search.Location}", PageSize);
        var found = new List<FoundBusinessDto>();
        var requests = 0;
        var reason = SearchIncompleteReason.None;

        using var timeout = new CancellationTokenSource(options.Timeout, clock);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);

        string? pageToken = null;
        var sentTokens = new HashSet<string>(StringComparer.Ordinal);
        while (requests < options.MaxSourceRequests)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (deadline.IsCancellationRequested)
            {
                reason = SearchIncompleteReason.Timeout;
                break;
            }

            if (!await TryReserveSourceRequestAsync(cancellationToken))
            {
                if (requests == 0)
                {
                    throw new BusinessRuleException(
                        "Search is unavailable until next month: this month's search allowance has been used up.");
                }

                reason = SearchIncompleteReason.MonthlyQuotaReached;
                break;
            }

            requests++;
            if (pageToken is not null)
            {
                sentTokens.Add(pageToken);
            }

            BusinessSourcePage page;
            try
            {
                page = await source.SearchAsync(query, pageToken, deadline.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                reason = SearchIncompleteReason.Timeout;
                break;
            }
            catch (BusinessSourceUnavailableException)
            {
                reason = SearchIncompleteReason.SourceUnavailable;
                break;
            }

            foreach (var business in page.Businesses)
            {
                if (search.Results.Count >= options.MaxResults)
                {
                    break;
                }

                if (search.AddResult(IBusinessSource.GooglePlaces, business.SourcePlaceId))
                {
                    found.Add(business with { Rank = search.Results.Count });
                }
            }

            if (search.Results.Count >= options.MaxResults
                || requests >= options.MaxSourceRequests
                || page.NextPageToken is null)
            {
                break;
            }

            if (sentTokens.Contains(page.NextPageToken))
            {
                reason = SearchIncompleteReason.SourceUnavailable;
                break;
            }

            pageToken = page.NextPageToken;
        }

        // A cancelled request stores nothing, however far the search got.
        cancellationToken.ThrowIfCancellationRequested();

        var finishedAt = clock.GetUtcNow();
        if (reason == SearchIncompleteReason.None)
        {
            search.Complete(requests, finishedAt);
        }
        else
        {
            search.Stop(reason, requests, finishedAt);
        }

        await searches.AddAsync(search, cancellationToken);

        return new SearchRunDto(
            search.Id.Value,
            SearchContract.ToContract(search.Status),
            SearchContract.ToContract(search.IncompleteReason),
            found);
    }

    private async Task<bool> TryReserveSourceRequestAsync(CancellationToken cancellationToken)
    {
        var limit = options.MonthlySourceRequests;
        var month = SourceMonth.Of(clock.GetUtcNow(), sourceZone.Zone);
        if (await quota.TryReserveSourceRequestAsync(IBusinessSource.GooglePlaces, month, limit, cancellationToken))
        {
            return true;
        }

        logger.LogError(
            "The monthly allowance of {Limit} requests to {Source} for {Month:yyyy-MM} is used up; searches stop until the next month.",
            limit,
            IBusinessSource.GooglePlaces,
            month);
        return false;
    }
}
