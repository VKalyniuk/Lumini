using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Customer.Sdk.Subscriptions.Commands;

/// <summary>Deletes a subscription.</summary>
[RequiresPermission(EntityType.Subscription, AccessType.Write)]
public class DeleteSubscriptionCommand : ICommand, IScopedRequest
{
    public Guid Id { get; set; }

    Guid IScopedRequest.TargetId => Id;
}
