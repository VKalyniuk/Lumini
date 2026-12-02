using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Customer.Domain.Subscriptions;
using Kmg.Lumini.Customer.Sdk.Subscriptions.Commands;

namespace Kmg.Lumini.Customer.Application.Subscriptions;

/// <summary>Renames a subscription; the pipeline commits the change.</summary>
/// <remarks>
/// The gate refuses an unknown target before this runs, so not-found here answers only a
/// subscription deleted between the gate and the load.
/// </remarks>
internal sealed class Update(ISubscriptionRepository subscriptions) : ICommandHandler<UpdateSubscriptionCommand>
{
    public async Task Handle(UpdateSubscriptionCommand request, CancellationToken cancellationToken)
    {
        var subscription = await subscriptions.GetByIdAsync(new SubscriptionId(request.Id), cancellationToken)
            ?? throw new NotFoundException($"Subscription '{request.Id}' was not found.");

        subscription.Rename(request.Name);
    }
}
