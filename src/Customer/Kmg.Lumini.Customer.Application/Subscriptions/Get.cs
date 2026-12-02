using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Customer.Application.Database;
using Kmg.Lumini.Customer.Sdk.Subscriptions;
using Kmg.Lumini.Customer.Sdk.Subscriptions.Queries;

namespace Kmg.Lumini.Customer.Application.Subscriptions;

/// <summary>
/// The Subscriptions list page: the subscriptions of the caller's active organization itself,
/// not of the organizations below it, ordered by name and then id - names are not unique, so
/// the id keeps paging stable.
/// </summary>
/// <remarks>
/// The active organization always lies within the caller's reach, so this only ever narrows
/// what the caller sees. With no active organization the page is empty; the gate refuses such
/// a caller before this runs, so that is a guard rather than a path.
/// </remarks>
internal sealed class Get(IReadDb db, ICallerContext callerContext)
    : IPaginatedQueryHandler<GetSubscriptionsQuery, SubscriptionDto>
{
    public async Task<PaginatedList<SubscriptionDto>> Handle(GetSubscriptionsQuery request, CancellationToken cancellationToken)
    {
        var active = await callerContext.ActiveOrganizationAsync(cancellationToken);

        return await db.Subscriptions
            .Where(subscription => active != null && subscription.OrganizationId == active)
            .OrderBy(subscription => subscription.Name)
            .ThenBy(subscription => subscription.Id)
            .Select(subscription => new SubscriptionDto(subscription.Id, subscription.OrganizationId, subscription.Name))
            .ToPaginatedListAsync(request.Skip, request.Take, cancellationToken);
    }
}
