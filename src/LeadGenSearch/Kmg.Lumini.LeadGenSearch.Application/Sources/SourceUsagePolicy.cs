using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;

namespace Kmg.Lumini.LeadGenSearch.Application.Sources;

/// <summary>
/// The source capabilities the configured <see cref="SourceUsageOptions"/> and
/// <see cref="SocialDiscoveryOptions"/> allow.
/// </summary>
/// <remarks>
/// The social discovery options are registered by Infrastructure, so this policy is resolved only
/// once both layers are composed (spec LG-014, Contracts).
/// </remarks>
public sealed class SourceUsagePolicy(SourceUsageOptions options, SocialDiscoveryOptions socialDiscovery) : ISourceUsagePolicy
{
    public bool CanRunSearch => options.GooglePlacesEnabled;

    public bool CanTransformLiveResults => options.GooglePlacesEnabled && options.GooglePlacesLocalTransformsEnabled;

    public bool CanDiscoverSocialProfiles =>
        options.GooglePlacesEnabled && socialDiscovery.Enabled && socialDiscovery.AllowedOrigins.Length > 0;
}
