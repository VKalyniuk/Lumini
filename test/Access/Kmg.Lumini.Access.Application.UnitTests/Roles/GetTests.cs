using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Roles;
using Kmg.Lumini.Access.Application.Roles.ReadModels;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Sdk.Roles.Queries;
using AccessType = Kmg.Lumini.BuildingBlocks.Sdk.Authorization.AccessType;

namespace Kmg.Lumini.Access.Application.UnitTests.Roles;

public class GetTests
{
    // The caller stands in OrgA and reaches OrgB below it; OrgC is outside their reach.
    private static readonly Guid OrgA = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OrgB = new("22222222-2222-2222-2222-222222222222");
    private static readonly Guid OrgC = new("33333333-3333-3333-3333-333333333333");
    private static readonly Guid AdminId = new("b1000000-0000-0000-0000-000000000001");
    private static readonly Guid AuditorId = new("b1000000-0000-0000-0000-000000000002");
    private static readonly Guid ViewerId = new("b1000000-0000-0000-0000-000000000003");

    // Both of the fixture's roles belong to the active organization, so the list shows both.
    private static Get CreateHandler() =>
        Handler(CallerScopes.Seeing(OrgA, OrgB), Role(AdminId, "Admin", OrgA), Role(AuditorId, "Auditor", OrgA));

    private static RoleReadModel Role(Guid id, string name, Guid organizationId) =>
        new() { Id = id, OrganizationId = organizationId, Name = name };

    private static Get Handler(ICallerScope scope, params RoleReadModel[] roles)
    {
        var accesses = new[]
        {
            new RoleAccessReadModel { RoleId = AdminId, EntityTypeAccessId = EntityTypeAccess.User.Id, Access = AccessType.Write },
            new RoleAccessReadModel { RoleId = AdminId, EntityTypeAccessId = EntityTypeAccess.Role.Id, Access = AccessType.Write },
            new RoleAccessReadModel { RoleId = AuditorId, EntityTypeAccessId = EntityTypeAccess.User.Id, Access = AccessType.Read }
        };

        var db = Substitute.For<IReadDb>();
        db.Roles.Returns(roles.AsQueryable());
        db.RoleAccesses.Returns(accesses.AsQueryable());
        return new Get(db, scope);
    }

    [Fact]
    public async Task Handle_OrdersByName()
    {
        var handler = CreateHandler();

        var result = await handler.Handle(new GetRolesQuery(), CancellationToken.None);

        result.Items.Select(role => role.Name).ShouldBe(["Admin", "Auditor"]);
        result.TotalCount.ShouldBe(2);
    }

    [Fact]
    public async Task Handle_IncludesEachRolesGrants_WithResolvedEntityTypeNames()
    {
        var handler = CreateHandler();

        var result = await handler.Handle(new GetRolesQuery(), CancellationToken.None);

        var admin = result.Items.Single(role => role.Id == AdminId);
        admin.Accesses
            .Select(access => (access.EntityTypeAccessName, access.Access))
            .ShouldBe(
            [
                ("User", AccessType.Write),
                ("Role", AccessType.Write)
            ], ignoreOrder: true);
    }

    [Fact]
    public async Task Handle_WithRolesOfTheActiveOrganization_ReturnsOnlyThem()
    {
        var handler = Handler(
            CallerScopes.Seeing(OrgA, OrgB),
            Role(AdminId, "Admin", OrgA),
            Role(AuditorId, "Auditor", OrgC),
            Role(ViewerId, "Viewer", OrgA));

        var result = await handler.Handle(new GetRolesQuery(), CancellationToken.None);

        result.Items.Select(role => role.Name).ShouldBe(["Admin", "Viewer"]);
    }

    // The list page shows the active organization itself: what lies below it is within reach,
    // and still not listed.
    [Fact]
    public async Task Handle_WithRolesInADescendantOfTheActiveOrganization_LeavesThemOut()
    {
        var handler = Handler(CallerScopes.Seeing(OrgA, OrgB), Role(AdminId, "Admin", OrgA), Role(AuditorId, "Auditor", OrgB));

        var result = await handler.Handle(new GetRolesQuery(), CancellationToken.None);

        result.Items.ShouldHaveSingleItem().Name.ShouldBe("Admin");
    }

    [Fact]
    public async Task Handle_WithRolesElsewhere_CountsOnlyTheActiveOrganizations()
    {
        var handler = Handler(
            CallerScopes.Seeing(OrgA, OrgB),
            Role(AdminId, "Admin", OrgA),
            Role(AuditorId, "Auditor", OrgA),
            Role(ViewerId, "Viewer", OrgB));

        var result = await handler.Handle(new GetRolesQuery { Take = 1 }, CancellationToken.None);

        result.Items.ShouldHaveSingleItem();
        result.TotalCount.ShouldBe(2);
    }

    [Fact]
    public async Task Handle_WhenTheCallerHasNoActiveOrganization_ReturnsAnEmptyPage()
    {
        var scope = CallerScopes.Seeing(OrgA);
        scope.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns((OrganizationId?)null);
        var handler = Handler(scope, Role(AdminId, "Admin", OrgA));

        var result = await handler.Handle(new GetRolesQuery(), CancellationToken.None);

        result.Items.ShouldBeEmpty();
        result.TotalCount.ShouldBe(0);
    }
}
