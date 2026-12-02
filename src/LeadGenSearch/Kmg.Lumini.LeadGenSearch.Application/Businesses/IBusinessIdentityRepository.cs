using Kmg.Lumini.BuildingBlocks.Application.Persistence;
using Kmg.Lumini.LeadGenSearch.Domain.Businesses;

namespace Kmg.Lumini.LeadGenSearch.Application.Businesses;

/// <summary>Write-side repository for the <see cref="BusinessIdentity"/> aggregate.</summary>
/// <remarks>
/// It only finds and stages: the command pipeline commits, and a duplicate pair staged by a
/// concurrent command fails that commit on the unique key rather than here (spec LG-008, rule 6).
/// </remarks>
public interface IBusinessIdentityRepository : IRepository<BusinessIdentity, BusinessId>
{
    /// <summary>
    /// Loads the identity of exactly <paramref name="source"/> and <paramref name="sourcePlaceId"/>,
    /// compared as given, case included; <c>null</c> when there is none yet.
    /// </summary>
    Task<BusinessIdentity?> FindBySourcePlaceAsync(
        string source,
        string sourcePlaceId,
        CancellationToken cancellationToken = default);
}
