using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class ProviderAttributionTests
{
    private static FoundBusinessDto Business(int rank, IReadOnlyList<PlaceAttributionDto>? attributions) => new(
        rank, $"place-{rank}", $"Bakery {rank}", "bakery", $"Street {rank}", null,
        $"https://bakery{rank}.example", $"https://maps.google.com/?cid={rank}", 4.5, 10, "OPERATIONAL")
    {
        Attributions = attributions
    };

    [Fact]
    public void ProviderAttribution_CheckedMetadata_SelectsGoogleAndAssociatedProviderCredits()
    {
        var first = Business(1, [new PlaceAttributionDto("City Guide", "https://cityguide.example/"), new PlaceAttributionDto("Local Directory", null)]);
        var second = Business(2, [new PlaceAttributionDto("Other Listing", "https://other.example/")]);
        var empty = Business(3, []);

        var credit = ProviderAttribution.For(first);

        // Live content: the Google Maps credit, and this business's own credits in the provider's order.
        credit.Kind.ShouldBe(ProviderCreditKind.Live);
        credit.ShowsGoogleMaps.ShouldBeTrue();
        credit.ShowsProviderContent.ShouldBeTrue();
        credit.Credits.ShouldBe(
        [
            new SearchLink("City Guide", "https://cityguide.example/", "City Guide (opens in a new tab)"),
            new SearchLink("Local Directory", null, "Local Directory")
        ]);

        // Never another business's credit.
        ProviderAttribution.For(second).Credits.Select(c => c.Text).ShouldBe(["Other Listing"]);

        // A checked empty collection: Google credit, no invented third-party entry.
        var none = ProviderAttribution.For(empty);
        none.ShowsGoogleMaps.ShouldBeTrue();
        none.Credits.ShouldBeEmpty();
        ProviderAttribution.GoogleMapsText.ShouldBe("Google Maps");
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("//evil.example/x")]
    [InlineData("cityguide.example")]
    [InlineData(" https://cityguide.example")]
    [InlineData("")]
    public void ProviderAttribution_UnsafeUri_KeepsPlainProviderNameWithoutLink(string uri)
    {
        var credit = ProviderAttribution.For(Business(1, [new PlaceAttributionDto("<b>City Guide</b>", uri)]));

        credit.Kind.ShouldBe(ProviderCreditKind.Live);
        var only = credit.Credits.ShouldHaveSingleItem();

        // The name exactly as given, as text Razor encodes; no link, no repaired destination.
        only.Text.ShouldBe("<b>City Guide</b>");
        only.Href.ShouldBeNull();
        only.IsExternal.ShouldBeFalse();
        only.AccessibleName.ShouldBe("<b>City Guide</b>");
    }

    [Fact]
    public void ProviderAttribution_NullMetadataOrNamelessEntry_UsesReferenceFallback()
    {
        // An older producer: whether credit is owed is unknown.
        ProviderAttribution.For(Business(1, null)).ShouldBe(ProviderCredit.ReferenceOnly);

        // An entry without a usable name suppresses the whole business's provider content.
        foreach (var nameless in new[] { "", "   ", null! })
        {
            var credit = ProviderAttribution.For(Business(2, [new PlaceAttributionDto("City Guide", "https://cityguide.example/"), new PlaceAttributionDto(nameless, "https://x.example/")]));

            credit.Kind.ShouldBe(ProviderCreditKind.ReferenceOnly);
            credit.ShowsProviderContent.ShouldBeFalse();
            credit.ShowsGoogleMaps.ShouldBeFalse();
            credit.Credits.ShouldBeEmpty();
        }

        ProviderAttribution.For(ContentSource.Provider, null).ShouldBe(ProviderCredit.ReferenceOnly);
    }

    [Theory]
    [InlineData(ContentSource.User)]
    [InlineData(ContentSource.Website)]
    public void ProviderAttribution_UserOrWebsiteContent_DoesNotClaimGoogleProvenance(ContentSource source)
    {
        // Even next to a business with checked provider metadata.
        var business = Business(1, [new PlaceAttributionDto("City Guide", "https://cityguide.example/")]);

        var credit = ProviderAttribution.For(source, business);

        credit.ShouldBe(ProviderCredit.NotProviderContent);
        credit.ShowsGoogleMaps.ShouldBeFalse();
        credit.ShowsProviderContent.ShouldBeFalse();
        credit.Credits.ShouldBeEmpty();
    }
}
