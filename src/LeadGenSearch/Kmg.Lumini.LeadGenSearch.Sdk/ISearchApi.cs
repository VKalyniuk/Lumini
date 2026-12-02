using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery.Commands;
using Refit;

namespace Kmg.Lumini.LeadGenSearch.Sdk;

[RestResource(SearchEndpoints.Resource)]
public interface ISearchApi : ILeadGenSearchApi
{
    [Get(SearchEndpoints.GetList)]
    Task<Result<PaginatedList<SearchSummaryDto>>> GetListAsync([Query] GetSearchesQuery query, CancellationToken cancellationToken = default);

    [Get(SearchEndpoints.GetById)]
    Task<Result<SearchDto?>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    [Post(SearchEndpoints.Run)]
    Task<Result<SearchRunDto>> RunAsync([Body] RunSearchCommand command, CancellationToken cancellationToken = default);

    [Get(SearchEndpoints.Capabilities)]
    Task<Result<SearchCapabilitiesDto>> GetCapabilitiesAsync(CancellationToken cancellationToken = default);

    [Get(SearchEndpoints.Allowance)]
    Task<Result<SearchAllowanceDto>> GetAllowanceAsync(CancellationToken cancellationToken = default);

    [Post(SearchEndpoints.DiscoverSocialProfiles)]
    Task<Result<SocialDiscoveryDto>> DiscoverSocialProfilesAsync(Guid id, int rank, [Body] DiscoverSocialProfilesCommand command, CancellationToken cancellationToken = default);
}

public static class SearchEndpoints
{
    public const string Resource = "searches";

    public const string GetList = "";

    public const string GetById = "/{id}";

    public const string Run = "";

    public const string Capabilities = "/capabilities";

    public const string Allowance = "/allowance";

    public const string DiscoverSocialProfiles = "/{id}/results/{rank}/social-discovery";
}
