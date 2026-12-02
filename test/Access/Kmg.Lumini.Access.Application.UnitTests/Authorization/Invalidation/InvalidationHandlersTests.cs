using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Application.Authorization.Invalidation;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Organizations.Events;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Roles.Events;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;

namespace Kmg.Lumini.Access.Application.UnitTests.Authorization.Invalidation;

// Every change that alters who somebody is or what they hold has to name the entries it makes
// stale. A handler that queues the wrong key, or none, leaves the old answer standing for up
// to an hour - a revoked grant that still works.
public class InvalidationHandlersTests
{
    private static readonly Guid Dana = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid Otto = new("0d000000-0000-0000-0000-000000000002");
    private static readonly Guid Platform = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid Billing = new("a2000000-0000-0000-0000-000000000002");
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");
    private static readonly Guid AuditorRole = new("0e000000-0000-0000-0000-000000000001");
    private static readonly Guid OtherRole = new("0e000000-0000-0000-0000-000000000002");

    private static DomainEventNotification<T> Notify<T>(T domainEvent)
        where T : Kmg.Lumini.BuildingBlocks.Domain.Events.IDomainEvent => new(domainEvent);

    // Dana holds the Auditor role in the Platform and in Billing; Otto holds it in the Platform;
    // Otto also holds another role nobody touches here.
    private static InvalidateRoleHolders RoleHolders(ICacheInvalidation invalidation)
    {
        var db = Substitute.For<IReadDb>();
        db.UserRoles.Returns(new[]
        {
            new UserRoleReadModel { UserId = Dana, ApplicationId = Platform, RoleId = AuditorRole },
            new UserRoleReadModel { UserId = Dana, ApplicationId = Billing, RoleId = AuditorRole },
            new UserRoleReadModel { UserId = Otto, ApplicationId = Platform, RoleId = AuditorRole },
            new UserRoleReadModel { UserId = Otto, ApplicationId = Billing, RoleId = OtherRole }
        }.AsQueryable());

        return new InvalidateRoleHolders(db, invalidation);
    }

    private static string[] HoldersOfTheAuditorRole =>
    [
        AuthorizationCacheKeys.UserContext(Dana, Platform),
        AuthorizationCacheKeys.UserContext(Dana, Billing),
        AuthorizationCacheKeys.UserContext(Otto, Platform)
    ];

    private static void ShouldHaveQueuedExactly(ICacheInvalidation invalidation, params string[] keys)
    {
        var queued = invalidation.ReceivedCalls()
            .Where(call => call.GetMethodInfo().Name == nameof(ICacheInvalidation.Remove))
            .Select(call => (string)call.GetArguments()[0]!)
            .ToList();

        queued.ShouldBe(keys, ignoreOrder: true);
    }

    [Fact]
    public async Task Handle_RoleAccessGranted_QueuesTheContextOfEveryHolderInTheirApplication()
    {
        var invalidation = Substitute.For<ICacheInvalidation>();

        await RoleHolders(invalidation).Handle(
            Notify(new RoleAccessGrantedDomainEvent(new RoleId(AuditorRole), EntityTypeAccess.User.Id, AccessType.Write)),
            TestContext.Current.CancellationToken);

        ShouldHaveQueuedExactly(invalidation, HoldersOfTheAuditorRole);
    }

    [Fact]
    public async Task Handle_RoleAccessRevoked_QueuesTheContextOfEveryHolderInTheirApplication()
    {
        var invalidation = Substitute.For<ICacheInvalidation>();

        await RoleHolders(invalidation).Handle(
            Notify(new RoleAccessRevokedDomainEvent(new RoleId(AuditorRole), EntityTypeAccess.User.Id)),
            TestContext.Current.CancellationToken);

        ShouldHaveQueuedExactly(invalidation, HoldersOfTheAuditorRole);
    }

    [Fact]
    public async Task Handle_RoleAssignedToUser_QueuesThatUsersContextInThatApplication()
    {
        var invalidation = Substitute.For<ICacheInvalidation>();

        await new InvalidateUserContext(invalidation).Handle(
            Notify(new RoleAssignedToUserDomainEvent(new UserId(Dana), new ApplicationId(Billing), new RoleId(AuditorRole))),
            TestContext.Current.CancellationToken);

        ShouldHaveQueuedExactly(invalidation, AuthorizationCacheKeys.UserContext(Dana, Billing));
    }

    [Fact]
    public async Task Handle_RoleRemovedFromUser_QueuesThatUsersContextInThatApplication()
    {
        var invalidation = Substitute.For<ICacheInvalidation>();

        await new InvalidateUserContext(invalidation).Handle(
            Notify(new RoleRemovedFromUserDomainEvent(new UserId(Dana), new ApplicationId(Platform), new RoleId(AuditorRole))),
            TestContext.Current.CancellationToken);

        ShouldHaveQueuedExactly(invalidation, AuthorizationCacheKeys.UserContext(Dana, Platform));
    }

    [Fact]
    public async Task Handle_UserJoinedOrganization_QueuesThatUsersContextInThatApplication()
    {
        var invalidation = Substitute.For<ICacheInvalidation>();

        await new InvalidateUserContext(invalidation).Handle(
            Notify(new UserJoinedOrganizationDomainEvent(new UserId(Dana), new ApplicationId(Billing), new OrganizationId(Globex))),
            TestContext.Current.CancellationToken);

        ShouldHaveQueuedExactly(invalidation, AuthorizationCacheKeys.UserContext(Dana, Billing));
    }

    [Fact]
    public async Task Handle_UserLeftOrganization_QueuesThatUsersContextInThatApplication()
    {
        var invalidation = Substitute.For<ICacheInvalidation>();

        await new InvalidateUserContext(invalidation).Handle(
            Notify(new UserLeftOrganizationDomainEvent(new UserId(Dana), new ApplicationId(Billing), new OrganizationId(Globex))),
            TestContext.Current.CancellationToken);

        ShouldHaveQueuedExactly(invalidation, AuthorizationCacheKeys.UserContext(Dana, Billing));
    }

    [Fact]
    public async Task Handle_UserMembershipMoved_QueuesThatUsersContextInThatApplication()
    {
        var invalidation = Substitute.For<ICacheInvalidation>();

        await new InvalidateUserContext(invalidation).Handle(
            Notify(new UserMembershipMovedDomainEvent(
                new UserId(Dana), new ApplicationId(Platform), new OrganizationId(Acme), new OrganizationId(Globex))),
            TestContext.Current.CancellationToken);

        ShouldHaveQueuedExactly(invalidation, AuthorizationCacheKeys.UserContext(Dana, Platform));
    }

    [Fact]
    public async Task Handle_UserIdentityRemoved_QueuesTheIdentity()
    {
        // A removed identity must stop signing in as its user.
        var invalidation = Substitute.For<ICacheInvalidation>();

        await new InvalidateIdentity(invalidation).Handle(
            Notify(new UserIdentityRemovedDomainEvent(new UserId(Dana), "https://login.example.com", "Dana")),
            TestContext.Current.CancellationToken);

        ShouldHaveQueuedExactly(invalidation, AuthorizationCacheKeys.Identity("https://login.example.com", "Dana"));
    }

    [Fact]
    public async Task Handle_UserIdentityAdded_QueuesTheIdentity()
    {
        var invalidation = Substitute.For<ICacheInvalidation>();

        await new InvalidateIdentity(invalidation).Handle(
            Notify(new UserIdentityAddedDomainEvent(new UserId(Dana), "https://login.example.com", "Dana")),
            TestContext.Current.CancellationToken);

        ShouldHaveQueuedExactly(invalidation, AuthorizationCacheKeys.Identity("https://login.example.com", "Dana"));
    }

    [Fact]
    public async Task Handle_OrganizationDeleted_QueuesItsAncestry()
    {
        var invalidation = Substitute.For<ICacheInvalidation>();

        await new InvalidateOrganizationAncestry(invalidation).Handle(
            Notify(new OrganizationDeletedDomainEvent(new OrganizationId(Globex))),
            TestContext.Current.CancellationToken);

        ShouldHaveQueuedExactly(invalidation, AuthorizationCacheKeys.OrganizationAncestry(Globex));
    }
}
