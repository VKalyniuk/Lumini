using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGen.Web.Searches.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;
using static Kmg.Lumini.LeadGen.Web.UnitTests.Searches.SocialDiscovery.SocialDiscoveryFixtures;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches.SocialDiscovery;

public class SocialDiscoveryMessagesTests
{
    [Fact]
    public async Task SocialDiscoveryMessages_CandidateProvenanceAndTruncation_AlwaysLabelsUnverifiedScope()
    {
        // Before a check: only the homepage, and nothing found there is verified.
        SocialDiscoveryMessages.ScopeNote.ShouldContain("homepage");
        SocialDiscoveryMessages.ScopeNote.ShouldContain("not verified");

        // Every candidate and the website association are labelled unverified.
        SocialDiscoveryMessages.CandidateLabel.ShouldBe("Link found - not verified");
        SocialDiscoveryMessages.Status(SocialPlatformState.Found).ShouldBe(SocialDiscoveryMessages.CandidateLabel);
        SocialDiscoveryMessages.AssociationNote.ShouldContain("not verified");

        // Provenance is the homepage, kept apart from the provider's credit.
        SocialDiscoveryMessages.ProvenanceNote.ShouldContain("homepage");
        SocialDiscoveryMessages.ProvenanceNote.ShouldContain("not supplied by Google Maps");
        SocialDiscoveryMessages.ProvenanceNote.ShouldNotBe(ProviderAttribution.GoogleMapsText);

        // A truncated list is bounded, never a total.
        var truncated = SocialDiscoveryMessages.Truncated(8);
        truncated.ShouldContain("first 8");
        truncated.ShouldContain("not a count");

        // As a completed answer draws them: every found candidate's name says it is not verified,
        // and only a truncated platform carries the bounded-list note.
        var urls = Enumerable.Range(1, 8).Select(index => $"https://instagram.com/bakery{index}").ToArray();
        var (api, _) = Api(Success(Completed(
            First, 1,
            Found(SocialPlatform.Instagram, urls) with { Truncated = true },
            Found(SocialPlatform.Facebook, "https://facebook.com/bakery", "javascript:alert(1)"),
            NotFound(SocialPlatform.LinkedIn),
            NotFound(SocialPlatform.YouTube))));
        var state = new SocialDiscoveryState(api);
        await state.StartAsync(Request(1));
        var view = state.View(Request(1));

        var instagram = view.Platforms[0];
        instagram.Candidates.Count.ShouldBe(8);
        instagram.TruncationNote.ShouldBe(SocialDiscoveryMessages.Truncated(8));
        instagram.StatusText.ShouldBe(SocialDiscoveryMessages.CandidateLabel);
        instagram.Candidates.ShouldAllBe(link => link.AccessibleName.Contains("not verified"));

        var facebook = view.Platforms[1];
        facebook.TruncationNote.ShouldBeNull();
        facebook.Candidates[0].IsExternal.ShouldBeTrue();
        facebook.Candidates[1].IsExternal.ShouldBeFalse();
        facebook.Candidates[1].Text.ShouldBe(SocialDiscoveryMessages.CandidateUnavailable);

        view.Platforms.Skip(2).ShouldAllBe(platform => platform.TruncationNote == null && platform.StatusText == SocialDiscoveryMessages.StatusNotFound);
        SocialDiscoveryMessages.StatusNotFound.ShouldBe("No link found on the checked homepage");
        view.Explanation.ShouldBe(SocialDiscoveryMessages.AssociationNote);

        // Every client state has its own words.
        Enum.GetValues<SocialPlatformState>().Select(SocialDiscoveryMessages.Status).Distinct().Count()
            .ShouldBe(Enum.GetValues<SocialPlatformState>().Length);
    }
}
