using Kmg.Lumini.BuildingBlocks.Application.Persistence;
using Kmg.Lumini.Customer.Domain.Subscriptions;

namespace Kmg.Lumini.Customer.Application.Subscriptions;

/// <summary>Write-side repository for the <see cref="Subscription"/> aggregate.</summary>
public interface ISubscriptionRepository : IRepository<Subscription, SubscriptionId>
{
    /// <summary>
    /// Loads, for mutation, every subscription of one organization, in one query: what goes when the
    /// organization does.
    /// </summary>
    Task<IReadOnlyList<Subscription>> ListByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);
}
