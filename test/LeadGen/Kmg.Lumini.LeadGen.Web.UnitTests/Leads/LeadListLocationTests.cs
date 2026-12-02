using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Leads;

public class LeadListLocationTests
{
    [Fact]
    public void LeadListLocation_ValidAllowlistedState_RoundTripsCanonicalIntent()
    {
        // Defaults are omitted: every lead, newest first, from the first row is the bare list.
        LeadListLocation.Default.ToRelativeUri().ShouldBe("leads");
        LeadListLocation.Parse("leads", out var bare).ShouldBe(LeadListLocation.Default);
        bare.ShouldBeTrue();

        // Every key, the reference escaped exactly once - literal %, &, +, / and Unicode included.
        var full = new LeadListLocation(LeadStatus.NotInterested, "a b&c+%d/Ł", LeadSortOrder.CreatedOldest, 100);
        full.ToRelativeUri().ShouldBe(
            "leads?status=notInterested&reference=a%20b%26c%2B%25d%2F%C5%81&sort=createdOldest&skip=100");
        LeadListLocation.Parse(full.ToRelativeUri(), out var fullCanonical).ShouldBe(full);
        fullCanonical.ShouldBeTrue();

        // Every status and order token round-trips.
        foreach (var status in Enum.GetValues<LeadStatus>())
        {
            foreach (var order in LeadSortState.Options)
            {
                var location = new LeadListLocation(status, "place-1", order, 50);
                LeadListLocation.Parse(location.ToRelativeUri(), out var canonical).ShouldBe(location);
                canonical.ShouldBeTrue();
            }
        }

        LeadListLocation.Parse("leads?status=reviewing", out _).Status.ShouldBe(LeadStatus.Reviewing);
        LeadListLocation.Parse("leads?status=qualified", out _).Status.ShouldBe(LeadStatus.Qualified);
        LeadListLocation.Parse("leads?status=new", out _).Status.ShouldBe(LeadStatus.New);
        LeadListLocation.Parse("leads?sort=updatedNewest", out _).Sort.ShouldBe(LeadSortOrder.UpdatedNewest);

        // A valid but non-canonical spelling keeps its intent and asks to be replaced: another
        // key order, a spelled-out default, a padded reference, + as a space, leading zeros.
        var reordered = LeadListLocation.Parse("leads?skip=050&sort=createdNewest&reference=+place+1+&status=new", out var reorderedCanonical);
        reordered.ShouldBe(new LeadListLocation(LeadStatus.New, "place 1", LeadSortOrder.CreatedNewest, 50));
        reorderedCanonical.ShouldBeFalse();
        reordered.ToRelativeUri().ShouldBe("leads?status=new&reference=place%201&skip=50");

        LeadListLocation.Parse("leads?skip=0&reference=%20%20", out var defaults).ShouldBe(LeadListLocation.Default);
        defaults.ShouldBeFalse();

        // Decoded once only: an escaped percent stays a literal percent and is escaped again.
        var literal = LeadListLocation.Parse("leads?reference=%2541", out _);
        literal.Reference.ShouldBe("%41");
        literal.ToRelativeUri().ShouldBe("leads?reference=%2541");

        // The longest reference the filter accepts is the longest the address carries.
        var longest = new string('x', LeadReferenceFilterState.ReferenceMaxLength);
        LeadListLocation.Parse($"leads?reference={longest}", out _).Reference.ShouldBe(longest);

        // Apply's intent is the address's intent, from the first row.
        var filters = new LeadReferenceFilterState
        {
            Status = LeadStatus.Qualified,
            Reference = "  place-9 "
        };
        filters.Sort.Order = LeadSortOrder.UpdatedNewest;
        filters.Apply().ShouldBeTrue();
        LeadListLocation.Applied(filters).ShouldBe(
            new LeadListLocation(LeadStatus.Qualified, "place-9", LeadSortOrder.UpdatedNewest, 0));
    }

    [Theory]
    [InlineData("leads?status=new&status=new")]
    [InlineData("leads?status=new&Status=qualified")]
    [InlineData("leads?skip=50&skip=100")]
    [InlineData("leads?reference=a&reference=b")]
    [InlineData("leads?sort=createdOldest&sort=createdOldest")]
    [InlineData("leads?status=New")]
    [InlineData("leads?status=closed")]
    [InlineData("leads?status=")]
    [InlineData("leads?status")]
    [InlineData("leads?sort=random")]
    [InlineData("leads?sort=2")]
    [InlineData("leads?status=new&skip=abc")]
    [InlineData("leads?status=new&skip=-50")]
    [InlineData("leads?status=new&skip=+50")]
    [InlineData("leads?status=new&skip=%2050")]
    [InlineData("leads?status=new&skip=")]
    [InlineData("leads?status=new&skip=25")]
    [InlineData("leads?status=new&skip=99999999999")]
    [InlineData("leads?status=new&skip=2147483600")]
    public void LeadListLocation_InvalidDuplicateOverflowOrOversizedInput_ResetsAllDefaults(string address)
    {
        // Nothing of a rejected address applies, not even its valid keys.
        LeadListLocation.Parse(address, out var canonical).ShouldBe(LeadListLocation.Default);
        canonical.ShouldBeFalse();

        // A reference longer than the filter's bound once trimmed is rejected as a whole too.
        var oversized = new string('x', LeadReferenceFilterState.ReferenceMaxLength + 1);
        LeadListLocation.Parse($"leads?status=qualified&reference={oversized}", out var tooLong).ShouldBe(LeadListLocation.Default);
        tooLong.ShouldBeFalse();
    }

    [Fact]
    public void LeadListLocation_UnknownOrRedirectKeys_RemovesWithoutForwarding()
    {
        var location = LeadListLocation.Parse(
            "leads?returnUrl=https%3A%2F%2Fevil.example&organization=c3000000-0000-0000-0000-000000000002"
            + "&destination=/searches&status=qualified&take=500&&#fragment",
            out var canonical);

        // The list state is kept; nothing else rides the canonical address or the intent.
        location.ShouldBe(new LeadListLocation(LeadStatus.Qualified, null, LeadSortOrder.CreatedNewest, 0));
        canonical.ShouldBeFalse();
        var address = location.ToRelativeUri();
        address.ShouldBe("leads?status=qualified");
        address.ShouldNotContain("evil");
        address.ShouldNotContain("organization");
        address.ShouldNotContain("take");

        // An address of nothing but unknown keys is the bare list.
        LeadListLocation.Parse("leads?returnUrl=%2Fsearches", out var bare).ShouldBe(LeadListLocation.Default);
        bare.ShouldBeFalse();

        // Only the list itself carries list state; a Lead page under it is not the list.
        LeadListLocation.IsList("leads").ShouldBeTrue();
        LeadListLocation.IsList("leads?status=new").ShouldBeTrue();
        LeadListLocation.IsList("leads/new").ShouldBeFalse();
        LeadListLocation.IsList("leads/e2000000-0000-0000-0000-000000000001").ShouldBeFalse();
        LeadListLocation.IsList("searches?status=new").ShouldBeFalse();
    }
}
