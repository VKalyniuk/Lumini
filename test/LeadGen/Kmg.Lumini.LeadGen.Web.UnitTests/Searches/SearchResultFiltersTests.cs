using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class SearchResultFiltersTests
{
    private static FoundBusinessDto Business(
        string name = "Bakery", string? address = "Main Street 1", string? phone = null, string? website = null, double? rating = null) =>
        new(1, "place-1", name, "bakery", address, phone, website, "https://maps.example/1", rating, null, "OPERATIONAL")
        {
            Attributions = []
        };

    [Fact]
    public void SearchResultFilters_TextAndNullAddress_UsesTrimmedOrdinalContains()
    {
        var filters = new SearchResultFilters();
        var business = Business(name: "Lviv BAKERY House", address: "Rynok Square 5");

        // Empty text matches every row, a missing address included.
        filters.Matches(business).ShouldBeTrue();
        filters.Matches(Business(address: null)).ShouldBeTrue();

        // Trimmed, ordinal and case-insensitive.
        filters.Name = "  bakery ";
        filters.Matches(business).ShouldBeTrue();
        filters.Name = "BaKeRy hOuSe";
        filters.Matches(business).ShouldBeTrue();
        filters.Name = "pastry";
        filters.Matches(business).ShouldBeFalse();

        // No accent or culture folding: an accented filter does not match unaccented text.
        filters.Name = "bakéry";
        filters.Matches(business).ShouldBeFalse();

        // A blank filter is no filter; null from a binding is treated as empty.
        filters.Name = "   ";
        filters.Matches(business).ShouldBeTrue();
        filters.Name = null!;
        filters.Name.ShouldBe(string.Empty);

        // Address is independent; a missing address never matches a nonempty filter.
        filters.Address = " square ";
        filters.Matches(business).ShouldBeTrue();
        filters.Matches(Business(address: null)).ShouldBeFalse();

        // Both filters combine.
        filters.Name = "bakery";
        filters.Address = "market";
        filters.Matches(business).ShouldBeFalse();
    }

    [Fact]
    public void SearchResultFilters_ContactPresence_DistinguishesSuppliedFromVerified()
    {
        var filters = new SearchResultFilters();
        var supplied = Business(website: "https://bakery.example", phone: "+380 32 000 0000");
        var invalidWebsite = Business(website: "not a link at all");
        var blank = Business(website: "   ", phone: " ");
        var missing = Business();

        filters.Website = ContactFilter.Available;
        filters.Matches(supplied).ShouldBeTrue();
        // Supplied text that is no working link still counts as supplied: nothing is checked.
        SearchLinks.Safe(invalidWebsite.WebsiteUrl).ShouldBeNull();
        filters.Matches(invalidWebsite).ShouldBeTrue();
        filters.Matches(blank).ShouldBeFalse();
        filters.Matches(missing).ShouldBeFalse();

        filters.Website = ContactFilter.NotSupplied;
        filters.Matches(supplied).ShouldBeFalse();
        filters.Matches(invalidWebsite).ShouldBeFalse();
        filters.Matches(blank).ShouldBeTrue();
        filters.Matches(missing).ShouldBeTrue();

        filters.Website = ContactFilter.Any;
        filters.Phone = ContactFilter.Available;
        filters.Matches(supplied).ShouldBeTrue();
        filters.Matches(blank).ShouldBeFalse();
        filters.Phone = ContactFilter.NotSupplied;
        filters.Matches(supplied).ShouldBeFalse();
        filters.Matches(missing).ShouldBeTrue();

        // Not supplied is explained as missing from this response, never absent in the world.
        SearchMessages.ContactFilterOption(ContactFilter.NotSupplied).ShouldBe("Not supplied");
        SearchMessages.ContactPresenceNote.ShouldContain("did not include one, not that the business has none");
        SearchMessages.ContactPresenceNote.ShouldContain("not checked");
    }

    [Fact]
    public void SearchResultFilters_RatingBoundaryInvalidOrMissing_UsesLastValidPredicate()
    {
        var filters = new SearchResultFilters();
        var low = Business(rating: 1.0);
        var high = Business(rating: 5.0);
        var middle = Business(rating: 4.2);
        var unrated = Business();

        // The bounds are inclusive.
        filters.SetMinimumRating("1.0").ShouldBeTrue();
        filters.MinimumRating.ShouldBe(1.0m);
        filters.Matches(low).ShouldBeTrue();
        // A set minimum excludes a row without a rating.
        filters.Matches(unrated).ShouldBeFalse();

        filters.SetMinimumRating(" 5 ").ShouldBeTrue();
        filters.Matches(high).ShouldBeTrue();
        filters.Matches(middle).ShouldBeFalse();

        filters.SetMinimumRating("4.2").ShouldBeTrue();
        filters.Matches(middle).ShouldBeTrue();
        filters.RatingError.ShouldBeNull();

        // Invalid text or range shows why and keeps the last valid minimum.
        foreach (var invalid in new[] { "0.9", "5.1", "four", "4,5", "-3", "1e1" })
        {
            filters.SetMinimumRating(invalid).ShouldBeFalse();
            filters.RatingError.ShouldBe(SearchMessages.MinimumRatingInvalid);
            filters.MinimumRatingText.ShouldBe(invalid);
            filters.MinimumRating.ShouldBe(4.2m);
            filters.Matches(middle).ShouldBeTrue();
            filters.Matches(low).ShouldBeFalse();
            filters.IsEmpty.ShouldBeFalse();
        }

        // Blank removes the minimum.
        filters.SetMinimumRating("  ").ShouldBeTrue();
        filters.MinimumRating.ShouldBeNull();
        filters.RatingError.ShouldBeNull();
        filters.Matches(unrated).ShouldBeTrue();
        filters.IsEmpty.ShouldBeTrue();
    }
}
