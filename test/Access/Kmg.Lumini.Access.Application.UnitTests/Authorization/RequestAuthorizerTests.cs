using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Kmg.Lumini.Access.Application.Roles.ReadModels;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Applications.Queries;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.UnitTests.Authorization;

// This is the gate. Its two halves fail differently and must be tested apart: the right
// level in the wrong branch of the tree is the refusal that, when it breaks, looks exactly
// like the system working.
public class RequestAuthorizerTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid Elsewhere = new("0b000000-0000-0000-0000-000000000001");
    private static readonly Guid DanaId = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid AuditorRoleId = new("0e000000-0000-0000-0000-000000000001");
    private static readonly Guid PlatformApp = new("a2000000-0000-0000-0000-000000000001");

    [RequiresPermission(EntityType.User, AccessType.Read)]
    private sealed record ReadUsers;

    [RequiresPermission(EntityType.User, AccessType.Write)]
    private sealed record WriteUsers;

    [RequiresPermission(EntityType.Role, AccessType.Write)]
    private sealed record WriteRole(Guid TargetId) : IScopedRequest;

    [RequiresPermission(EntityType.User, AccessType.Write)]
    private sealed record CreateUserIn(Guid? TargetOrganizationId) : IOrganizationScopedRequest;

    [RequiresPermission(EntityType.User, AccessType.Write)]
    private sealed record WriteUser(Guid TargetId) : IScopedRequest;

    private static readonly Guid OttoId = new("0d000000-0000-0000-0000-000000000002");
    private static readonly Guid ChiefRoleId = new("0e000000-0000-0000-0000-000000000002");

    // The role Dana holds, defined at her membership's organization so it counts wherever she
    // stands in her subtree. The Auditor and the Chief are what she acts on.
    private static readonly Guid HeldRoleId = new("0e000000-0000-0000-0000-000000000003");
    private static readonly Guid BillingApp = new("a2000000-0000-0000-0000-000000000002");

    [NoPermissionRequired]
    private sealed record OpenToAnybody;

    private sealed record Undeclared;

    private static RequestAuthorizer Authorizer(
        Caller? caller,
        AccessType? userAccess = null,
        AccessType? roleAccess = null,
        Guid? callerOrganization = null,
        bool member = true,
        Guid? membershipOrganization = null,
        params UserMembershipReadModel[] otherMemberships)
    {
        var identity = Substitute.For<ICallerIdentity>();
        identity.Current.Returns(caller);

        var db = Substitute.For<IReadDb>();
        db.Users.Returns(new[]
        {
            new UserReadModel { Id = DanaId, FirstName = "Dana" }
        }.AsQueryable());
        db.UserIdentities.Returns(new[]
        {
            new UserIdentityReadModel { UserId = DanaId, Issuer = UserIdentity.LocalIssuer, Subject = "dana" }
        }.AsQueryable());
        db.UserMemberships.Returns((member
            ? new[]
            {
                new UserMembershipReadModel
                {
                    UserId = DanaId, ApplicationId = PlatformApp,
                    OrganizationId = membershipOrganization ?? callerOrganization ?? Acme
                }
            }
            : []).Concat(otherMemberships).AsQueryable());
        db.UserRoles.Returns(new[]
        {
            new UserRoleReadModel { UserId = DanaId, ApplicationId = PlatformApp, RoleId = HeldRoleId }
        }.AsQueryable());

        var grants = new List<RoleAccessReadModel>();
        if (userAccess is { } user)
        {
            grants.Add(new RoleAccessReadModel { RoleId = HeldRoleId, EntityTypeAccessId = 2, Access = user });
        }

        if (roleAccess is { } role)
        {
            grants.Add(new RoleAccessReadModel { RoleId = HeldRoleId, EntityTypeAccessId = 4, Access = role });
        }

        db.RoleAccesses.Returns(grants.AsQueryable());
        db.Roles.Returns(new[]
        {
            new RoleReadModel { Id = AuditorRoleId, OrganizationId = AcmeNetherlands, Name = "Auditor" },
            new RoleReadModel { Id = ChiefRoleId, OrganizationId = Acme, Name = "Chief" },
            new RoleReadModel
            {
                Id = HeldRoleId, OrganizationId = membershipOrganization ?? callerOrganization ?? Acme, Name = "Held"
            }
        }.AsQueryable());

        // Acme NL sits under Acme; Elsewhere is its own root.
        db.OrganizationClosures.Returns(new[]
        {
            new OrganizationClosureReadModel { AncestorId = Acme, DescendantId = Acme, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = AcmeNetherlands, DescendantId = AcmeNetherlands, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = Acme, DescendantId = AcmeNetherlands, Depth = 1 },
            new OrganizationClosureReadModel { AncestorId = Elsewhere, DescendantId = Elsewhere, Depth = 0 }
        }.AsQueryable());

        return TestDoubles.SharedGate.Authorizer(identity, db);
    }

    private static Caller Dana => new(UserIdentity.LocalIssuer, "dana", PlatformApp);

    [Fact]
    public async Task Authorization_WhenCallerHasNoIdentity_Denies()
    {
        var authorizer = Authorizer(caller: null, userAccess: AccessType.Write);

        await Should.ThrowAsync<NotAuthenticatedException>(
            () => authorizer.AuthorizeAsync(new ReadUsers(), CancellationToken.None));
    }

    [Fact]
    public async Task Authorization_WhenRequestTypeDeclaresNoRequirement_DeniesByDefault()
    {
        // Forgetting to decide has to fail closed. A contract that says nothing is one
        // nobody thought about.
        var authorizer = Authorizer(Dana, userAccess: AccessType.Write, roleAccess: AccessType.Write);

        await Should.ThrowAsync<ForbiddenException>(
            () => authorizer.AuthorizeAsync(new Undeclared(), CancellationToken.None));
    }

    [Fact]
    public async Task Authorization_WhenRequestIsMarkedOpen_Allows()
    {
        var authorizer = Authorizer(caller: null);

        await Should.NotThrowAsync(() => authorizer.AuthorizeAsync(new OpenToAnybody(), CancellationToken.None));
    }

    [Fact]
    public async Task Authorization_WhenCallerLacksRequiredGrant_Denies()
    {
        var authorizer = Authorizer(Dana, userAccess: AccessType.Read);

        await Should.ThrowAsync<ForbiddenException>(
            () => authorizer.AuthorizeAsync(new WriteUsers(), CancellationToken.None));
    }

    [Fact]
    public async Task Authorization_WhenCallerHasWriteAndReadIsRequired_Allows()
    {
        var authorizer = Authorizer(Dana, userAccess: AccessType.Write);

        await Should.NotThrowAsync(() => authorizer.AuthorizeAsync(new ReadUsers(), CancellationToken.None));
    }

    [Fact]
    public async Task Authorization_WhenTargetIsInADescendantOrganization_Allows()
    {
        // The caller is anchored at Acme; the role they are writing lives in Acme NL, below it.
        var authorizer = Authorizer(Dana, roleAccess: AccessType.Write, callerOrganization: Acme);

        await Should.NotThrowAsync(
            () => authorizer.AuthorizeAsync(new WriteRole(AuditorRoleId), CancellationToken.None));
    }

    [Fact]
    public async Task Authorization_WhenTargetIsOutsideTheCallersSubtree_Denies()
    {
        // Same grant, same level — the caller is simply anchored in a different branch.
        var authorizer = Authorizer(Dana, roleAccess: AccessType.Write, callerOrganization: Elsewhere);

        await Should.ThrowAsync<ForbiddenException>(
            () => authorizer.AuthorizeAsync(new WriteRole(AuditorRoleId), CancellationToken.None));
    }

    [Fact]
    public async Task Authorization_WhenTargetDoesNotExist_DeniesWithoutSayingSo()
    {
        // An unknown target has no ancestry, so no scope reaches it. The caller is refused
        // for want of permission and learns nothing about what does or does not exist.
        var authorizer = Authorizer(Dana, roleAccess: AccessType.Write);

        var refusal = await Should.ThrowAsync<ForbiddenException>(
            () => authorizer.AuthorizeAsync(new WriteRole(Guid.NewGuid()), CancellationToken.None));

        refusal.Message.ShouldNotContain("not found");
    }

    [Fact]
    public async Task RequestAuthorizer_WhenCallerHasNoMembershipInTheApplication_Refuses()
    {
        // Every grant in place, and still no: losing the last membership ends entry from the
        // next request, not at the next sign-in.
        var authorizer = Authorizer(Dana, userAccess: AccessType.Write, member: false);

        await Should.ThrowAsync<ForbiddenException>(
            () => authorizer.AuthorizeAsync(new ReadUsers(), CancellationToken.None));
    }

    [Fact]
    public async Task RequestAuthorizer_WhenCallerHasNoApplication_Refuses()
    {
        var authorizer = Authorizer(Dana with { ApplicationId = null }, userAccess: AccessType.Write);

        await Should.ThrowAsync<ForbiddenException>(
            () => authorizer.AuthorizeAsync(new ReadUsers(), CancellationToken.None));
    }

    [Fact]
    public async Task RequestAuthorizer_NoPermissionRequired_WithNoMembership_Allows()
    {
        // The current user and the credential commands must still answer a person shut out,
        // or the client cannot tell them why.
        var authorizer = Authorizer(Dana, member: false);

        await Should.NotThrowAsync(() => authorizer.AuthorizeAsync(new OpenToAnybody(), CancellationToken.None));
    }

    // Unreachable through the gate today - a caller with no membership is refused before
    // the level is looked at - so the branch is pinned where it is decided: an untargeted
    // request is judged against the caller's own scope, and standing nowhere passes nothing.
    [Fact]
    public void Authorization_UntargetedRequestWithNoScope_Denies()
    {
        var none = Kmg.Lumini.BuildingBlocks.Domain.Authorization.EffectivePermissions.None;

        none.OwnScope.ShouldBeEmpty();
        none.Allows(Kmg.Lumini.Access.Domain.Roles.EntityTypeAccess.User.Id, Kmg.Lumini.BuildingBlocks.Domain.Authorization.AccessType.Read, none.OwnScope).ShouldBeFalse();
    }

    // Dana's own organization is Acme, but her membership in the Platform is in Acme NL: the
    // membership is where her rights apply, so Acme itself is out of reach.
    [Fact]
    public async Task Authorization_CreateUserOutsideTheCallersReach_Denies()
    {
        var authorizer = Authorizer(Dana, userAccess: AccessType.Write, membershipOrganization: AcmeNetherlands);

        await Should.ThrowAsync<ForbiddenException>(() => authorizer.AuthorizeAsync(new CreateUserIn(Acme)));
    }

    [Fact]
    public async Task Authorization_CreateUserInADescendantOfTheCallersMembership_Allows()
    {
        var authorizer = Authorizer(Dana, userAccess: AccessType.Write, membershipOrganization: Acme);

        await Should.NotThrowAsync(() => authorizer.AuthorizeAsync(new CreateUserIn(AcmeNetherlands)));
    }

    // A create that names no organization lands where the session stands, so that is what the
    // gate asks about: Dana is a member at Acme and stands in Acme NL.
    [Fact]
    public async Task Authorization_WhenACreateNamesNoOrganization_IsGatedOnTheActiveOrganization()
    {
        var standingInAcmeNetherlands = new Caller(UserIdentity.LocalIssuer, "dana", PlatformApp, AcmeNetherlands);
        var authorizer = Authorizer(standingInAcmeNetherlands, userAccess: AccessType.Write, membershipOrganization: Acme);

        await Should.NotThrowAsync(() => authorizer.AuthorizeAsync(new CreateUserIn(null)));
    }

    [Fact]
    public async Task Authorization_WhenACreateNamesNoOrganizationAndTheCallerHoldsOnlyRead_Denies()
    {
        var authorizer = Authorizer(Dana, userAccess: AccessType.Read);

        await Should.ThrowAsync<ForbiddenException>(() => authorizer.AuthorizeAsync(new CreateUserIn(null)));
    }

    [Fact]
    public async Task Authorization_CreateUserForAnUnknownOrganization_Denies()
    {
        var authorizer = Authorizer(Dana, userAccess: AccessType.Write);

        await Should.ThrowAsync<ForbiddenException>(
            () => authorizer.AuthorizeAsync(new CreateUserIn(new Guid("99999999-9999-9999-9999-999999999999"))));
    }

    // The applications lookup names an organization, not a user: the gate checks User Write
    // over it, where a user-scoped request would look the id up as a user and find nobody.
    [Fact]
    public async Task RequestAuthorizer_GetMembershipApplications_WithUserWriteOverTheOrganization_Admits()
    {
        var authorizer = Authorizer(Dana, userAccess: AccessType.Write, membershipOrganization: Acme);

        await Should.NotThrowAsync(
            () => authorizer.AuthorizeAsync(new GetMembershipApplicationsQuery { OrganizationId = AcmeNetherlands }));
    }

    [Fact]
    public async Task RequestAuthorizer_GetMembershipApplications_ForAnOrganizationOutsideTheCallersReach_Refuses()
    {
        var authorizer = Authorizer(Dana, userAccess: AccessType.Write, membershipOrganization: Acme);

        await Should.ThrowAsync<ForbiddenException>(
            () => authorizer.AuthorizeAsync(new GetMembershipApplicationsQuery { OrganizationId = Elsewhere }));
    }

    // Otto is only a member of Billing, in Acme NL. Administrators in the Platform manage him
    // all the same: a user is wherever any of their memberships is.
    [Fact]
    public async Task Authorization_OverAUserWithAMembershipInScopeInAnotherApplication_Allows()
    {
        var authorizer = Authorizer(
            Dana,
            userAccess: AccessType.Write,
            otherMemberships: new UserMembershipReadModel { UserId = OttoId, ApplicationId = BillingApp, OrganizationId = AcmeNetherlands });

        await Should.NotThrowAsync(() => authorizer.AuthorizeAsync(new WriteUser(OttoId)));
    }

    [Fact]
    public async Task Authorization_OverAUserWithNoMembershipInScope_Denies()
    {
        var authorizer = Authorizer(
            Dana,
            userAccess: AccessType.Write,
            otherMemberships: new UserMembershipReadModel { UserId = OttoId, ApplicationId = BillingApp, OrganizationId = Elsewhere });

        await Should.ThrowAsync<ForbiddenException>(() => authorizer.AuthorizeAsync(new WriteUser(OttoId)));
    }

    [Fact]
    public async Task Authorization_MembershipCommandForAnUnknownUser_Denies()
    {
        var authorizer = Authorizer(Dana, userAccess: AccessType.Write);

        await Should.ThrowAsync<ForbiddenException>(
            () => authorizer.AuthorizeAsync(new WriteUser(new Guid("99999999-9999-9999-9999-999999999999"))));
    }

    // Assigning a role is gated as writing it, which keeps it at or below the caller's own
    // membership: the Chief of Acme is above a caller standing in Acme NL.
    [Fact]
    public async Task Authorization_AssignRoleFromAboveTheCallersMembership_Denies()
    {
        var authorizer = Authorizer(Dana, roleAccess: AccessType.Write, membershipOrganization: AcmeNetherlands);

        await Should.ThrowAsync<ForbiddenException>(() => authorizer.AuthorizeAsync(new WriteRole(ChiefRoleId)));
        await Should.NotThrowAsync(() => authorizer.AuthorizeAsync(new WriteRole(AuditorRoleId)));
    }

    private static RequestAuthorizer AsService(string name)
    {
        var identity = Substitute.For<ICallerIdentity>();
        identity.Service.Returns(new ServiceCaller(name));

        return TestDoubles.SharedGate.Authorizer(identity, Substitute.For<IReadDb>());
    }

    // The BFFs' startup check of their application: the two frontend services, nobody else,
    // and no person, however much they hold.
    [Fact]
    public async Task Authorize_ApplicationExists_AdmitsOnlyPlatformAndLeadGenServices()
    {
        var query = new GetApplicationExistsQuery { Id = PlatformApp };

        await Should.NotThrowAsync(() => AsService("platform").AuthorizeAsync(query));
        await Should.NotThrowAsync(() => AsService("leadgen").AuthorizeAsync(query));
        await Should.ThrowAsync<ForbiddenException>(() => AsService("customer").AuthorizeAsync(query));
        await Should.ThrowAsync<ForbiddenException>(() => AsService("quant").AuthorizeAsync(query));
        await Should.ThrowAsync<ForbiddenException>(
            () => Authorizer(Dana, userAccess: AccessType.Write, roleAccess: AccessType.Write).AuthorizeAsync(query));
    }
}
