namespace Kmg.Lumini.BuildingBlocks.Sdk.Models;

public class PaginatedList<TData> : IPaginatedList<TData>
{
    public int Skip { get; set; }

    public int Take { get; set; }

    public int TotalCount { get; set; }

    public List<TData> Items { get; set; }

    //For JSON serializer
    public PaginatedList()
    {
        Items = [];
        Skip = 0;
        Take = 0;
        TotalCount = 0;
    }

    private PaginatedList(List<TData> items, int skip, int take, int count)
    {
        Skip = skip;
        Take = take;
        TotalCount = count;
        Items = items;
    }

    public static PaginatedList<TData> Create(List<TData> items, int skip, int take, int count)
    {
        return new PaginatedList<TData>(items, skip, take, count);
    }
}
