using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.Customer.Application.Database;

namespace Kmg.Lumini.Customer.Application.Authorization;

/// <summary>
/// Which organization a Customer entity belongs to, for the gate. Only this service knows
/// where its subscriptions are; the ancestry of the answer comes from the shared cache, or from
/// Access on a miss.
/// </summary>
/// <remarks>
/// Every other entity type resolves to none, which nothing passes: no Customer contract names
/// one, and a target of a type this service does not own is not one it can place.
/// </remarks>
internal sealed class TargetOrganizations(IReadDb db) : ITargetOrganizations
{
    public async Task<IReadOnlyCollection<Guid>> ResolveAsync(
        int entityTypeId,
        Guid targetId,
        CancellationToken cancellationToken = default)
    {
        if ((EntityType)entityTypeId != EntityType.Subscription)
        {
            return [];
        }

        var page = await db.Subscriptions
            .Where(subscription => subscription.Id == targetId)
            .Select(subscription => subscription.OrganizationId)
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        return page.Items.Count == 0 ? [] : [page.Items[0]];
    }
}
