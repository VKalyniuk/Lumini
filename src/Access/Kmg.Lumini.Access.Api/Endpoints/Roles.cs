using Kmg.Lumini.BuildingBlocks.Api.Endpoints;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Roles.Commands;
using Kmg.Lumini.Access.Sdk.Roles.Queries;

namespace Kmg.Lumini.Access.Api.Endpoints;

internal class Roles : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup($"/api/{RoleEndpoints.Resource}");

        group.MediateGet<GetEntityTypeAccessesQuery>(RoleEndpoints.GetEntityTypeAccesses);
        group.MediateGet<GetRolesQuery>(RoleEndpoints.GetList);
        group.MediateGet<GetRoleByIdQuery>(RoleEndpoints.GetById);
        group.MediatePost<CreateRoleCommand>(RoleEndpoints.Create);
        group.MediatePut<UpdateRoleCommand>(RoleEndpoints.Update);
        group.MediateDelete<DeleteRoleCommand>(RoleEndpoints.Delete);
    }
}
