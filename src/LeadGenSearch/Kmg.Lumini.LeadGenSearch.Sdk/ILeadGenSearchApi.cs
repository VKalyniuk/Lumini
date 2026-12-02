using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;

namespace Kmg.Lumini.LeadGenSearch.Sdk;

/// <summary>
/// Marker every LeadGenSearch resource interface derives from, so <c>AddLeadGenSearchSdk</c>
/// registers them all.
/// </summary>
[ServiceAudience("leadgensearch")]
public interface ILeadGenSearchApi : IKmgHttpClient;
