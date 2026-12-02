using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Kmg.Lumini.Access.Application.Roles.ReadModels;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Sdk.Roles;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.UnitTests.Users;

// What the caller may pick from when assigning a role on a user's membership. Decided by
// where each role's organization lies - on the membership's line, and within the caller's
// reach - and by nothing else: no comparison of grants, so the list offers exactly what the
// assignment accepts.
public class GetAssignableRolesTests
{
    // Platform -> Holding -> Region -> Branch A -> Desk; Holding -> Branch C.
    private static readonly Guid Platform = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Holding = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid Region = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid BranchA = new("0a000000-0000-0000-0000-000000000003");
    private static readonly Guid Desk = new("0a000000-0000-0000-0000-000000000004");
    private static readonly Guid BranchC = new("0a000000-0000-0000-0000-000000000005");

    private static readonly Dictionary<Guid, (Guid? Parent, string Name, int Level)> Tree = new()
    {
        [Platform] = (null, "Platform", 1),
        [Holding] = (Platform, "Holding", 2),
        [Region] = (Holding, "Region", 3),
        [BranchA] = (Region, "Branch A", 4),
        [Desk] = (BranchA, "Desk", 5),
        [BranchC] = (Holding, "Branch C", 3)
    };

    private static readonly Guid DanaId = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid PlatformApp = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid BillingApp = new("a2000000-0000-0000-0000-000000000002");

    private static IEnumerable<Guid> AncestryOf(Guid organization)
    {
        for (Guid? current = organization; current is { } id; current = Tree[id].Parent)
        {
            yield return id;
        }
    }

    // A caller whose membership is in Holding: they reach Holding and everything below it.
    private static ICallerScope HoldingAdministrator() =>
        CallerScopes.Seeing(Tree.Keys.Where(id => AncestryOf(id).Contains(Holding)).OrderBy(id => id == Holding ? 0 : 1).ToArray());

    private static RoleReadModel Role(Guid organization, string name, Guid? id = null) =>
        new() { Id = id ?? Guid.NewGuid(), OrganizationId = organization, Name = name };

    private static IReadDb ReadDb(
        RoleReadModel[] roles,
        Guid? memberAt = null,
        Guid[]? held = null,
        RoleAccessReadModel[]? accesses = null)
    {
        var db = Substitute.For<IReadDb>();
        db.Organizations.Returns(Tree
            .Select(node => new OrganizationReadModel
            {
                Id = node.Key, Name = node.Value.Name, Level = node.Value.Level
            })
            .AsQueryable());
        db.OrganizationClosures.Returns(Tree.Keys
            .SelectMany(descendant => AncestryOf(descendant).Select((ancestor, depth) => new OrganizationClosureReadModel
            {
                AncestorId = ancestor, DescendantId = descendant, Depth = depth
            }))
            .AsQueryable());
        db.UserMemberships.Returns((memberAt is { } organization
            ? new[] { new UserMembershipReadModel { UserId = DanaId, ApplicationId = PlatformApp, OrganizationId = organization } }
            : []).AsQueryable());
        db.UserRoles.Returns((held ?? [])
            .Select(role => new UserRoleReadModel { UserId = DanaId, ApplicationId = PlatformApp, RoleId = role })
            .AsQueryable());
        db.Roles.Returns(roles.AsQueryable());
        db.RoleAccesses.Returns((accesses ?? []).AsQueryable());

        return db;
    }

    private static Task<List<RoleDto>> Assignable(IReadDb db, ICallerScope? scope = null, Guid? application = null) =>
        new GetAssignableRoles(db, scope ?? HoldingAdministrator()).Handle(
            new GetAssignableRolesQuery { UserId = DanaId, ApplicationId = application ?? PlatformApp },
            CancellationToken.None);

    [Fact]
    public async Task Handle_WithRolesOnTheLineFromTheCallerToTheUser_ReturnsThem()
    {
        var roles = await Assignable(ReadDb(
            [Role(Holding, "Holding admin"), Role(Region, "Region lead"), Role(BranchA, "Branch clerk")],
            memberAt: BranchA));

        roles.Select(role => role.Name).ShouldBe(["Holding admin", "Region lead", "Branch clerk"]);
    }

    [Fact]
    public async Task Handle_WithRolesOfDescendantsOfTheUser_ReturnsThem()
    {
        var roles = await Assignable(ReadDb([Role(Desk, "Desk clerk")], memberAt: BranchA));

        roles.ShouldHaveSingleItem().Name.ShouldBe("Desk clerk");
    }

    [Fact]
    public async Task Handle_WithRolesAboveTheCallersMembership_ExcludesThem()
    {
        var roles = await Assignable(ReadDb([Role(Platform, "Platform admin"), Role(Region, "Region lead")], memberAt: BranchA));

        roles.ShouldHaveSingleItem().Name.ShouldBe("Region lead");
    }

    [Fact]
    public async Task Handle_WithRolesOfSiblings_ExcludesThem()
    {
        // Branch C is in the caller's reach, but beside the user's line rather than on it.
        var roles = await Assignable(ReadDb([Role(BranchC, "Branch C clerk")], memberAt: BranchA));

        roles.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WithRolesGrantingMoreThanTheCallerHolds_StillReturnsThem()
    {
        var administrator = Role(Region, "Administrator");
        var scope = HoldingAdministrator();
        scope.PermissionsAsync(Arg.Any<CancellationToken>())
            .Returns(EffectivePermissions.From(Holding, []));

        var roles = await Assignable(
            ReadDb(
                [administrator],
                memberAt: BranchA,
                accesses: [new RoleAccessReadModel { RoleId = administrator.Id, EntityTypeAccessId = 4, Access = Kmg.Lumini.BuildingBlocks.Sdk.Authorization.AccessType.Write }]),
            scope);

        roles.ShouldHaveSingleItem().Id.ShouldBe(administrator.Id);
    }

    [Fact]
    public async Task Handle_WithRolesAlreadyHeld_ExcludesThem()
    {
        var held = Role(Region, "Region lead");

        var roles = await Assignable(ReadDb([held, Role(BranchA, "Branch clerk")], memberAt: BranchA, held: [held.Id]));

        roles.ShouldHaveSingleItem().Name.ShouldBe("Branch clerk");
    }

    [Fact]
    public async Task Handle_WithSeveralLevels_OrdersByLevelThenNameThenId()
    {
        var first = new Guid("0e000000-0000-0000-0000-000000000001");
        var second = new Guid("0e000000-0000-0000-0000-000000000002");

        var roles = await Assignable(ReadDb(
            [
                Role(Desk, "Desk clerk"),
                Role(Region, "Twin", second),
                Role(Region, "Twin", first),
                Role(Region, "Auditor"),
                Role(Holding, "Holding admin")
            ],
            memberAt: BranchA));

        roles.Select(role => role.Name).ShouldBe(["Holding admin", "Auditor", "Twin", "Twin", "Desk clerk"]);
        roles.Where(role => role.Name == "Twin").Select(role => role.Id).ShouldBe([first, second]);
    }

    [Fact]
    public async Task Handle_WhenTheUserHasNoMembershipInTheApplication_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(
            () => Assignable(ReadDb([Role(Region, "Region lead")], memberAt: BranchA), application: BillingApp));
    }

    [Fact]
    public async Task Handle_WhenTheUsersMembershipIsOutsideTheCallersReach_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(
            () => Assignable(ReadDb([Role(Holding, "Holding admin")], memberAt: Platform)));
    }
}
