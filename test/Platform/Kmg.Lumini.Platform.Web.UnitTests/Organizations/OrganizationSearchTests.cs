using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Users.Queries;
using Kmg.Lumini.Platform.Web.Organizations;

namespace Kmg.Lumini.Platform.Web.UnitTests.Organizations;

// What the switcher's search sends, and which answer it keeps. Answers are ordered with
// TaskCompletionSource, not with a clock.
public class OrganizationSearchTests
{
    // The id is derived from the name, so every run builds the same hits.
    private static OrganizationSearchHitDto Hit(string name) =>
        new(new Guid(System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(name))), name, 2, ["Acme"]);

    private static Result<PaginatedList<OrganizationSearchHitDto>> Page(int total, params OrganizationSearchHitDto[] hits) =>
        Result<PaginatedList<OrganizationSearchHitDto>>.Success(PaginatedList<OrganizationSearchHitDto>.Create([.. hits], 0, 50, total));

    private static IUserApi Answering(Result<PaginatedList<OrganizationSearchHitDto>> answer)
    {
        var users = Substitute.For<IUserApi>();
        users.SearchReachableOrganizationsAsync(Arg.Any<SearchReachableOrganizationsQuery>(), Arg.Any<CancellationToken>())
            .Returns(answer);
        return users;
    }

    [Fact]
    public async Task OrganizationSearch_SearchAsync_BelowTheMinimumLength_AsksNothingAndClearsTheHits()
    {
        var users = Answering(Page(1, Hit("Acme")));
        var search = new OrganizationSearch(users);
        await search.SearchAsync("acme", TestContext.Current.CancellationToken);

        await search.SearchAsync(" a ", TestContext.Current.CancellationToken);

        search.Hits.ShouldBeEmpty();
        search.IsSearching.ShouldBeTrue();
        await users.Received(1).SearchReachableOrganizationsAsync(Arg.Any<SearchReachableOrganizationsQuery>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task OrganizationSearch_SearchAsync_ReturnsTheServicesHits()
    {
        var acme = Hit("Acme");
        var users = Answering(Page(1, acme));
        var search = new OrganizationSearch(users);

        await search.SearchAsync("  acm ", TestContext.Current.CancellationToken);

        search.Hits.ShouldBe([acme]);
        await users.Received(1).SearchReachableOrganizationsAsync(
            Arg.Is<SearchReachableOrganizationsQuery>(query => query.Search == "acm"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task OrganizationSearch_SearchAsync_WhenAnOlderAnswerArrivesLast_KeepsTheNewerHits()
    {
        var older = new TaskCompletionSource<Result<PaginatedList<OrganizationSearchHitDto>>>();
        var newer = new TaskCompletionSource<Result<PaginatedList<OrganizationSearchHitDto>>>();
        var users = Substitute.For<IUserApi>();
        users.SearchReachableOrganizationsAsync(Arg.Is<SearchReachableOrganizationsQuery>(query => query.Search == "ac"), Arg.Any<CancellationToken>())
            .Returns(older.Task);
        users.SearchReachableOrganizationsAsync(Arg.Is<SearchReachableOrganizationsQuery>(query => query.Search == "acm"), Arg.Any<CancellationToken>())
            .Returns(newer.Task);
        var search = new OrganizationSearch(users);
        var acme = Hit("Acme");

        var first = search.SearchAsync("ac", TestContext.Current.CancellationToken);
        var second = search.SearchAsync("acm", TestContext.Current.CancellationToken);
        newer.SetResult(Page(1, acme));
        await second;
        older.SetResult(Page(2, Hit("Acme"), Hit("Macro")));
        await first;

        search.Hits.ShouldBe([acme]);
        search.Term.ShouldBe("acm");
    }

    [Fact]
    public async Task OrganizationSearch_SearchAsync_WhenTheTotalExceedsThePage_SaysThereAreMore()
    {
        var search = new OrganizationSearch(Answering(Page(51, Hit("Acme"))));

        await search.SearchAsync("acme", TestContext.Current.CancellationToken);

        search.HasMore.ShouldBeTrue();
    }

    [Fact]
    public async Task OrganizationSearch_SearchAsync_WhenTheTotalFitsThePage_SaysNoMore()
    {
        var search = new OrganizationSearch(Answering(Page(1, Hit("Acme"))));

        await search.SearchAsync("acme", TestContext.Current.CancellationToken);

        search.HasMore.ShouldBeFalse();
    }

    [Fact]
    public async Task OrganizationSearch_Clear_EndsTheSearch()
    {
        var search = new OrganizationSearch(Answering(Page(1, Hit("Acme"))));
        await search.SearchAsync("acme", TestContext.Current.CancellationToken);

        search.Clear();

        search.IsSearching.ShouldBeFalse();
        search.Hits.ShouldBeEmpty();
    }

    private static async Task<(OrganizationSearch Search, OrganizationSearchHitDto[] Hits)> ThreeHits()
    {
        OrganizationSearchHitDto[] hits = [Hit("Acme"), Hit("Acme Belgium"), Hit("Acme Netherlands")];
        var search = new OrganizationSearch(Answering(Page(3, hits)));
        await search.SearchAsync("acme", TestContext.Current.CancellationToken);
        return (search, hits);
    }

    [Fact]
    public async Task OrganizationSearch_HandleKey_ArrowDownFromTheField_FocusesTheFirstHit()
    {
        var (search, hits) = await ThreeHits();

        search.HandleKey("ArrowDown").ShouldBeTrue();

        search.FocusedHit.ShouldBe(hits[0]);
        search.FocusField.ShouldBeFalse();
    }

    [Fact]
    public async Task OrganizationSearch_HandleKey_ArrowDownOnTheLastHit_StaysPut()
    {
        var (search, hits) = await ThreeHits();
        search.HandleKey("ArrowDown");
        search.HandleKey("End");

        search.HandleKey("ArrowDown").ShouldBeTrue();

        search.FocusedHit.ShouldBe(hits[2]);
    }

    [Fact]
    public async Task OrganizationSearch_HandleKey_ArrowUpOnTheFirstHit_ReturnsFocusToTheField()
    {
        var (search, _) = await ThreeHits();
        search.HandleKey("ArrowDown");

        search.HandleKey("ArrowUp").ShouldBeTrue();

        search.FocusField.ShouldBeTrue();
        search.FocusedHit.ShouldBeNull();
    }

    [Fact]
    public async Task OrganizationSearch_HandleKey_HomeAndEnd_FocusTheFirstAndLastHit()
    {
        var (search, hits) = await ThreeHits();
        search.HandleKey("ArrowDown");

        search.HandleKey("End");
        search.FocusedHit.ShouldBe(hits[2]);

        search.HandleKey("Home");
        search.FocusedHit.ShouldBe(hits[0]);
    }

    [Fact]
    public async Task OrganizationSearch_HandleKey_Enter_ChoosesTheFocusedHit()
    {
        var (search, hits) = await ThreeHits();
        OrganizationSearchHitDto? chosen = null;
        search.Chosen += hit => chosen = hit;
        search.HandleKey("ArrowDown");
        search.HandleKey("ArrowDown");

        search.HandleKey("Enter").ShouldBeTrue();

        chosen.ShouldBe(hits[1]);
    }

    [Fact]
    public async Task OrganizationSearch_HandleKey_WithNoHits_IsNotHandled()
    {
        var search = new OrganizationSearch(Answering(Page(0)));
        await search.SearchAsync("zz", TestContext.Current.CancellationToken);

        search.HandleKey("ArrowDown").ShouldBeFalse();
        search.HandleKey("Enter").ShouldBeFalse();
    }
}
