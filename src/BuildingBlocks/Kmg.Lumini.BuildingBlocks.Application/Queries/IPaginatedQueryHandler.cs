using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.BuildingBlocks.Application.Queries;

/// <summary>
/// Handles a paginated query, returning a <see cref="PaginatedList{TItem}"/> of
/// <typeparamref name="TItem"/>. Specializes <see cref="IQueryHandler{TQuery, TResult}"/>
/// for the common read path: the handler is stated in terms of the item type
/// (<c>IPaginatedQueryHandler&lt;GetUsersQuery, UserDto&gt;</c>) rather than
/// repeating <c>PaginatedList&lt;UserDto&gt;</c>, and the envelope type is fixed by
/// the abstraction so it can never drift from the query's declared result.
/// </summary>
public interface IPaginatedQueryHandler<in TQuery, TItem> : IQueryHandler<TQuery, PaginatedList<TItem>>
    where TQuery : IPaginatedQuery<TItem>;
