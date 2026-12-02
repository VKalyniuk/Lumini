namespace Kmg.Lumini.BuildingBlocks.Api.DataBinder;

public interface IDataBinder
{
    Task<T> Bind<T>(T model) where T : class, new();
}
