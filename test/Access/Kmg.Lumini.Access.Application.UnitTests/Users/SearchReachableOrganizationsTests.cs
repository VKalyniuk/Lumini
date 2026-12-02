using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Users.Queries;
using static Kmg.Lumini.Access.Application.UnitTests.Users.ReachFixture;

namespace Kmg.Lumini.Access.Application.UnitTests.Users;

// The switcher's search runs on the server over the whole reach, so a lazily loaded tree does not
// limit what can be found, and it finds nothing the caller could not switch to.
public class SearchReachableOrganizationsTests
{
    private static Task<PaginatedList<OrganizationSearchHitDto>> Search(IReadDb db, SearchReachableOrganizationsQuery query) =>
        new SearchReachableOrganizations(db, Scope(db)).Handle(query, CancellationToken.None);

    private static async Task<List<OrganizationSearchHitDto>> Search(IReadDb db, string term) =>
        (await Search(db, new SearchReachableOrganizationsQuery { Search = term })).Items;

    [Fact]
    public async Task SearchReachableOrganizations_MatchesANameFragmentIgnoringCase()
    {
        var hits = await Search(Tree(Member(Acme)), "NETHER");

        hits.Select(hit => hit.Id).ShouldBe([AcmeNetherlands]);
    }

    [Fact]
    public async Task SearchReachableOrganizations_ExcludesMatchesOutsideReach()
    {
        // "Globex" and "Globex Labs" exist, but Dana reaches only Acme.
        var hits = await Search(Tree(Member(Acme)), "globex");

        hits.ShouldBeEmpty();
    }

    [Fact]
    public async Task SearchReachableOrganizations_ReturnsEachHitWithItsPathInsideReach()
    {
        var hits = await Search(Tree(Member(Acme)), "amster");

        hits.Single().Path.ShouldBe(["Acme", "Acme Netherlands"]);
    }

    [Fact]
    public async Task SearchReachableOrganizations_WithABlankTerm_ReturnsEmpty()
    {
        var page = await Search(Tree(Member(ReachFixture.Platform)), new SearchReachableOrganizationsQuery { Search = "   " });

        page.Items.ShouldBeEmpty();
        page.TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task SearchReachableOrganizations_OrdersByLevelThenName()
    {
        var hits = await Search(Tree(Member(ReachFixture.Platform)), "a");

        hits.Select(hit => hit.Name).ShouldBe(["Platform", "Acme", "Acme Belgium", "Acme Netherlands", "Globex Labs", "Amsterdam"]);
    }

    [Fact]
    public async Task SearchReachableOrganizations_PagesBySkipAndTake()
    {
        var page = await Search(Tree(Member(Acme)), new SearchReachableOrganizationsQuery { Search = "acme", Skip = 1, Take = 1 });

        page.Items.Select(hit => hit.Id).ShouldBe([AcmeBelgium]);
        page.TotalCount.ShouldBe(3);
    }
}
