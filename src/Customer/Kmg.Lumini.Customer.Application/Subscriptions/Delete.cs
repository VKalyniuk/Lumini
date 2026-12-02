using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Customer.Domain.Subscriptions;
using Kmg.Lumini.Customer.Sdk.Subscriptions.Commands;

namespace Kmg.Lumini.Customer.Application.Subscriptions;

/// <summary>Deletes a subscription; the pipeline commits the change.</summary>
internal sealed class Delete(ISubscriptionRepository subscriptions) : ICommandHandler<DeleteSubscriptionCommand>
{
    public async Task Handle(DeleteSubscriptionCommand request, CancellationToken cancellationToken)
    {
        var subscription = await subscriptions.GetByIdAsync(new SubscriptionId(request.Id), cancellationToken)
            ?? throw new NotFoundException($"Subscription '{request.Id}' was not found.");

        subscription.MarkDeleted();
        subscriptions.Remove(subscription);
    }
}
