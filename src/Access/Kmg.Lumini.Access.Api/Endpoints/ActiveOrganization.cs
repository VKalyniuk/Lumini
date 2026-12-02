using Kmg.Lumini.BuildingBlocks.Api.Endpoints;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.ActiveOrganizations.Commands;

namespace Kmg.Lumini.Access.Api.Endpoints;

/// <summary>
/// Where the caller stands, on a resource of its own.
/// </summary>
/// <remarks>
/// As with <see cref="Credentials"/>, the important property is what happens elsewhere:
/// <c>active-organization</c> must never be added to the BFF's YARP route table. The BFF sends
/// this switch itself and moves its session only once it is accepted; a proxied route would let
/// a browser move the remembered organization while its session stayed where it was.
/// </remarks>
internal class ActiveOrganization : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup($"/api/{ActiveOrganizationEndpoints.Resource}");

        group.MediatePut<SetActiveOrganizationCommand>(ActiveOrganizationEndpoints.Set);
    }
}
