using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Sdk.Organizations.Queries;

namespace Kmg.Lumini.Access.Application.UnitTests.Organizations;

// The Get handler composes IReadDb (the closure join for one level, ordering, projection,
// pagination via ToPaginatedListAsync). The read context is substituted with in-memory
// IQueryables, so these cover the handler's query shaping; the EF translation is exercised by
// the integration tier.
public class GetTests
{
    private static readonly Guid RootId = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid SalesId = new("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid EmeaId = new("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid AdminId = new("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid ApacId = new("dddddddd-dddd-dddd-dddd-dddddddddddd");

    // Platform(1) -> { Sales(2) -> { EMEA(3), APAC(3) }, Admin(2) }.
    private static IReadDb Tree(params OrganizationReadModel[] extra)
    {
        var organizations = new[]
        {
            new OrganizationReadModel { Id = RootId, Name = "Platform", Level = 1 },
            new OrganizationReadModel { Id = SalesId, Name = "Sales", Level = 2 },
            new OrganizationReadModel { Id = AdminId, Name = "Admin", Level = 2 },
            new OrganizationReadModel { Id = EmeaId, Name = "EMEA", Level = 3 },
            new OrganizationReadModel { Id = ApacId, Name = "APAC", Level = 3 }
        }.Concat(extra);

        var closures = new List<OrganizationClosureReadModel>();
        void Link(Guid id, params Guid[] ancestors)
        {
            closures.Add(new OrganizationClosureReadModel { AncestorId = id, DescendantId = id, Depth = 0 });
            for (var depth = 1; depth <= ancestors.Length; depth++)
            {
                closures.Add(new OrganizationClosureReadModel { AncestorId = ancestors[depth - 1], DescendantId = id, Depth = depth });
            }
        }

        Link(RootId);
        Link(SalesId, RootId);
        Link(AdminId, RootId);
        Link(EmeaId, SalesId, RootId);
        Link(ApacId, SalesId, RootId);
        foreach (var organization in extra)
        {
            Link(organization.Id, RootId);
        }

        var db = Substitute.For<IReadDb>();
        db.Organizations.Returns(organizations.AsQueryable());
        db.OrganizationClosures.Returns(closures.AsQueryable());
        return db;
    }

    private static Get Handler(IReadDb db, ICallerScope? scope = null) =>
        new(db, scope ?? CallerScopes.Seeing(RootId, SalesId, AdminId, EmeaId, ApacId));

    [Fact]
    public async Task Handle_WithNoParent_ReturnsTheActiveOrganizationsDirectChildren()
    {
        var result = await Handler(Tree()).Handle(new GetOrganizationsQuery(), CancellationToken.None);

        result.Items.Select(organization => organization.Id).ShouldBe([AdminId, SalesId]);
    }

    [Fact]
    public async Task Handle_WithNoParent_LeavesOutTheActiveOrganizationAndDeeperDescendants()
    {
        var result = await Handler(Tree()).Handle(new GetOrganizationsQuery(), CancellationToken.None);

        result.Items.Select(organization => organization.Id).ShouldNotContain(RootId);
        result.Items.Select(organization => organization.Id).ShouldNotContain(EmeaId);
        result.Items.Select(organization => organization.Id).ShouldNotContain(ApacId);
    }

    [Fact]
    public async Task Handle_WithNoParentAndNoActiveOrganization_ReturnsAnEmptyPage()
    {
        var scope = CallerScopes.Seeing(RootId, SalesId);
        scope.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns((OrganizationId?)null);

        var result = await Handler(Tree(), scope).Handle(new GetOrganizationsQuery(), CancellationToken.None);

        result.Items.ShouldBeEmpty();
        result.TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_WithAParentInReach_ReturnsItsDirectChildren()
    {
        var result = await Handler(Tree()).Handle(new GetOrganizationsQuery { ParentId = SalesId }, CancellationToken.None);

        result.Items.Select(organization => organization.Id).ShouldBe([ApacId, EmeaId]);
    }

    [Fact]
    public async Task Handle_WithAParentOutsideReach_ThrowsNotFound()
    {
        var handler = Handler(Tree(), CallerScopes.Seeing(SalesId, EmeaId, ApacId));

        await Should.ThrowAsync<NotFoundException>(
            () => handler.Handle(new GetOrganizationsQuery { ParentId = RootId }, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WithAnUnknownParent_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(
            () => Handler(Tree()).Handle(new GetOrganizationsQuery { ParentId = Guid.NewGuid() }, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_OrdersByNameThenId()
    {
        var twinA = new Guid("10000000-0000-0000-0000-000000000001");
        var twinB = new Guid("10000000-0000-0000-0000-000000000002");
        var db = Tree(
            new OrganizationReadModel { Id = twinB, Name = "Billing", Level = 2 },
            new OrganizationReadModel { Id = twinA, Name = "Billing", Level = 2 });
        var scope = CallerScopes.Seeing(RootId, SalesId, AdminId, EmeaId, ApacId, twinA, twinB);

        var result = await Handler(db, scope).Handle(new GetOrganizationsQuery(), CancellationToken.None);

        result.Items.Select(organization => organization.Id).ShouldBe([AdminId, twinA, twinB, SalesId]);
    }

    [Fact]
    public async Task Handle_MarksWhetherEachChildHasChildren()
    {
        var result = await Handler(Tree()).Handle(new GetOrganizationsQuery(), CancellationToken.None);

        var byId = result.Items.ToDictionary(organization => organization.Id);
        byId[SalesId].HasChildren.ShouldBeTrue();
        byId[AdminId].HasChildren.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_CarriesTheLevelAndTheParentIntoEachNode()
    {
        var result = await Handler(Tree()).Handle(new GetOrganizationsQuery { ParentId = SalesId }, CancellationToken.None);

        result.Items.ShouldAllBe(organization => organization.Level == 3 && organization.ParentId == SalesId);
    }

    [Fact]
    public async Task Handle_CountsOnlyTheListedLevel()
    {
        var result = await Handler(Tree()).Handle(new GetOrganizationsQuery(), CancellationToken.None);

        result.TotalCount.ShouldBe(2);
    }

    [Fact]
    public async Task Handle_AppliesSkipAndTake()
    {
        var result = await Handler(Tree()).Handle(new GetOrganizationsQuery { Skip = 1, Take = 1 }, CancellationToken.None);

        result.Items.Select(organization => organization.Name).ShouldBe(["Sales"]);
        result.Skip.ShouldBe(1);
        result.Take.ShouldBe(1);
        result.TotalCount.ShouldBe(2);
    }
}
