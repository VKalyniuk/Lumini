using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.LeadGenSearch.Application.Searches;
using Kmg.Lumini.LeadGenSearch.Domain.Searches;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Domain.Searches;

/// <summary>EF Core write-side repository for the <see cref="Search"/> aggregate.</summary>
/// <remarks>
/// A search loaded for removal comes without its results: the database removes them by cascade.
/// </remarks>
internal sealed class SearchRepository(LeadGenSearchWriteDbContext context)
    : Repository<LeadGenSearchWriteDbContext, Search, SearchId>(context), ISearchRepository
{
    public async Task<IReadOnlyList<Search>> ListByOrganizationAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default) =>
        await Set.Where(search => search.OrganizationId == organizationId).ToListAsync(cancellationToken);
}
