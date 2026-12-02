using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using DomainAccessType = Kmg.Lumini.BuildingBlocks.Domain.Authorization.AccessType;
using EffectivePermissions = Kmg.Lumini.BuildingBlocks.Domain.Authorization.EffectivePermissions;

namespace Kmg.Lumini.BuildingBlocks.Application.UnitTests.Authorization;

// The gate, written against ports so every service can use it. Its two halves fail
// differently and are tested apart: the right level in the wrong branch of the tree is the
// refusal that, when it breaks, looks exactly like the system working.
public class RequestAuthorizerTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid AcmeBelgium = new("0a000000-0000-0000-0000-000000000003");
    private static readonly Guid Elsewhere = new("0b000000-0000-0000-0000-000000000001");
    private static readonly Guid TargetId = new("0e000000-0000-0000-0000-000000000001");

    [RequiresPermission(EntityType.User, AccessType.Read)]
    private sealed record ReadUsers;

    [RequiresPermission(EntityType.Role, AccessType.Write)]
    private sealed record WriteRole(Guid TargetId) : IScopedRequest;

    [RequiresPermission(EntityType.User, AccessType.Write)]
    private sealed record CreateUserIn(Guid? TargetOrganizationId) : IOrganizationScopedRequest;

    [NoPermissionRequired]
    private sealed record OpenToAnybody;

    private sealed record Undeclared;

    [AllowsService("platform")]
    private sealed record OnlyForPlatform;

    [AllowsService("platform")]
    [RequiresPermission(EntityType.Application, AccessType.Read)]
    private sealed record ReadApplicationsAlsoForPlatform;

    private sealed class Gate
    {
        public ICallerContext Caller { get; } = Substitute.For<ICallerContext>();

        public IOrganizationAncestry Ancestry { get; } = Substitute.For<IOrganizationAncestry>();

        public ITargetOrganizations Targets { get; } = Substitute.For<ITargetOrganizations>();

        public ICallerIdentity Identity { get; } = Substitute.For<ICallerIdentity>();

        public Gate(Guid? active, Guid? scope, params (int EntityTypeId, DomainAccessType Access)[] grants)
        {
            Caller.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns(active);
            Caller.PermissionsAsync(Arg.Any<CancellationToken>())
                .Returns(scope is { } at ? EffectivePermissions.From(at, grants) : EffectivePermissions.None);

            Ancestry.AncestryOfAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns([]);
            Ancestry.AncestryOfAsync(Acme, Arg.Any<CancellationToken>()).Returns([Acme]);
            Ancestry.AncestryOfAsync(AcmeNetherlands, Arg.Any<CancellationToken>()).Returns([AcmeNetherlands, Acme]);
            Ancestry.AncestryOfAsync(Elsewhere, Arg.Any<CancellationToken>()).Returns([Elsewhere]);

            Targets.ResolveAsync(Arg.Any<int>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns([]);
        }

        public RequestAuthorizer Authorizer => new(Identity, Caller, Ancestry, Targets);

        public Task AuthorizeAsync(object request) =>
            Authorizer.AuthorizeAsync(request, TestContext.Current.CancellationToken);
    }

    private static Gate RoleWriterIn(Guid scope) =>
        new(scope, scope, ((int)EntityType.Role, DomainAccessType.Write), ((int)EntityType.User, DomainAccessType.Write));

    [Fact]
    public async Task AuthorizeAsync_WithNoPermissionRequired_DoesNotReadTheContext()
    {
        var gate = new Gate(active: null, scope: null);

        await gate.AuthorizeAsync(new OpenToAnybody());

        await gate.Caller.DidNotReceive().ActiveOrganizationAsync(Arg.Any<CancellationToken>());
        await gate.Caller.DidNotReceive().PermissionsAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AuthorizeAsync_WithNoDeclaredRequirement_Refuses()
    {
        var thrown = await Should.ThrowAsync<ForbiddenException>(() => RoleWriterIn(Acme).AuthorizeAsync(new Undeclared()));

        thrown.Message.ShouldContain(nameof(Undeclared));
    }

    [Fact]
    public async Task AuthorizeAsync_WithNoActiveOrganization_Refuses()
    {
        var gate = new Gate(active: null, scope: null);

        var thrown = await Should.ThrowAsync<ForbiddenException>(() => gate.AuthorizeAsync(new ReadUsers()));

        thrown.Message.ShouldContain("no membership");
    }

    [Fact]
    public async Task AuthorizeAsync_ScopedRequest_AsksTargetOrganizationsWithTheEntityTypeId()
    {
        var gate = RoleWriterIn(Acme);
        gate.Targets.ResolveAsync((int)EntityType.Role, TargetId, Arg.Any<CancellationToken>()).Returns([AcmeNetherlands]);

        await gate.AuthorizeAsync(new WriteRole(TargetId));

        await gate.Targets.Received(1).ResolveAsync(4, TargetId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AuthorizeAsync_ScopedRequestWithAnUnknownTarget_RefusesNamingThePermission()
    {
        // Unknown and out of reach answer alike: a refusal that leaks existence answers the
        // question it refused.
        var thrown = await Should.ThrowAsync<ForbiddenException>(() => RoleWriterIn(Acme).AuthorizeAsync(new WriteRole(TargetId)));

        thrown.Message.ShouldBe("Write access over Role is required.");
    }

    [Fact]
    public async Task AuthorizeAsync_ScopedRequestWithSeveralTargetOrganizations_AllowsWhenAnyOneIsInScope()
    {
        // A user with a membership elsewhere and one in the caller's subtree is within reach.
        var gate = RoleWriterIn(Acme);
        gate.Targets.ResolveAsync(Arg.Any<int>(), TargetId, Arg.Any<CancellationToken>()).Returns([Elsewhere, AcmeNetherlands]);

        await gate.AuthorizeAsync(new WriteRole(TargetId));

        gate.Targets.ResolveAsync(Arg.Any<int>(), TargetId, Arg.Any<CancellationToken>()).Returns([Elsewhere]);
        await Should.ThrowAsync<ForbiddenException>(() => gate.AuthorizeAsync(new WriteRole(TargetId)));
    }

    [Fact]
    public async Task AuthorizeAsync_OrganizationScopedRequestNamingNone_IsGatedOnTheActiveOrganization()
    {
        // Standing in Acme NL below a membership in Acme: a create naming nobody lands there.
        var gate = new Gate(AcmeNetherlands, Acme, ((int)EntityType.User, DomainAccessType.Write));

        await gate.AuthorizeAsync(new CreateUserIn(TargetOrganizationId: null));

        await gate.Ancestry.Received(1).AncestryOfAsync(AcmeNetherlands, Arg.Any<CancellationToken>());
        await Should.ThrowAsync<ForbiddenException>(() => gate.AuthorizeAsync(new CreateUserIn(Elsewhere)));
    }

    [Fact]
    public async Task AuthorizeAsync_UntargetedRequest_IsGatedOnTheOwnScope()
    {
        await RoleWriterIn(Acme).AuthorizeAsync(new ReadUsers());

        // Holding the level without standing anywhere passes nothing.
        var nowhere = new Gate(Acme, scope: null);
        await Should.ThrowAsync<ForbiddenException>(() => nowhere.AuthorizeAsync(new ReadUsers()));
    }

    [Fact]
    public async Task AuthorizeAsync_WithAnEntityTypeNotHeld_Refuses()
    {
        var gate = new Gate(Acme, Acme, ((int)EntityType.Role, DomainAccessType.Write));

        var thrown = await Should.ThrowAsync<ForbiddenException>(() => gate.AuthorizeAsync(new ReadUsers()));

        thrown.Message.ShouldBe("Read access over User is required.");
    }

    // The gate over the real CallerContext: what counts is decided by where the caller stands,
    // not by what the cached context holds.
    private static (RequestAuthorizer Authorizer, ITargetOrganizations Targets) StandingIn(
        Guid membership,
        Guid? claim,
        params Grant[] grants)
    {
        var platform = new Guid("a2000000-0000-0000-0000-000000000001");

        var identity = Substitute.For<Kmg.Lumini.BuildingBlocks.Application.Identity.ICallerIdentity>();
        identity.Current.Returns(new Kmg.Lumini.BuildingBlocks.Application.Identity.Caller("issuer", "dana", platform, claim));

        var provider = Substitute.For<IUserContextProvider>();
        provider.GetAsync(Arg.Any<CancellationToken>())
            .Returns(new UserContext(new Guid("0d000000-0000-0000-0000-000000000001"), platform, membership, grants));

        var ancestry = Substitute.For<IOrganizationAncestry>();
        ancestry.AncestryOfAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns([]);
        ancestry.AncestryOfAsync(Acme, Arg.Any<CancellationToken>()).Returns([Acme]);
        ancestry.AncestryOfAsync(AcmeNetherlands, Arg.Any<CancellationToken>()).Returns([AcmeNetherlands, Acme]);
        ancestry.AncestryOfAsync(AcmeBelgium, Arg.Any<CancellationToken>()).Returns([AcmeBelgium, Acme]);

        var targets = Substitute.For<ITargetOrganizations>();

        return (new RequestAuthorizer(identity, new CallerContext(identity, provider, ancestry), ancestry, targets), targets);
    }

    [Fact]
    public async Task AuthorizeAsync_GrantOnlyFromARoleBelowTheActiveOrganization_IsForbidden()
    {
        // Role Write comes only from a role defined in Acme NL; the caller stands in Acme.
        var (gate, targets) = StandingIn(Acme, claim: null,
            new Grant((int)EntityType.Role, DomainAccessType.Write, AcmeNetherlands));
        targets.ResolveAsync(Arg.Any<int>(), TargetId, Arg.Any<CancellationToken>()).Returns([AcmeNetherlands]);

        await Should.ThrowAsync<ForbiddenException>(
            () => gate.AuthorizeAsync(new WriteRole(TargetId), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AuthorizeAsync_StandingAtAChild_AllowsTheParentAndASiblingThroughARoleAtTheMembership()
    {
        var (gate, targets) = StandingIn(Acme, claim: AcmeNetherlands,
            new Grant((int)EntityType.Role, DomainAccessType.Write, Acme));

        targets.ResolveAsync(Arg.Any<int>(), TargetId, Arg.Any<CancellationToken>()).Returns([Acme]);
        await gate.AuthorizeAsync(new WriteRole(TargetId), TestContext.Current.CancellationToken);

        targets.ResolveAsync(Arg.Any<int>(), TargetId, Arg.Any<CancellationToken>()).Returns([AcmeBelgium]);
        await gate.AuthorizeAsync(new WriteRole(TargetId), TestContext.Current.CancellationToken);
    }

    // A service calling on its own behalf: admitted by name, by nothing else, and never on a
    // contract open to any person.
    private static Gate AsService(string name)
    {
        var gate = new Gate(Acme, Acme, ((int)EntityType.Application, DomainAccessType.Write));
        gate.Identity.Service.Returns(new ServiceCaller(name));
        return gate;
    }

    [Fact]
    public async Task AuthorizeAsync_ServiceNamedByTheRequest_Allows()
    {
        await AsService("platform").AuthorizeAsync(new OnlyForPlatform());
    }

    [Fact]
    public async Task AuthorizeAsync_ServiceNotNamedByTheRequest_IsForbidden()
    {
        var thrown = await Should.ThrowAsync<ForbiddenException>(() => AsService("customer").AuthorizeAsync(new OnlyForPlatform()));

        thrown.Message.ShouldBe("'OnlyForPlatform' does not admit the service 'customer'.");
    }

    [Fact]
    public async Task AuthorizeAsync_ServiceOnANoPermissionRequiredRequest_IsForbidden()
    {
        await Should.ThrowAsync<ForbiddenException>(() => AsService("platform").AuthorizeAsync(new OpenToAnybody()));
    }

    [Fact]
    public async Task AuthorizeAsync_ServiceNamedByTheRequest_ReadsNoUserContext()
    {
        var gate = AsService("platform");

        await gate.AuthorizeAsync(new ReadApplicationsAlsoForPlatform());

        await gate.Caller.DidNotReceive().ActiveOrganizationAsync(Arg.Any<CancellationToken>());
        await gate.Caller.DidNotReceive().PermissionsAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AuthorizeAsync_PersonOnARequestThatAllowsAService_StillNeedsThePermission()
    {
        var withoutTheGrant = new Gate(Acme, Acme, ((int)EntityType.Role, DomainAccessType.Write));
        withoutTheGrant.Identity.Current.Returns(new Caller("issuer", "dana"));
        var withTheGrant = new Gate(Acme, Acme, ((int)EntityType.Application, DomainAccessType.Read));
        withTheGrant.Identity.Current.Returns(new Caller("issuer", "dana"));

        await Should.ThrowAsync<ForbiddenException>(() => withoutTheGrant.AuthorizeAsync(new ReadApplicationsAlsoForPlatform()));
        await withTheGrant.AuthorizeAsync(new ReadApplicationsAlsoForPlatform());
    }

    [Fact]
    public async Task AuthorizeAsync_PersonOnARequestDeclaringOnlyAService_IsForbidden()
    {
        var gate = new Gate(Acme, Acme, ((int)EntityType.Application, DomainAccessType.Write));
        gate.Identity.Current.Returns(new Caller("issuer", "dana"));

        await Should.ThrowAsync<ForbiddenException>(() => gate.AuthorizeAsync(new OnlyForPlatform()));
    }

    [Fact]
    public async Task AuthorizeAsync_NobodyOnARequestDeclaringOnlyAService_IsNotAuthenticated()
    {
        // No token, an expired one, an issuer nobody trusts: who you are comes first.
        var gate = new Gate(active: null, scope: null);

        await Should.ThrowAsync<NotAuthenticatedException>(() => gate.AuthorizeAsync(new OnlyForPlatform()));
    }
}
