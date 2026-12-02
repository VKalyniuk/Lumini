using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;

namespace Kmg.Lumini.Access.Application.UnitTests.TestDoubles;

/// <summary>
/// The BuildingBlocks gate and caller scope composed over Access's sources, as
/// <c>AddApplication</c> composes them, with a cache that holds nothing: every answer comes
/// from the read model a test sets up, which is what the verdicts are pinned against.
/// </summary>
internal static class SharedGate
{
    /// <summary>
    /// A cache that misses on every read and accepts every write. The miss is configured, not
    /// left to the substitute: for an interface type like IReadOnlyList NSubstitute would hand
    /// back a non-null stand-in, which reads as a hit.
    /// </summary>
    public static ICacheService EmptyCache()
    {
        var cache = Substitute.For<ICacheService>();
        cache.GetAsync<IReadOnlyList<Guid>>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((IReadOnlyList<Guid>?)null);
        cache.GetAsync<UserContext>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((UserContext?)null);
        cache.GetAsync<Guid?>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((Guid?)null);
        return cache;
    }

    private sealed record Composition(
        IUserContextProvider Provider,
        IOrganizationAncestry Ancestry,
        ICallerContext Context);

    private static Composition Compose(ICallerIdentity identity, IReadDb db)
    {
        var cache = EmptyCache();
        var provider = new UserContextProvider(identity, new UserContextSource(db), cache);
        var ancestry = new OrganizationAncestry(new OrganizationAncestrySource(db), cache);

        return new Composition(provider, ancestry, new CallerContext(identity, provider, ancestry));
    }

    public static CallerScope Scope(ICallerIdentity identity, IReadDb db)
    {
        var composed = Compose(identity, db);

        return new CallerScope(composed.Context, composed.Provider, db);
    }

    public static RequestAuthorizer Authorizer(ICallerIdentity identity, IReadDb db)
    {
        var composed = Compose(identity, db);

        return new RequestAuthorizer(identity, composed.Context, composed.Ancestry, new TargetOrganizations(db));
    }
}
