namespace Kmg.Lumini.BuildingBlocks.Sdk.Models;

public interface IPaginatedList<TData>
{
    public int Skip { get; set; }

    public int Take { get; set; }

    public int TotalCount { get; set; }

    public List<TData> Items { get; set; }
}
