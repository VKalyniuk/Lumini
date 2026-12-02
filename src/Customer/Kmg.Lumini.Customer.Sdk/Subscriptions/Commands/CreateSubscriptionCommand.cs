using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Customer.Sdk.Subscriptions.Commands;

/// <summary>Creates a subscription inside an organization. Returns the new subscription's id.</summary>
[RequiresPermission(EntityType.Subscription, AccessType.Write)]
public class CreateSubscriptionCommand : ICreateCommand, IOrganizationScopedRequest
{
    /// <summary>
    /// The Access organization the subscription belongs to, or <c>null</c> for the caller's
    /// active organization. Checked by the gate like any other target.
    /// </summary>
    public Guid? OrganizationId { get; set; }

    public string Name { get; set; } = string.Empty;

    Guid? IOrganizationScopedRequest.TargetOrganizationId => OrganizationId;
}
