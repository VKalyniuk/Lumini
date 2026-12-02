using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// MediatR pipeline behavior that commits the write-side unit of work once, after
/// a command's handler has run. Command handlers mutate aggregates through their
/// repositories and never call <c>SaveChanges</c> themselves — this behavior owns
/// the single commit (and therefore the domain-event dispatch that rides on it).
/// </summary>
/// <remarks>
/// Constrained to <see cref="IBaseCommand"/>, so the dependency injection container
/// only closes it for commands; queries skip the behavior entirely and never
/// resolve the write context. It commits through the <see cref="WriteDbContext"/>
/// base (registered by <c>AddWriteDbContext</c>) rather than a service-specific
/// write port, since this building block is shared across services. A command that
/// tracks no changes results in a no-op save. What the commit does - the save, the
/// translation of a lost race into <c>ConcurrencyConflictException</c>, the removal of
/// the cache entries the command made stale - is <see cref="UnitOfWork.CommitAsync"/>,
/// shared with the bus's dispatcher.
/// </remarks>
public sealed class CommitUnitOfWorkBehavior<TRequest, TResponse>(
    WriteDbContext writeContext,
    CacheInvalidationQueue invalidation,
    ICacheService cache,
    ILogger<CommitUnitOfWorkBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IBaseCommand
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var response = await next();

        await UnitOfWork.CommitAsync(writeContext, invalidation, cache, logger, cancellationToken);

        return response;
    }
}
