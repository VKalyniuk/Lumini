using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Caching;

namespace Kmg.Lumini.BuildingBlocks.Application.UnitTests.Authorization;

public class OrganizationAncestryTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");

    private static readonly string Key = AuthorizationCacheKeys.OrganizationAncestry(AcmeNetherlands);

    // A cache that holds nothing. Configured, not left to the substitute: for an interface type
    // like IReadOnlyList NSubstitute would hand back a non-null stand-in, which reads as a hit.
    private static ICacheReader EmptyCache()
    {
        var cache = Substitute.For<ICacheReader>();
        cache.GetAsync<IReadOnlyList<Guid>>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((IReadOnlyList<Guid>?)null);
        return cache;
    }

    private static IOrganizationAncestrySource Source(params Guid[] ancestry)
    {
        var source = Substitute.For<IOrganizationAncestrySource>();
        source.LoadAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(ancestry);
        return source;
    }

    [Fact]
    public async Task AncestryOf_WhenCached_DoesNotAskTheSource()
    {
        var cache = Substitute.For<ICacheReader>();
        cache.GetAsync<IReadOnlyList<Guid>>(Key, Arg.Any<CancellationToken>()).Returns([AcmeNetherlands, Acme]);
        var source = Source(AcmeNetherlands, Acme);

        var ancestry = await new OrganizationAncestry(source, cache)
            .AncestryOfAsync(AcmeNetherlands, TestContext.Current.CancellationToken);

        ancestry.ShouldBe([AcmeNetherlands, Acme]);
        await source.DidNotReceive().LoadAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AncestryOf_OnACacheMiss_ReturnsTheSourcesAnswer()
    {
        // Writing the answer is the owner's job (Access's CachingOrganizationAncestrySource);
        // the gate only reads.
        var source = Source(AcmeNetherlands, Acme);

        var ancestry = await new OrganizationAncestry(source, EmptyCache())
            .AncestryOfAsync(AcmeNetherlands, TestContext.Current.CancellationToken);

        ancestry.ShouldBe([AcmeNetherlands, Acme]);
        await source.Received(1).LoadAsync(AcmeNetherlands, Arg.Any<CancellationToken>());
    }
}
