using Kmg.Lumini.BuildingBlocks.Application.Persistence;
using Kmg.Lumini.LeadGenSearch.Domain.Businesses;
using Kmg.Lumini.LeadGenSearch.Domain.Leads;

namespace Kmg.Lumini.LeadGenSearch.Application.Leads;

/// <summary>Write-side repository for the <see cref="Lead"/> aggregate.</summary>
/// <remarks>
/// It only finds and stages: the command pipeline commits, and a second lead of the same
/// business staged by a concurrent command fails that commit on the unique key rather than here
/// (spec LG-008, rule 6).
/// </remarks>
public interface ILeadRepository : IRepository<Lead, LeadId>
{
    /// <summary>
    /// Loads, for mutation, the lead <paramref name="organizationId"/> holds for
    /// <paramref name="businessId"/>; <c>null</c> when it has none.
    /// </summary>
    Task<Lead?> FindByOrganizationAndBusinessAsync(
        Guid organizationId,
        BusinessId businessId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads, for removal, every lead of one organization, in one query: what goes when the
    /// organization does.
    /// </summary>
    Task<IReadOnlyList<Lead>> ListByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
}
