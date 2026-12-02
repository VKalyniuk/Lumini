using Kmg.Lumini.BuildingBlocks.Api.Endpoints;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery.Commands;
using Microsoft.AspNetCore.Mvc;

namespace Kmg.Lumini.LeadGenSearch.Api.Endpoints;

/// <summary>
/// The searches (spec LG-005): run one and keep it, list the active organization's, read one by
/// id, which source-backed features are available (spec LG-011), look for social profile
/// links on the homepage of one of a search's businesses (spec LG-014), and how much of the
/// search allowance is left (spec LG-016). A search is written once
/// and never changed, so there is no update or delete.
/// </summary>
internal class Searches : IEndpoint
{
    /// <summary>
    /// <see cref="SearchEndpoints.DiscoverSocialProfiles"/> with its route constraints, which the
    /// SDK's client template leaves out.
    /// </summary>
    internal const string DiscoverSocialProfilesRoute = "/{id:guid}/results/{rank:int}/social-discovery";

    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup($"/api/{SearchEndpoints.Resource}");

        group.MediateGet<GetSearchesQuery>(SearchEndpoints.GetList);
        group.MediateGet<GetSearchCapabilitiesQuery>(SearchEndpoints.Capabilities);

        // A literal segment, so routing prefers it over "/{id}"; every answer on this path is
        // marked no-store by SearchAllowanceNoStore, ahead of authentication.
        group.MediateGet<GetSearchAllowanceQuery>(SearchEndpoints.Allowance);
        group.MediateGet<GetSearchByIdQuery>(SearchEndpoints.GetById);
        group.MediatePost<RunSearchCommand>(SearchEndpoints.Run);

        // The guard is added after the ResponseDecorator, so it runs inside it and ahead of the
        // shared binder; the body limit is applied by routing before the body is read.
        group.MediatePost<DiscoverSocialProfilesCommand>(DiscoverSocialProfilesRoute)
            .AddEndpointFilter<SocialDiscoveryRequestGuard>()
            .WithMetadata(new RequestSizeLimitAttribute(SocialDiscoveryRequestGuard.MaxBodyBytes));
    }
}
