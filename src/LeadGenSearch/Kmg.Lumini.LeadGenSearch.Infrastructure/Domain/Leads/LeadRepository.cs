using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.LeadGenSearch.Application.Leads;
using Kmg.Lumini.LeadGenSearch.Domain.Businesses;
using Kmg.Lumini.LeadGenSearch.Domain.Leads;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Domain.Leads;

/// <summary>EF Core write-side repository for the <see cref="Lead"/> aggregate.</summary>
internal sealed class LeadRepository(LeadGenSearchWriteDbContext context)
    : Repository<LeadGenSearchWriteDbContext, Lead, LeadId>(context), ILeadRepository
{
    public async Task<Lead?> FindByOrganizationAndBusinessAsync(
        Guid organizationId,
        BusinessId businessId,
        CancellationToken cancellationToken = default) =>
        await Set.SingleOrDefaultAsync(
            lead => lead.OrganizationId == organizationId && lead.BusinessId == businessId,
            cancellationToken);

    public async Task<IReadOnlyList<Lead>> ListByOrganizationAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default) =>
        await Set.Where(lead => lead.OrganizationId == organizationId).ToListAsync(cancellationToken);
}
