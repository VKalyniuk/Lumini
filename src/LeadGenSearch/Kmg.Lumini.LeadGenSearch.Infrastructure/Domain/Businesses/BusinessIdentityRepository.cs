using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.LeadGenSearch.Application.Businesses;
using Kmg.Lumini.LeadGenSearch.Domain.Businesses;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Domain.Businesses;

/// <summary>EF Core write-side repository for the <see cref="BusinessIdentity"/> aggregate.</summary>
/// <remarks>
/// The pair is compared by the database's plain text equality, so case counts.
/// </remarks>
internal sealed class BusinessIdentityRepository(LeadGenSearchWriteDbContext context)
    : Repository<LeadGenSearchWriteDbContext, BusinessIdentity, BusinessId>(context), IBusinessIdentityRepository
{
    public async Task<BusinessIdentity?> FindBySourcePlaceAsync(
        string source,
        string sourcePlaceId,
        CancellationToken cancellationToken = default) =>
        await Set.SingleOrDefaultAsync(
            identity => identity.Source == source && identity.SourcePlaceId == sourcePlaceId,
            cancellationToken);
}
