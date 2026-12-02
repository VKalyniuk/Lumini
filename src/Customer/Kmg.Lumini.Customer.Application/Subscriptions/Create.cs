using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Customer.Domain.Subscriptions;
using Kmg.Lumini.Customer.Sdk.Subscriptions.Commands;

namespace Kmg.Lumini.Customer.Application.Subscriptions;

/// <summary>
/// Creates a subscription in the organization the request names, or in the caller's active
/// organization when it names none.
/// </summary>
/// <remarks>
/// The organization is Access's, so there is nothing here to look it up in. Whether it exists
/// and whether the caller reaches it was decided by the gate, from its ancestry: an unknown one
/// has none, which no scope reaches, so the request was refused before this ran.
/// </remarks>
internal sealed class Create(ISubscriptionRepository subscriptions, ICallerContext callerContext)
    : ICommandHandler<CreateSubscriptionCommand, Guid>
{
    public async Task<Guid> Handle(CreateSubscriptionCommand request, CancellationToken cancellationToken)
    {
        // The same per-request context the gate resolved null from, so both mean one organization.
        var organizationId = request.OrganizationId
            ?? await callerContext.ActiveOrganizationAsync(cancellationToken)
            ?? throw new ForbiddenException("The caller has no membership in this application.");

        var subscription = Subscription.Create(organizationId, request.Name);
        await subscriptions.AddAsync(subscription, cancellationToken);

        return subscription.Id.Value;
    }
}
