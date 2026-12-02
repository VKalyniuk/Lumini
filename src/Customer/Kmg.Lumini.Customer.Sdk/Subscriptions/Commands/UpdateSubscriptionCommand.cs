using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Customer.Sdk.Subscriptions.Commands;

/// <summary>Renames a subscription. Its organization never changes.</summary>
[RequiresPermission(EntityType.Subscription, AccessType.Write)]
public class UpdateSubscriptionCommand : IUpdateCommand, IScopedRequest
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    Guid IScopedRequest.TargetId => Id;
}
