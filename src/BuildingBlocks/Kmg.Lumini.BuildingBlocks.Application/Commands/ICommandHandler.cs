using Kmg.Lumini.BuildingBlocks.Sdk.Commands;
using MediatR;

namespace Kmg.Lumini.BuildingBlocks.Application.Commands;

/// <summary>
/// Handles a command that produces no result. A typed alias over MediatR's
/// <see cref="IRequestHandler{TRequest}"/> constrained to <see cref="ICommand"/>,
/// so handlers express intent (command vs. query) rather than the raw MediatR
/// contract, and the request/handler pairing is checked by the type system.
/// </summary>
public interface ICommandHandler<in TCommand> : IRequestHandler<TCommand>
    where TCommand : ICommand;

/// <summary>
/// Handles a command that produces a <typeparamref name="TResult"/> (e.g. the id
/// of a created aggregate). Constrains the request to <see cref="ICommand{TResult}"/>
/// so the handler's result type cannot drift from the command's declared result.
/// </summary>
public interface ICommandHandler<in TCommand, TResult> : IRequestHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>;
