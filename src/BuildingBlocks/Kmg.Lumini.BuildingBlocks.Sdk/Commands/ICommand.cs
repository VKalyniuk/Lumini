using MediatR;

namespace Kmg.Lumini.BuildingBlocks.Sdk.Commands;

public interface ICommand : IRequest, IBaseCommand
{
}

public interface ICommand<out TResult> : IRequest<TResult>, IBaseCommand
{
}