using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Domain.Organizations;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Organizations;

/// <summary>
/// EF Core write-side repository for the <see cref="Organization"/> aggregate. Loads
/// an organization together with its closure ancestor rows so a child can be derived
/// from a fully materialized parent.
/// </summary>
internal sealed class OrganizationRepository(AccessWriteDbContext context)
    : Repository<AccessWriteDbContext, Organization, OrganizationId>(context), IOrganizationRepository
{
    public override async Task<Organization?> GetByIdAsync(OrganizationId id, CancellationToken cancellationToken = default) =>
        await Set
            .Include(organization => organization.Ancestors)
            .FirstOrDefaultAsync(organization => organization.Id == id, cancellationToken);

    public Task<bool> HasDescendantsAsync(OrganizationId id, CancellationToken cancellationToken = default) =>
        Context.OrganizationClosures.AnyAsync(
            closure => closure.AncestorId == id && closure.Depth > 0,
            cancellationToken);
}
