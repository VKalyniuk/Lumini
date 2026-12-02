using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace Kmg.Lumini.BuildingBlocks.Application.Queries;

/// <summary>
/// Query-side helpers for turning an <see cref="IQueryable{T}"/> into a
/// <see cref="PaginatedList{T}"/>.
/// </summary>
public static class QueryableExtensions
{
    /// <summary>
    /// Materializes a page of <paramref name="query"/> plus its total count into a
    /// <see cref="PaginatedList{T}"/>. Counting and paging run as two queries.
    /// </summary>
    /// <remarks>
    /// Uses EF Core's async materialization when the source is backed by an async
    /// provider, and falls back to synchronous evaluation otherwise (e.g. an
    /// in-memory <see cref="IQueryable{T}"/> in a unit test).
    /// </remarks>
    public static Task<PaginatedList<T>> ToPaginatedListAsync<T>(
        this IQueryable<T> query,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        return query.Provider is IAsyncQueryProvider
            ? CreateAsync(query, skip, take, cancellationToken)
            : Task.FromResult(Create(query, skip, take));
    }

    /// <summary>
    /// Whether <paramref name="query"/> matches anything.
    /// </summary>
    /// <remarks>
    /// Exists for the same reason as <see cref="ToPaginatedListAsync{T}"/>: EF Core's own
    /// <c>AnyAsync</c> throws on a queryable that is not backed by an async provider, which
    /// every in-memory <see cref="IQueryable{T}"/> in a unit test is. Handlers guarding a
    /// rule need an existence check they can write once and test without a database.
    /// </remarks>
    public static Task<bool> AnyAsync<T>(
        this IQueryable<T> query,
        CancellationToken cancellationToken = default)
    {
        return query.Provider is IAsyncQueryProvider
            ? EntityFrameworkQueryableExtensions.AnyAsync(query, cancellationToken)
            : Task.FromResult(query.Any());
    }

    private static async Task<PaginatedList<T>> CreateAsync<T>(
        IQueryable<T> query,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip(skip).Take(take).ToListAsync(cancellationToken);

        return PaginatedList<T>.Create(items, skip, take, totalCount);
    }

    private static PaginatedList<T> Create<T>(IQueryable<T> query, int skip, int take)
    {
        var totalCount = query.Count();
        var items = query.Skip(skip).Take(take).ToList();

        return PaginatedList<T>.Create(items, skip, take, totalCount);
    }
}
