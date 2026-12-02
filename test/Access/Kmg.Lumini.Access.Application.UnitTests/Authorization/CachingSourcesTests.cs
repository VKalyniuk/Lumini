using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Kmg.Lumini.Access.Application.Roles.ReadModels;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Users;

namespace Kmg.Lumini.Access.Application.UnitTests.Authorization;

// Access owns the authorization data, so it is the one writer of the cached caller and the
// cached ancestries: the gate in every service only reads them. These pin what the writer
// keeps, for how long, and what it never keeps.
public class CachingSourcesTests
{
    private static readonly Guid DanaId = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid PlatformApp = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid Root = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid Unknown = new("0f000000-0000-0000-0000-000000000001");

    private static IReadDb Db()
    {
        var db = Substitute.For<IReadDb>();
        db.Users.Returns(new[] { new UserReadModel { Id = DanaId, FirstName = "Dana" } }.AsQueryable());
        db.UserIdentities.Returns(new[]
        {
            new UserIdentityReadModel { UserId = DanaId, Issuer = UserIdentity.LocalIssuer, Subject = "dana" }
        }.AsQueryable());
        db.UserMemberships.Returns(new[]
        {
            new UserMembershipReadModel { UserId = DanaId, ApplicationId = PlatformApp, OrganizationId = Acme }
        }.AsQueryable());
        db.UserRoles.Returns(Array.Empty<UserRoleReadModel>().AsQueryable());
        db.RoleAccesses.Returns(Array.Empty<RoleAccessReadModel>().AsQueryable());
        db.OrganizationClosures.Returns(new[]
        {
            new OrganizationClosureReadModel { AncestorId = Acme, DescendantId = Acme, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = Root, DescendantId = Acme, Depth = 1 }
        }.AsQueryable());

        return db;
    }

    private static Task<UserContext?> LoadContext(ICacheService cache, string subject) =>
        new CachingUserContextSource(new UserContextSource(Db()), cache)
            .LoadAsync(PlatformApp, UserIdentity.LocalIssuer, subject, TestContext.Current.CancellationToken);

    [Fact]
    public async Task CachingUserContextSource_OnALoad_StoresBothEntriesWithTheBackstopLifetime()
    {
        var cache = Substitute.For<ICacheService>();

        var context = (await LoadContext(cache, "dana")).ShouldNotBeNull();

        await cache.Received(1).SetAsync(
            AuthorizationCacheKeys.Identity(UserIdentity.LocalIssuer, "dana"),
            DanaId,
            AuthorizationCacheKeys.BackstopLifetime,
            Arg.Any<CancellationToken>());
        await cache.Received(1).SetAsync(
            AuthorizationCacheKeys.UserContext(DanaId, PlatformApp),
            context,
            AuthorizationCacheKeys.BackstopLifetime,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CachingUserContextSource_WhenTheIdentityMapsToNoUser_StoresNothing()
    {
        // A "nobody" cached now would hide the user this identity is given a minute later.
        var cache = Substitute.For<ICacheService>();

        (await LoadContext(cache, "nobody")).ShouldBeNull();

        await cache.DidNotReceive().SetAsync(
            Arg.Any<string>(), Arg.Any<Guid>(), Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>());
        await cache.DidNotReceive().SetAsync(
            Arg.Any<string>(), Arg.Any<UserContext>(), Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CachingOrganizationAncestrySource_WithAKnownOrganization_StoresTheAncestryWithNoExpiry()
    {
        // Organizations never move: an ancestry stays true until its organization is deleted,
        // and deleting it removes the entry.
        var cache = Substitute.For<ICacheService>();

        var ancestry = await new CachingOrganizationAncestrySource(new OrganizationAncestrySource(Db()), cache)
            .LoadAsync(Acme, TestContext.Current.CancellationToken);

        ancestry.ShouldBe([Acme, Root]);
        await cache.Received(1).SetAsync(
            AuthorizationCacheKeys.OrganizationAncestry(Acme), ancestry, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CachingOrganizationAncestrySource_WithAnUnknownOrganization_StoresNothing()
    {
        // An unknown organization: caching "none" would hide one created a moment later.
        var cache = Substitute.For<ICacheService>();

        var ancestry = await new CachingOrganizationAncestrySource(new OrganizationAncestrySource(Db()), cache)
            .LoadAsync(Unknown, TestContext.Current.CancellationToken);

        ancestry.ShouldBeEmpty();
        await cache.DidNotReceive().SetAsync(
            Arg.Any<string>(), Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>());
    }
}
