using Microsoft.AspNetCore.Routing;

namespace Kmg.Lumini.BuildingBlocks.Api.Endpoints;

public interface IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder);
}
