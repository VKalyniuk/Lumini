using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;

namespace Kmg.Lumini.LeadGenSearch.Application.Searches;

/// <summary>
/// Answers which source-backed features are available now, as the effective switches of the
/// <see cref="ISourceUsagePolicy"/> and nothing of the configuration behind them (spec LG-011,
/// rule 2).
/// </summary>
internal sealed class GetCapabilities(ISourceUsagePolicy sourceUsage) : IQueryHandler<GetSearchCapabilitiesQuery, SearchCapabilitiesDto>
{
    public Task<SearchCapabilitiesDto> Handle(GetSearchCapabilitiesQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(new SearchCapabilitiesDto
        {
            CanRunSearch = sourceUsage.CanRunSearch,
            CanTransformLiveResults = sourceUsage.CanTransformLiveResults,
            CanDiscoverSocialProfiles = sourceUsage.CanDiscoverSocialProfiles,
        });
}
