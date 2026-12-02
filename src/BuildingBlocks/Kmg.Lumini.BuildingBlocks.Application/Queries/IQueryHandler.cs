using Kmg.Lumini.BuildingBlocks.Sdk.Queries;
using MediatR;

namespace Kmg.Lumini.BuildingBlocks.Application.Queries;

/// <summary>
/// Handles a query that returns a <typeparamref name="TResult"/>. A typed alias
/// over MediatR's <see cref="IRequestHandler{TRequest, TResponse}"/> constrained
/// to <see cref="IQuery{TResult}"/>, so the handler's response type is bound to
/// the query's declared result — a mismatch is a compile error here rather than a
/// runtime handler-resolution failure.
/// </summary>
public interface IQueryHandler<in TQuery, TResult> : IRequestHandler<TQuery, TResult>
    where TQuery : IQuery<TResult>;
