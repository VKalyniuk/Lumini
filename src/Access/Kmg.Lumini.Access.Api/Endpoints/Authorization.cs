using Kmg.Lumini.BuildingBlocks.Api.Endpoints;
using Kmg.Lumini.BuildingBlocks.Api.Identity;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Authorization.Queries;

namespace Kmg.Lumini.Access.Api.Endpoints;

/// <summary>
/// The facts another service's gate asks for on a cache miss, on a resource of its own.
/// </summary>
/// <remarks>
/// <para>
/// As with <see cref="Credentials"/>, the important property is what happens elsewhere:
/// <c>authorization</c> must never be added to the BFF's YARP route table. The ancestry query
/// answers for any organization id, which is safe only while a browser cannot reach it.
/// </para>
/// <para>
/// The Customer, Notifications and LeadGenSearch services forward the token they received, minted for
/// <c>lumini:customer</c>, <c>lumini:notifications</c> or <c>lumini:leadgensearch</c>. Those audiences count here and
/// nowhere else in Access.
/// </para>
/// </remarks>
internal class Authorization : IEndpoint
{
    /// <summary>The audience of the tokens the Customer service forwards.</summary>
    public const string CustomerAudience = "lumini:customer";

    /// <summary>The audience of the tokens the Notifications service forwards.</summary>
    public const string NotificationsAudience = "lumini:notifications";

    /// <summary>The audience of the tokens the LeadGenSearch service forwards.</summary>
    public const string LeadGenSearchAudience = "lumini:leadgensearch";

    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup($"/api/{AuthorizationEndpoints.Resource}")
            .WithMetadata(new AcceptsAudienceAttribute(CustomerAudience))
            .WithMetadata(new AcceptsAudienceAttribute(NotificationsAudience))
            .WithMetadata(new AcceptsAudienceAttribute(LeadGenSearchAudience));

        group.MediateGet<GetCallerContextQuery>(AuthorizationEndpoints.CallerContext);
        group.MediateGet<GetOrganizationAncestryQuery>(AuthorizationEndpoints.OrganizationAncestry);
    }
}
