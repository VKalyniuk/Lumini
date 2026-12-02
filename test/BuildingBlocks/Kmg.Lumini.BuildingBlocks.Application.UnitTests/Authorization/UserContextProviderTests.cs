using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;

namespace Kmg.Lumini.BuildingBlocks.Application.UnitTests.Authorization;

// Who the caller is used to cost four queries a request. These pin that a cached caller costs
// none of them. The provider only reads: what it is handed on a miss is written by the owner
// of the authorization data (Access's CachingUserContextSource), never here.
public class UserContextProviderTests
{
    private const string Issuer = "https://login.example.com";
    private const string Subject = "dana";

    private static readonly Guid Dana = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid Platform = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");

    private static readonly string IdentityKey = AuthorizationCacheKeys.Identity(Issuer, Subject);
    private static readonly string ContextKey = AuthorizationCacheKeys.UserContext(Dana, Platform);

    private static UserContext Context(Guid? application = null) =>
        new(Dana, application ?? Platform, Acme, [new Grant(2, AccessType.Write)]);

    private static ICallerIdentity Caller(Guid? application = null)
    {
        var identity = Substitute.For<ICallerIdentity>();
        identity.Current.Returns(new Caller(Issuer, Subject, application ?? Platform));
        return identity;
    }

    private static IUserContextSource Source(UserContext? answer)
    {
        var source = Substitute.For<IUserContextSource>();
        source.LoadAsync(Arg.Any<Guid?>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(answer);
        return source;
    }

    private static ICacheReader Cache(Guid? userId = null, UserContext? context = null)
    {
        var cache = Substitute.For<ICacheReader>();
        cache.GetAsync<Guid?>(IdentityKey, Arg.Any<CancellationToken>()).Returns(userId);
        cache.GetAsync<UserContext>(ContextKey, Arg.Any<CancellationToken>()).Returns(context);
        return cache;
    }

    [Fact]
    public async Task GetAsync_WhenTheContextIsCached_DoesNotAskTheSource()
    {
        var source = Source(Context());
        var provider = new UserContextProvider(Caller(), source, Cache(Dana, Context()));

        var context = await provider.GetAsync(TestContext.Current.CancellationToken);

        context.UserId.ShouldBe(Dana);
        await source.DidNotReceive().LoadAsync(
            Arg.Any<Guid?>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetAsync_OnACacheMiss_ReturnsTheSourcesContext()
    {
        var source = Source(Context());
        var provider = new UserContextProvider(Caller(), source, Cache());

        var context = await provider.GetAsync(TestContext.Current.CancellationToken);

        context.MembershipOrganizationId.ShouldBe(Acme);
        await source.Received(1).LoadAsync(Platform, Issuer, Subject, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetAsync_WhenTheIdentityIsCachedButTheContextIsNot_AsksTheSourceOnce()
    {
        // A role change removed the context but not the identity: one source call rebuilds it.
        var source = Source(Context());
        var provider = new UserContextProvider(Caller(), source, Cache(userId: Dana));

        await provider.GetAsync(TestContext.Current.CancellationToken);

        await source.Received(1).LoadAsync(Platform, Issuer, Subject, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetAsync_CalledTwiceInOneRequest_ReadsTheCacheOnce()
    {
        var cache = Cache(Dana, Context());
        var provider = new UserContextProvider(Caller(), Source(Context()), cache);

        var first = await provider.GetAsync(TestContext.Current.CancellationToken);
        var second = await provider.GetAsync(TestContext.Current.CancellationToken);

        second.ShouldBeSameAs(first);
        await cache.Received(1).GetAsync<Guid?>(IdentityKey, Arg.Any<CancellationToken>());
        await cache.Received(1).GetAsync<UserContext>(ContextKey, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetAsync_WithNoCaller_ThrowsNotAuthenticated()
    {
        var identity = Substitute.For<ICallerIdentity>();
        identity.Current.Returns((Caller?)null);
        var provider = new UserContextProvider(identity, Source(Context()), Cache());

        await Should.ThrowAsync<NotAuthenticatedException>(() => provider.GetAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GetAsync_WhenTheSourceFindsNoUser_ThrowsForbidden()
    {
        var provider = new UserContextProvider(Caller(), Source(null), Cache());

        await Should.ThrowAsync<ForbiddenException>(() => provider.GetAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GetAsync_WithNoApplication_KeysTheContextOnNone()
    {
        var identity = Substitute.For<ICallerIdentity>();
        identity.Current.Returns(new Caller(Issuer, Subject));
        var cache = Substitute.For<ICacheReader>();
        cache.GetAsync<Guid?>(IdentityKey, Arg.Any<CancellationToken>()).Returns(Dana);
        var source = Source(new UserContext(Dana, null, null, []));
        var provider = new UserContextProvider(identity, source, cache);

        await provider.GetAsync(TestContext.Current.CancellationToken);

        await cache.Received(1).GetAsync<UserContext>(
            AuthorizationCacheKeys.UserContext(Dana, applicationId: null),
            Arg.Any<CancellationToken>());
        await source.Received(1).LoadAsync(null, Issuer, Subject, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetAsync_WhenTheCacheThrows_PropagatesWithoutAskingTheSource()
    {
        // The cache is in the same database as the source: a fallback would not rescue the
        // request, only hide the outage.
        var cache = Substitute.For<ICacheReader>();
        cache.GetAsync<Guid?>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<Guid?>(new InvalidOperationException("the database is gone")));
        var source = Source(Context());
        var provider = new UserContextProvider(Caller(), source, cache);

        await Should.ThrowAsync<InvalidOperationException>(() => provider.GetAsync(TestContext.Current.CancellationToken));

        await source.DidNotReceive().LoadAsync(
            Arg.Any<Guid?>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
