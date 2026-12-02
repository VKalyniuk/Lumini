using Kmg.Lumini.BuildingBlocks.Application.Persistence;
using Kmg.Lumini.LeadGenSearch.Domain.Searches;

namespace Kmg.Lumini.LeadGenSearch.Application.Searches;

/// <summary>Write-side repository for the <see cref="Search"/> aggregate.</summary>
public interface ISearchRepository : IRepository<Search, SearchId>
{
    /// <summary>
    /// Loads, for removal, every search of one organization, in one query: what goes when the
    /// organization does.
    /// </summary>
    Task<IReadOnlyList<Search>> ListByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
}
