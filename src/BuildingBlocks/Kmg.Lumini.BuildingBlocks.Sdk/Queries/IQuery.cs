using MediatR;

namespace Kmg.Lumini.BuildingBlocks.Sdk.Queries;

public interface IQuery<out TResult> : IRequest<TResult>, IBaseQuery
{
}