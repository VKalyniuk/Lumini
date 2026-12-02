using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.Customer.Application.Database;
using Kmg.Lumini.Customer.Sdk.Subscriptions;
using Kmg.Lumini.Customer.Sdk.Subscriptions.Queries;

namespace Kmg.Lumini.Customer.Application.Subscriptions;

/// <summary>Fetches a single subscription by id, or null when it does not exist.</summary>
/// <remarks>
/// Not a list page: the gate has already checked this subscription's organization against the
/// caller's reach, so it answers any subscription in reach, not only the active organization's.
/// </remarks>
internal sealed class GetById(IReadDb db) : IQueryHandler<GetSubscriptionByIdQuery, SubscriptionDto?>
{
    public async Task<SubscriptionDto?> Handle(GetSubscriptionByIdQuery request, CancellationToken cancellationToken)
    {
        // The paginated helper (take 1) keeps this provider-agnostic across a real EF context
        // and an in-memory IQueryable in unit tests.
        var page = await db.Subscriptions
            .Where(subscription => subscription.Id == request.Id)
            .Select(subscription => new SubscriptionDto(subscription.Id, subscription.OrganizationId, subscription.Name))
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        return page.Items.FirstOrDefault();
    }
}
