using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Customer.Sdk.Subscriptions.Queries;

/// <summary>Fetches a single subscription by id, or null when it does not exist.</summary>
[RequiresPermission(EntityType.Subscription, AccessType.Read)]
public class GetSubscriptionByIdQuery : IQuery<SubscriptionDto?>, IScopedRequest
{
    public Guid Id { get; set; }

    Guid IScopedRequest.TargetId => Id;
}
