using Kmg.Lumini.BuildingBlocks.Sdk.Models;

namespace Kmg.Lumini.BuildingBlocks.Sdk.Queries;

public interface IPaginatedQuery<TResult> : IQuery<PaginatedList<TResult>>
{
    public int Skip { get; set; }

    public int Take { get; set; }
}
