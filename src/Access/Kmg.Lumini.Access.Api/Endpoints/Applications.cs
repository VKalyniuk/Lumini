using Kmg.Lumini.BuildingBlocks.Api.Endpoints;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Applications.Commands;
using Kmg.Lumini.Access.Sdk.Applications.Queries;

namespace Kmg.Lumini.Access.Api.Endpoints;

internal class Applications : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup($"/api/{ApplicationEndpoints.Resource}");

        group.MediateGet<GetApplicationTypesQuery>(ApplicationEndpoints.GetTypes);
        group.MediateGet<GetApplicationsQuery>(ApplicationEndpoints.GetList);
        group.MediateGet<GetApplicationByIdQuery>(ApplicationEndpoints.GetById);
        group.MediateGet<GetApplicationExistsQuery>(ApplicationEndpoints.Exists);
        group.MediatePost<CreateApplicationCommand>(ApplicationEndpoints.Create);
        group.MediatePut<UpdateApplicationCommand>(ApplicationEndpoints.Update);
        group.MediateDelete<DeleteApplicationCommand>(ApplicationEndpoints.Delete);
    }
}
