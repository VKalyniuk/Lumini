using Kmg.Lumini.BuildingBlocks.Domain.Entities;

namespace Kmg.Lumini.BuildingBlocks.Application.Persistence;

/// <summary>
/// Write-side repository for an aggregate root: the Application-facing port for
/// loading an aggregate in order to mutate it, adding a new one, or removing one.
/// Repositories only stage changes; the command pipeline commits them once per
/// command, so handlers never call a save method.
/// </summary>
/// <remarks>
/// This is the command side of CQRS. Reporting/query reads do <b>not</b> go through
/// repositories — they query the read DbContext directly for projections, so this
/// interface deliberately exposes no list/search/paging surface.
/// </remarks>
/// <typeparam name="TAggregate">The aggregate root type.</typeparam>
/// <typeparam name="TId">The aggregate's identity type.</typeparam>
public interface IRepository<TAggregate, in TId>
    where TAggregate : AggregateRoot<TId>
    where TId : notnull
{
    /// <summary>Loads the aggregate with the given id for mutation, or <c>null</c> if it does not exist.</summary>
    Task<TAggregate?> GetByIdAsync(TId id, CancellationToken cancellationToken = default);

    /// <summary>Stages a new aggregate for insertion on the next unit-of-work commit.</summary>
    Task AddAsync(TAggregate aggregate, CancellationToken cancellationToken = default);

    /// <summary>Stages an aggregate for deletion on the next unit-of-work commit.</summary>
    void Remove(TAggregate aggregate);
}
