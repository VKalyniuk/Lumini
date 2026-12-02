using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.Access.Sdk.Authorization.Queries;

namespace Kmg.Lumini.Access.Application.Authorization;

/// <summary>
/// Answers another service's cache miss with an organization's ancestry, itself first; empty
/// for one that does not exist. Read through <see cref="IOrganizationAncestry"/>, so a miss here
/// is loaded by <see cref="CachingOrganizationAncestrySource"/> and written to the cache.
/// </summary>
internal sealed class GetOrganizationAncestry(IOrganizationAncestry ancestry)
    : IQueryHandler<GetOrganizationAncestryQuery, List<Guid>>
{
    public async Task<List<Guid>> Handle(GetOrganizationAncestryQuery request, CancellationToken cancellationToken) =>
        [.. await ancestry.AncestryOfAsync(request.Id, cancellationToken)];
}
