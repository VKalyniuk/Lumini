using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Customer.Application.Subscriptions;
using Kmg.Lumini.Customer.Domain.Subscriptions;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Customer.Infrastructure.Domain.Subscriptions;

/// <summary>EF Core write-side repository for the <see cref="Subscription"/> aggregate.</summary>
internal sealed class SubscriptionRepository(CustomerWriteDbContext context)
    : Repository<CustomerWriteDbContext, Subscription, SubscriptionId>(context), ISubscriptionRepository
{
    public async Task<IReadOnlyList<Subscription>> ListByOrganizationAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default) =>
        await Set.Where(subscription => subscription.OrganizationId == organizationId).ToListAsync(cancellationToken);
}
