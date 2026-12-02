using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// The one commit of the write side, the same for a command and for a message: the MediatR pipeline
/// (<see cref="CommitUnitOfWorkBehavior{TRequest,TResponse}"/>) and the bus's dispatcher both call it.
/// </summary>
/// <remarks>
/// It saves the <see cref="WriteDbContext"/> once - the domain events ride on that save. A save that
/// loses a race surfaces as <see cref="ConcurrencyConflictException"/>, answered 409 "reload and try
/// again" (spec 028): a concurrency token that no longer matches, a foreign key whose row went
/// missing, or a duplicate key. Handlers check the references and the uniqueness they know about
/// before they stage, so what still fails at commit was changed by another writer in between. A
/// duplicate key is also logged at <c>Warning</c> with its constraint, so a handler that forgot its
/// check shows up in the logs. Any other database failure is left to surface as it is.
/// <para>
/// After a successful save it removes or replaces the cache entries the domain-event handlers queued
/// in <see cref="CacheInvalidationQueue"/>; a save that throws discards them. An operation never fails
/// the commit: the change is already stored, and an error would invite a retry of work that succeeded.
/// A key whose operation fails is logged at <c>Error</c> and left as it was, and the other keys are
/// still applied.
/// </para>
/// </remarks>
public static class UnitOfWork
{
    public static async Task CommitAsync(
        WriteDbContext writeContext,
        CacheInvalidationQueue invalidation,
        ICacheService cache,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        try
        {
            await SaveChangesAsync(writeContext, logger, cancellationToken);
        }
        catch
        {
            // Nothing was stored, so nothing the handlers queued has gone stale.
            invalidation.Clear();
            throw;
        }

        await RemoveStaleEntriesAsync(invalidation, cache, logger);
    }

    private static async Task SaveChangesAsync(
        WriteDbContext writeContext,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        try
        {
            await writeContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            // A concurrency token did not match: another writer committed first. Translated
            // here, the one place every commit passes through, because the response decorator
            // deliberately knows nothing about EF and would otherwise report an opaque 500.
            throw new ConcurrencyConflictException(exception);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            // A referenced row was there when the handler checked and gone when the write
            // reached the database: the same race, arriving by a different constraint.
            throw new ConcurrencyConflictException(exception);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } unique)
        {
            // Another writer stored the same key between the handler's check and this commit.
            // Logged as well, because a handler with no check at all fails the same way.
            logger.LogWarning(
                "A commit lost a race on the unique constraint {Constraint} of {Table}; answered as a conflict.",
                unique.ConstraintName,
                unique.TableName);

            throw new ConcurrencyConflictException(exception);
        }
    }

    private static async Task RemoveStaleEntriesAsync(
        CacheInvalidationQueue invalidation,
        ICacheService cache,
        ILogger logger)
    {
        foreach (var operation in invalidation.TakeAll())
        {
            try
            {
                // Not the caller's token: a caller who disconnects after the commit must not
                // cancel the operation and leave an entry stale although nothing failed.
                await operation.Apply(cache, CancellationToken.None);
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "The cache entry {CacheKey} could not be removed or replaced after a commit; it stays as it was until its lifetime ends.",
                    operation.Key);
            }
        }
    }
}
