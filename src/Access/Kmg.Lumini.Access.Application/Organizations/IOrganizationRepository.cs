using Kmg.Lumini.BuildingBlocks.Application.Persistence;
using Kmg.Lumini.Access.Domain.Organizations;

namespace Kmg.Lumini.Access.Application.Organizations;

/// <summary>
/// Write-side repository for the <see cref="Organization"/> aggregate. Loading an
/// organization includes its closure ancestor rows so a child can be attached
/// consistently.
/// </summary>
public interface IOrganizationRepository : IRepository<Organization, OrganizationId>
{
    /// <summary>True when the organization has any descendant (a child or deeper node).</summary>
    Task<bool> HasDescendantsAsync(OrganizationId id, CancellationToken cancellationToken = default);
}
