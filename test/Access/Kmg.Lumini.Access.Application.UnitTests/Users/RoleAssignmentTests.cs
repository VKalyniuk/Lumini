using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Kmg.Lumini.Access.Application.Roles.ReadModels;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Users.Commands;
using Kmg.Lumini.Access.Sdk.Users.Queries;
using DomainApplication = Kmg.Lumini.Access.Domain.Applications.Application;
using IOrganizationRepository = Kmg.Lumini.Access.Application.Organizations.IOrganizationRepository;
using IRoleRepository = Kmg.Lumini.Access.Application.Roles.IRoleRepository;

namespace Kmg.Lumini.Access.Application.UnitTests.Users;

// A role is assigned on one of a user's memberships. The gate keeps the role at or below the
// caller's own membership; these handlers keep the membership itself within the caller's
// reach, so passing the gate through one membership opens no other. The handlers only stage;
// the pipeline commits, so "assigned" means the aggregate came back changed.
public class RoleAssignmentTests
{
    // Platform -> Holding -> Region -> Branch A; Holding -> Branch C.
    private static readonly Organization Platform = Organization.CreateRoot();
    private static readonly Organization Holding = Organization.CreateChild(Platform, "Holding");
    private static readonly Organization Region = Organization.CreateChild(Holding, "Region");
    private static readonly Organization BranchA = Organization.CreateChild(Region, "Branch A");
    private static readonly Organization BranchC = Organization.CreateChild(Holding, "Branch C");

    private static readonly DomainApplication PlatformApp =
        DomainApplication.Create(Platform.Id, ApplicationType.Platform, "Platform", null);

    private static readonly DomainApplication BillingApp =
        DomainApplication.Create(Platform.Id, ApplicationType.Platform, "Billing", null);

    private static readonly DateTimeOffset Joined = new(2026, 9, 25, 10, 0, 0, TimeSpan.Zero);

    private static IReadOnlyCollection<OrganizationId> Path(Organization organization) =>
        organization.Ancestors.Select(path => path.AncestorId).ToList();

    private static User MemberAt(Organization organization, DomainApplication? application = null)
    {
        return User.Register(
            application ?? PlatformApp, organization.Id, Path(organization),
            "Dana", "Scully", "dana@example.com", UserIdentity.LocalIssuer, "dana", Joined);
    }

    private static IUserRepository Users(User? user)
    {
        var users = Substitute.For<IUserRepository>();
        users.GetByIdAsync(Arg.Any<UserId>(), Arg.Any<CancellationToken>()).Returns(user);

        return users;
    }

    private static IRoleRepository Roles(Role? role)
    {
        var roles = Substitute.For<IRoleRepository>();
        roles.GetByIdAsync(Arg.Any<RoleId>(), Arg.Any<CancellationToken>()).Returns(role);

        return roles;
    }

    private static IOrganizationRepository Organizations()
    {
        var organizations = Substitute.For<IOrganizationRepository>();
        foreach (var organization in new[] { Platform, Holding, Region, BranchA, BranchC })
        {
            organizations.GetByIdAsync(organization.Id, Arg.Any<CancellationToken>()).Returns(organization);
        }

        return organizations;
    }

    // What a caller standing in the organization reaches: it and everything below it.
    private static ICallerScope Reaching(Organization organization) =>
        CallerScopes.Seeing(new[] { Platform, Holding, Region, BranchA, BranchC }
            .Where(candidate => Path(candidate).Contains(organization.Id))
            .OrderBy(candidate => candidate == organization ? 0 : 1)
            .Select(candidate => candidate.Id.Value)
            .ToArray());

    private static Task Assign(User? user, Role? role, ICallerScope scope, DomainApplication? application = null) =>
        new AssignRole(Users(user), Roles(role), Organizations(), scope).Handle(
            new AssignRoleToUserCommand
            {
                UserId = user?.Id.Value ?? Guid.NewGuid(),
                ApplicationId = (application ?? PlatformApp).Id.Value,
                RoleId = role?.Id.Value ?? Guid.NewGuid()
            },
            CancellationToken.None);

    private static Task Remove(User? user, RoleId roleId, ICallerScope scope, DomainApplication? application = null) =>
        new RemoveRole(Users(user), scope).Handle(
            new RemoveRoleFromUserCommand
            {
                UserId = user?.Id.Value ?? Guid.NewGuid(),
                ApplicationId = (application ?? PlatformApp).Id.Value,
                RoleId = roleId.Value
            },
            CancellationToken.None);

    [Fact]
    public async Task AssignRoleToUser_WhenUserDoesNotExist_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => Assign(null, Role.Create(Region.Id, "Auditor"), Reaching(Holding)));
    }

    [Fact]
    public async Task AssignRoleToUser_WhenRoleDoesNotExist_ThrowsNotFound()
    {
        var user = MemberAt(BranchA);

        await Should.ThrowAsync<NotFoundException>(() => Assign(user, null, Reaching(Holding)));

        user.Roles.ShouldBeEmpty();
    }

    [Fact]
    public async Task AssignRole_FromAnAncestorWithinTheCallersReach_Assigns()
    {
        var user = MemberAt(BranchA);
        var role = Role.Create(Region.Id, "Auditor");

        await Assign(user, role, Reaching(Holding));

        var assignment = user.Roles.ShouldHaveSingleItem();
        assignment.RoleId.ShouldBe(role.Id);
        assignment.ApplicationId.ShouldBe(PlatformApp.Id);
    }

    [Fact]
    public async Task AssignRole_FromADescendantOfTheUsersMembership_Assigns()
    {
        var user = MemberAt(Region);
        var role = Role.Create(BranchA.Id, "Branch clerk");

        await Assign(user, role, Reaching(Holding));

        user.Roles.ShouldHaveSingleItem().RoleId.ShouldBe(role.Id);
    }

    [Fact]
    public async Task AssignRoleToUser_WithRoleFromASibling_ThrowsBusinessRule()
    {
        var user = MemberAt(BranchA);
        var role = Role.Create(BranchC.Id, "Auditor");

        await Should.ThrowAsync<BusinessRuleException>(() => Assign(user, role, Reaching(Holding)));

        user.Roles.ShouldBeEmpty();
    }

    // Accepted knowingly: an assigner may hand out a role granting more than they hold.
    [Fact]
    public async Task AssignRole_GrantingMoreThanTheCallerHolds_Assigns()
    {
        var user = MemberAt(BranchA);
        var role = Role.Create(Region.Id, "Administrator");
        role.GrantAccess(EntityTypeAccess.Role, AccessType.Write);
        var holdingNothing = Reaching(Holding);
        holdingNothing.PermissionsAsync(Arg.Any<CancellationToken>())
            .Returns(EffectivePermissions.From(Holding.Id.Value, []));

        await Assign(user, role, holdingNothing);

        user.Roles.ShouldHaveSingleItem().RoleId.ShouldBe(role.Id);
    }

    [Fact]
    public async Task AssignRole_WhenTheUserHasNoMembershipInTheApplication_ThrowsNotFound()
    {
        var user = MemberAt(BranchA);

        await Should.ThrowAsync<NotFoundException>(
            () => Assign(user, Role.Create(Region.Id, "Auditor"), Reaching(Holding), BillingApp));

        user.Roles.ShouldBeEmpty();
    }

    // Standing in Region, the caller reaches the role in Branch A, but not the user's
    // membership in Holding above them.
    [Fact]
    public async Task AssignRole_WhenTheUsersMembershipIsOutsideTheCallersReach_ThrowsNotFound()
    {
        var user = MemberAt(Holding);

        await Should.ThrowAsync<NotFoundException>(
            () => Assign(user, Role.Create(BranchA.Id, "Branch clerk"), Reaching(Region)));

        user.Roles.ShouldBeEmpty();
    }

    [Fact]
    public async Task RemoveRoleFromUser_WhenUserDoesNotExist_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => Remove(null, RoleId.New(), Reaching(Holding)));
    }

    [Fact]
    public async Task RemoveRole_ForOneApplication_LeavesTheOtherMembershipsRole()
    {
        var user = MemberAt(BranchA);
        user.AddMembership(BillingApp, BranchA.Id, Path(BranchA), Joined);
        var role = Role.Create(Region.Id, "Auditor");
        user.AssignRole(PlatformApp.Id, role, Path(Region), Path(BranchA));
        user.AssignRole(BillingApp.Id, role, Path(Region), Path(BranchA));

        await Remove(user, role.Id, Reaching(Holding));

        user.Roles.ShouldHaveSingleItem().ApplicationId.ShouldBe(BillingApp.Id);
    }

    [Fact]
    public async Task RemoveRole_WhenTheUsersMembershipIsOutsideTheCallersReach_ThrowsNotFound()
    {
        var user = MemberAt(Holding);
        var role = Role.Create(Holding.Id, "Auditor");
        user.AssignRole(PlatformApp.Id, role, Path(Holding), Path(Holding));

        await Should.ThrowAsync<NotFoundException>(() => Remove(user, role.Id, Reaching(Region)));

        user.Roles.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task RemoveRole_WhenTheUserHasNoMembershipInTheApplication_ThrowsNotFound()
    {
        var user = MemberAt(BranchA);

        await Should.ThrowAsync<NotFoundException>(() => Remove(user, RoleId.New(), Reaching(Holding), BillingApp));
    }

    // ---- GetUserRoles reads the read side.

    private static readonly Guid DanaId = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid Auditor = new("0e000000-0000-0000-0000-000000000001");
    private static readonly Guid Operator = new("0e000000-0000-0000-0000-000000000002");
    private static readonly Guid Chief = new("0e000000-0000-0000-0000-000000000003");

    private static IReadDb ReadDb(UserMembershipReadModel[] memberships, UserRoleReadModel[] assignments)
    {
        var db = Substitute.For<IReadDb>();
        db.UserMemberships.Returns(memberships.AsQueryable());
        db.UserRoles.Returns(assignments.AsQueryable());
        db.Roles.Returns(new[]
        {
            new RoleReadModel { Id = Auditor, OrganizationId = Region.Id.Value, Name = "Auditor" },
            new RoleReadModel { Id = Operator, OrganizationId = Region.Id.Value, Name = "Operator" },
            new RoleReadModel { Id = Chief, OrganizationId = Platform.Id.Value, Name = "Chief" }
        }.AsQueryable());
        db.RoleAccesses.Returns(Array.Empty<RoleAccessReadModel>().AsQueryable());
        db.Organizations.Returns(Array.Empty<OrganizationReadModel>().AsQueryable());

        return db;
    }

    private static UserMembershipReadModel Membership(Organization organization, DomainApplication? application = null) =>
        new() { UserId = DanaId, ApplicationId = (application ?? PlatformApp).Id.Value, OrganizationId = organization.Id.Value };

    private static UserRoleReadModel Holds(Guid role, DomainApplication? application = null) =>
        new() { UserId = DanaId, ApplicationId = (application ?? PlatformApp).Id.Value, RoleId = role };

    private static Task<List<Kmg.Lumini.Access.Sdk.Roles.RoleDto>> GetRoles(IReadDb db, ICallerScope scope, DomainApplication? application = null) =>
        new GetRoles(db, scope).Handle(
            new GetUserRolesQuery { UserId = DanaId, ApplicationId = (application ?? PlatformApp).Id.Value },
            CancellationToken.None);

    [Fact]
    public async Task GetRoles_ForOneApplication_ReturnsOnlyThatMembershipsRoles()
    {
        var db = ReadDb(
            [Membership(BranchA), Membership(BranchA, BillingApp)],
            [Holds(Auditor), Holds(Operator, BillingApp)]);

        var roles = await GetRoles(db, Reaching(Holding));

        roles.ShouldHaveSingleItem().Id.ShouldBe(Auditor);
    }

    [Fact]
    public async Task GetRoles_WhenTheUsersMembershipIsOutsideTheCallersReach_ThrowsNotFound()
    {
        var db = ReadDb([Membership(Holding)], [Holds(Auditor)]);

        await Should.ThrowAsync<NotFoundException>(() => GetRoles(db, Reaching(Region)));
    }

    [Fact]
    public async Task GetRoles_WhenTheUserHasNoMembershipInTheApplication_ThrowsNotFound()
    {
        var db = ReadDb([Membership(BranchA)], [Holds(Auditor)]);

        await Should.ThrowAsync<NotFoundException>(() => GetRoles(db, Reaching(Holding), BillingApp));
    }

    // Chief was defined in the root, above this caller: shown all the same, because it is
    // part of what the user can do.
    [Fact]
    public async Task GetRoles_WithARoleAboveTheCallersReach_IncludesIt()
    {
        var db = ReadDb([Membership(BranchA)], [Holds(Auditor), Holds(Chief)]);

        var roles = await GetRoles(db, Reaching(Region));

        roles.Select(role => role.Id).ShouldBe([Auditor, Chief], ignoreOrder: true);
    }
}
