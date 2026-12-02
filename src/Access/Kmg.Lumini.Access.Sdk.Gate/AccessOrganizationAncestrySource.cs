using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.Access.Sdk;

namespace Kmg.Lumini.Access.Sdk.Gate;

/// <summary>
/// Where a service's gate gets an organization's ancestry on a cache miss: from Access, which owns the
/// organization tree and writes the cache while answering. Empty for an organization that does
/// not exist - which no scope reaches, so whatever targets it is refused.
/// </summary>
internal sealed class AccessOrganizationAncestrySource(IAuthorizationApi access) : IOrganizationAncestrySource
{
    public async Task<IReadOnlyList<Guid>> LoadAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        var result = await AccessCall.RunAsync(
            "an organization's ancestry",
            () => access.GetOrganizationAncestryAsync(organizationId, cancellationToken));

        return AccessCall.DataOf(result, "an organization's ancestry");
    }
}
