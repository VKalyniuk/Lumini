using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.LeadGenSearch.Application.Database;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;
using SearchStatus = Kmg.Lumini.LeadGenSearch.Domain.Searches.SearchStatus;

namespace Kmg.Lumini.LeadGenSearch.Application.Searches;

/// <summary>
/// The Searches list page: the searches of the caller's active organization itself, not of the
/// organizations below it, optionally in one status and matching a text, newest first and then
/// by id, so paging stays stable (spec LG-018).
/// </summary>
/// <remarks>
/// The active organization always lies within the caller's reach, so this only ever narrows
/// what the caller sees. With no active organization the page is empty; the gate refuses such
/// a caller before this runs, so that is a guard rather than a path. The total counts the same
/// filtered set the page is cut from. The text match is <c>Query.ToLower().Contains(term)</c>
/// or the same over the location, as in Access's organization search: Npgsql translates it to
/// <c>lower(...) LIKE</c> with the term passed as an escaped parameter, so <c>%</c>, <c>_</c> and
/// <c>\</c> match literally, and it still evaluates over an in-memory queryable.
/// </remarks>
internal sealed class GetAll(IReadDb db, ICallerContext callerContext)
    : IPaginatedQueryHandler<GetSearchesQuery, SearchSummaryDto>
{
    /// <exception cref="ArgumentException">
    /// The paging is out of range, the status is not defined or the trimmed text is too long. The
    /// exception names no parameter, so its message reaches the caller as written.
    /// </exception>
    public async Task<PaginatedList<SearchSummaryDto>> Handle(GetSearchesQuery request, CancellationToken cancellationToken)
    {
        if (request.Skip < 0)
        {
            throw new ArgumentException("Skip must not be negative.");
        }

        if (request.Take <= 0)
        {
            throw new ArgumentException("Take must be at least 1.");
        }

        if (request.Status is { } wanted && !Enum.IsDefined(wanted))
        {
            throw new ArgumentException("Choose a defined status.");
        }

        var term = request.Text?.Trim();
        if (term is { Length: > GetSearchesQuery.MaxTextLength })
        {
            throw new ArgumentException($"The text filter is at most {GetSearchesQuery.MaxTextLength} characters.");
        }

        var status = request.Status is { } contract ? SearchContract.ToDomain(contract) : (SearchStatus?)null;
        var lowered = string.IsNullOrEmpty(term) ? null : term.ToLower();
        var active = await callerContext.ActiveOrganizationAsync(cancellationToken);

        return await db.Searches
            .Where(search => active != null && search.OrganizationId == active)
            .Where(search => status == null || search.Status == status)
            .Where(search => lowered == null
                || search.Query.ToLower().Contains(lowered)
                || search.Location.ToLower().Contains(lowered))
            .OrderByDescending(search => search.StartedAt)
            .ThenBy(search => search.Id)
            .Select(search => new SearchSummaryDto(
                search.Id,
                search.OrganizationId,
                search.Query,
                search.Location,
                SearchContract.ToContract(search.Status),
                search.ResultCount,
                search.StartedAt))
            .ToPaginatedListAsync(request.Skip, request.Take, cancellationToken);
    }
}
