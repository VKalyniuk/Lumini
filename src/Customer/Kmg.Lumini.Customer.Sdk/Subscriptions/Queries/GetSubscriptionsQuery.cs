using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Customer.Sdk.Subscriptions.Queries;

/// <summary>
/// The Subscriptions list page: the subscriptions of the caller's active organization itself,
/// not of the organizations below it, ordered by name and then id.
/// </summary>
/// <remarks>
/// It takes no organization: a parameter naming another one would be a reach-wide list by
/// another route.
/// </remarks>
[RequiresPermission(EntityType.Subscription, AccessType.Read)]
public class GetSubscriptionsQuery : IPaginatedQuery<SubscriptionDto>
{
    public int Skip { get; set; }

    public int Take { get; set; } = 50;
}
