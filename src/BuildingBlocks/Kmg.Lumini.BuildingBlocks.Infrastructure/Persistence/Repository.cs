using Kmg.Lumini.BuildingBlocks.Application.Persistence;
using Kmg.Lumini.BuildingBlocks.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// EF Core write-side repository over a service's <typeparamref name="TContext"/>.
/// Loads and tracks aggregates so command handlers can mutate them; nothing is
/// persisted until the command pipeline commits (<c>CommitUnitOfWorkBehavior</c>).
/// </summary>
/// <remarks>
/// Derive a concrete repository per aggregate (it can add aggregate-specific
/// loading, e.g. <c>Include</c> for owned collections):
/// <code>
/// internal sealed class CustomerRepository(AccessWriteDbContext context)
///     : Repository&lt;AccessWriteDbContext, Customer, CustomerId&gt;(context),
///       ICustomerRepository;
/// </code>
/// </remarks>
/// <typeparam name="TContext">The service's write DbContext.</typeparam>
/// <typeparam name="TAggregate">The aggregate root type.</typeparam>
/// <typeparam name="TId">The aggregate's identity type.</typeparam>
public abstract class Repository<TContext, TAggregate, TId>(TContext context) : IRepository<TAggregate, TId>
    where TContext : WriteDbContext
    where TAggregate : AggregateRoot<TId>
    where TId : notnull
{
    protected TContext Context { get; } = context;

    protected DbSet<TAggregate> Set => Context.Set<TAggregate>();

    public virtual async Task<TAggregate?> GetByIdAsync(TId id, CancellationToken cancellationToken = default) =>
        await Set.FindAsync([id], cancellationToken).AsTask();

    public virtual async Task AddAsync(TAggregate aggregate, CancellationToken cancellationToken = default) =>
        await Set.AddAsync(aggregate, cancellationToken);

    public virtual void Remove(TAggregate aggregate) => Set.Remove(aggregate);
}
