using Kmg.Lumini.BuildingBlocks.Application.Queries;

namespace Kmg.Lumini.BuildingBlocks.Application.UnitTests.Queries;

// Driven through an in-memory IQueryable (synchronous provider). The async EF path
// is exercised by the integration tier.
public class QueryableExtensionsTests
{
    private static IQueryable<int> Source() => Enumerable.Range(1, 5).AsQueryable();

    [Fact]
    public async Task ToPaginatedListAsync_ReturnsWholeSetAndTotalCount()
    {
        var result = await Source().ToPaginatedListAsync(skip: 0, take: 50, TestContext.Current.CancellationToken);

        result.Items.ShouldBe([1, 2, 3, 4, 5]);
        result.TotalCount.ShouldBe(5);
        result.Skip.ShouldBe(0);
        result.Take.ShouldBe(50);
    }

    [Fact]
    public async Task ToPaginatedListAsync_AppliesSkipAndTake_WindowOnly()
    {
        var result = await Source().ToPaginatedListAsync(skip: 2, take: 2, TestContext.Current.CancellationToken);

        result.Items.ShouldBe([3, 4]);
        result.Skip.ShouldBe(2);
        result.Take.ShouldBe(2);
        // TotalCount reflects the full set, not the page size.
        result.TotalCount.ShouldBe(5);
    }

    [Fact]
    public async Task ToPaginatedListAsync_WhenSkipExceedsCount_ReturnsEmptyPageWithFullTotal()
    {
        var result = await Source().ToPaginatedListAsync(skip: 10, take: 5, TestContext.Current.CancellationToken);

        result.Items.ShouldBeEmpty();
        result.TotalCount.ShouldBe(5);
    }

    [Fact]
    public async Task ToPaginatedListAsync_WhenTakeIsZero_ReturnsEmptyPage()
    {
        var result = await Source().ToPaginatedListAsync(skip: 0, take: 0, TestContext.Current.CancellationToken);

        result.Items.ShouldBeEmpty();
        result.TotalCount.ShouldBe(5);
    }

    [Fact]
    public async Task AnyAsync_WhenTheQueryMatchesSomething_IsTrue()
    {
        var query = new[] { 1, 2, 3 }.AsQueryable().Where(value => value > 2);

        (await query.AnyAsync(TestContext.Current.CancellationToken)).ShouldBeTrue();
    }

    [Fact]
    public async Task AnyAsync_WhenTheQueryMatchesNothing_IsFalse()
    {
        // The point of the helper: an in-memory queryable has no async provider, and EF's
        // own AnyAsync throws on one. A handler guarding a rule has to work in both.
        var query = new[] { 1, 2, 3 }.AsQueryable().Where(value => value > 9);

        (await query.AnyAsync(TestContext.Current.CancellationToken)).ShouldBeFalse();
    }
}
