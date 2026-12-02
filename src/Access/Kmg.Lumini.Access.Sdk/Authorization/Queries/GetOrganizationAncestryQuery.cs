using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Access.Sdk.Authorization.Queries;

/// <summary>
/// An organization and every organization above it, itself first; empty when it does not
/// exist. For another service's gate on a cache miss; answering it fills the cache.
/// </summary>
/// <remarks>
/// Open, and it reveals the ancestry of any organization id - which is safe only because the
/// <c>authorization</c> resource is reachable service to service and never through the BFF.
/// Requiring reach instead would break the gate's use of it for targets outside reach, which
/// must resolve so that they can be refused (spec 015, Open question 2).
/// </remarks>
[NoPermissionRequired]
public class GetOrganizationAncestryQuery : IQuery<List<Guid>>
{
    public Guid Id { get; set; }
}
