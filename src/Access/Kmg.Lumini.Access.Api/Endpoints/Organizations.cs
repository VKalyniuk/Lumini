using Kmg.Lumini.BuildingBlocks.Api.Endpoints;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Organizations.Commands;
using Kmg.Lumini.Access.Sdk.Organizations.Queries;

namespace Kmg.Lumini.Access.Api.Endpoints;

internal class Organizations : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup($"/api/{OrganizationEndpoints.Resource}");

        group.MediateGet<GetOrganizationsQuery>(OrganizationEndpoints.GetList);
        group.MediateGet<GetOrganizationByIdQuery>(OrganizationEndpoints.GetById);
        group.MediatePost<CreateOrganizationCommand>(OrganizationEndpoints.Create);
        group.MediatePut<UpdateOrganizationCommand>(OrganizationEndpoints.Update);
        group.MediateDelete<DeleteOrganizationCommand>(OrganizationEndpoints.Delete);
    }
}
