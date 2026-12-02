using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Users.Queries;
using static Kmg.Lumini.Access.Application.UnitTests.Users.ReachFixture;

namespace Kmg.Lumini.Access.Application.UnitTests.Users;

// One level of the switcher's tree at a time. The roots are where reach begins, one per
// membership that no other membership lies above; below a root, a node's children.
public class GetReachableOrganizationChildrenTests
{
    private static async Task<List<OrganizationNodeDto>> Children(IReadDb db, GetReachableOrganizationChildrenQuery? query = null) =>
        await Children(db, Scope(db), query);

    private static async Task<List<OrganizationNodeDto>> Children(
        IReadDb db,
        ICallerScope scope,
        GetReachableOrganizationChildrenQuery? query = null)
    {
        var page = await new GetReachableOrganizationChildren(db, scope)
            .Handle(query ?? new GetReachableOrganizationChildrenQuery(), CancellationToken.None);

        return page.Items;
    }

    [Fact]
    public async Task GetReachableOrganizationChildren_WithNoParent_ReturnsTheRootsOfReach()
    {
        var db = Tree();
        var roots = await Children(db, Reaching(db, Acme, Globex));

        roots.Select(node => node.Id).ShouldBe([Acme, Globex]);
    }

    [Fact]
    public async Task GetReachableOrganizationChildren_WithNoParent_CollapsesAMembershipNestedInAnother()
    {
        // Acme Netherlands is a membership of its own, but it lies inside Acme's subtree.
        var db = Tree();
        var roots = await Children(db, Reaching(db, Acme, AcmeNetherlands));

        roots.Select(node => node.Id).ShouldBe([Acme]);
    }

    [Fact]
    public async Task GetReachableOrganizationChildren_WithNoParent_OrdersByLevelThenName()
    {
        var db = Tree();
        var roots = await Children(db, Reaching(db, Initech, AcmeNetherlands, Globex));

        roots.Select(node => node.Name).ShouldBe(["Globex", "Initech", "Acme Netherlands"]);
    }

    [Fact]
    public async Task GetReachableOrganizationChildren_WithNoParent_AnswersTheRootsWithNoParent()
    {
        var db = Tree();
        var roots = await Children(db, Reaching(db, Acme, Globex));

        roots.ShouldAllBe(node => node.ParentId == null);
    }

    [Fact]
    public async Task GetReachableOrganizationChildren_ForAReachedParent_ReturnsItsDirectChildrenByName()
    {
        var children = await Children(
            Tree(Member(Acme)),
            new GetReachableOrganizationChildrenQuery { ParentId = Acme });

        children.Select(node => node.Name).ShouldBe(["Acme Belgium", "Acme Netherlands"]);
        children.ShouldAllBe(node => node.ParentId == Acme);
    }

    [Fact]
    public async Task GetReachableOrganizationChildren_MarksWhetherEachNodeHasChildren()
    {
        var children = await Children(
            Tree(Member(Acme)),
            new GetReachableOrganizationChildrenQuery { ParentId = Acme });

        children.Single(node => node.Id == AcmeNetherlands).HasChildren.ShouldBeTrue();
        children.Single(node => node.Id == AcmeBelgium).HasChildren.ShouldBeFalse();
    }

    [Fact]
    public async Task GetReachableOrganizationChildren_PagesBySkipAndTake()
    {
        var db = Tree();

        var page = await new GetReachableOrganizationChildren(db, Reaching(db, Acme, Globex, Initech))
            .Handle(new GetReachableOrganizationChildrenQuery { Skip = 1, Take = 1 }, CancellationToken.None);

        page.Items.Select(node => node.Id).ShouldBe([Globex]);
        page.TotalCount.ShouldBe(3);
    }

    // Sixty children of Initech, "Initech 01" to "Initech 60", which sort in that order.
    private static (Guid Id, string Name, Guid Parent)[] Many(Guid parent) =>
        Enumerable.Range(1, 60)
            .Select(i => (new Guid($"0c100000-0000-0000-0000-{i:D12}"), $"Initech {i:D2}", parent))
            .ToArray();

    private static Guid Nth(int i) => new($"0c100000-0000-0000-0000-{i:D12}");

    [Fact]
    public async Task GetReachableOrganizationChildren_WithAnIncludedChildBeyondThePage_ExtendsThePageToIt()
    {
        var db = Tree([Member(Initech)], Many(Initech));

        var page = await new GetReachableOrganizationChildren(db, Scope(db)).Handle(
            new GetReachableOrganizationChildrenQuery { ParentId = Initech, Include = Nth(55) },
            CancellationToken.None);

        page.Items.Count.ShouldBe(55);
        page.Items[^1].Id.ShouldBe(Nth(55));
        page.Take.ShouldBe(55);
    }

    [Fact]
    public async Task GetReachableOrganizationChildren_WithAnIncludedChildWithinThePage_ReturnsTheUsualPage()
    {
        var db = Tree([Member(Initech)], Many(Initech));

        var page = await new GetReachableOrganizationChildren(db, Scope(db)).Handle(
            new GetReachableOrganizationChildrenQuery { ParentId = Initech, Include = Nth(10) },
            CancellationToken.None);

        page.Items.Count.ShouldBe(50);
    }

    [Fact]
    public async Task GetReachableOrganizationChildren_WithAnIncludedIdThatIsNotAChild_ReturnsTheUsualPage()
    {
        // Amsterdam exists, but not under Initech: ignored, not refused.
        var db = Tree([Member(Initech), Member(Acme)], Many(Initech));

        var page = await new GetReachableOrganizationChildren(db, Scope(db)).Handle(
            new GetReachableOrganizationChildrenQuery { ParentId = Initech, Include = Amsterdam },
            CancellationToken.None);

        page.Items.Count.ShouldBe(50);
        page.Take.ShouldBe(50);
    }

    [Fact]
    public async Task GetReachableOrganizationChildren_WithAnIncludedRootBeyondThePage_ExtendsThePageToIt()
    {
        // Sixty memberships, one in each of Initech's children: sixty roots.
        var many = Many(Initech);
        var db = Tree([], many);

        var page = await new GetReachableOrganizationChildren(db, Reaching(db, many.Select(organization => organization.Id).ToArray())).Handle(
            new GetReachableOrganizationChildrenQuery { Include = Nth(58) },
            CancellationToken.None);

        page.Items.Count.ShouldBe(58);
        page.Items[^1].Id.ShouldBe(Nth(58));
    }

    [Fact]
    public async Task GetReachableOrganizationChildren_ForAParentOutsideReach_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => Children(
            Tree(Member(Acme)),
            new GetReachableOrganizationChildrenQuery { ParentId = Globex }));
    }

    [Fact]
    public async Task GetReachableOrganizationChildren_ForAnUnknownParent_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => Children(
            Tree(Member(Acme)),
            new GetReachableOrganizationChildrenQuery { ParentId = Unknown }));
    }

    [Fact]
    public async Task GetReachableOrganizationChildren_ExcludesOrganizationsReachedOnlyInAnotherApplication()
    {
        var roots = await Children(Tree(Member(Acme), Member(Globex, BillingApp)));

        roots.Select(node => node.Id).ShouldBe([Acme]);
    }

    [Fact]
    public async Task GetReachableOrganizationChildren_WithNoMembership_ReturnsEmpty()
    {
        (await Children(Tree())).ShouldBeEmpty();
    }

    [Fact]
    public async Task GetReachableOrganizationChildren_WithNoGrants_StillAnswers()
    {
        // Dana holds no role at all. The gate lets the query through, and the handler answers.
        var db = Tree(Member(Acme));
        var authorizer = Authorizer(db);

        await Should.NotThrowAsync(() => authorizer.AuthorizeAsync(new GetReachableOrganizationChildrenQuery()));
        (await Children(db)).ShouldNotBeEmpty();
    }

    // One membership per application: reach has exactly one root, the membership itself.
    [Fact]
    public async Task Handle_WithNoParent_ReturnsTheMembershipOrganizationAsTheOnlyRoot()
    {
        var roots = await Children(Tree(Member(Acme), Member(Globex, BillingApp)));

        roots.ShouldHaveSingleItem().Id.ShouldBe(Acme);
    }
}
