using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests.Sources;

public class SourceUsagePolicyTests
{
    private static SourceUsagePolicy Policy(params (string Key, string Value)[] values) =>
        new(SourceUsageOptions.Read(new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(value => new KeyValuePair<string, string?>(value.Key, value.Value)))
            .Build()), new SocialDiscoveryOptions());

    [Fact]
    public void SourceUsagePolicy_MissingOrDisabledSettings_DisablesEffectiveCapabilities()
    {
        // No section at all: nothing has been recorded as permitted.
        var missing = Policy();
        missing.CanRunSearch.ShouldBeFalse();
        missing.CanTransformLiveResults.ShouldBeFalse();

        // Both switches explicitly off.
        var disabled = Policy(
            ("LeadGenSources:GooglePlacesEnabled", "false"),
            ("LeadGenSources:GooglePlacesLocalTransformsEnabled", "false"));
        disabled.CanRunSearch.ShouldBeFalse();
        disabled.CanTransformLiveResults.ShouldBeFalse();

        // Transforms on without the source itself is not effective.
        var transformsOnly = Policy(("LeadGenSources:GooglePlacesLocalTransformsEnabled", "true"));
        transformsOnly.CanRunSearch.ShouldBeFalse();
        transformsOnly.CanTransformLiveResults.ShouldBeFalse();

        // The source on leaves transforms off until they are switched on too.
        var sourceOnly = Policy(("LeadGenSources:GooglePlacesEnabled", "true"));
        sourceOnly.CanRunSearch.ShouldBeTrue();
        sourceOnly.CanTransformLiveResults.ShouldBeFalse();

        var both = Policy(
            ("LeadGenSources:GooglePlacesEnabled", "true"),
            ("LeadGenSources:GooglePlacesLocalTransformsEnabled", "true"));
        both.CanRunSearch.ShouldBeTrue();
        both.CanTransformLiveResults.ShouldBeTrue();
    }
}
