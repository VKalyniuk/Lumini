using Kmg.Lumini.LeadGenSearch.Domain.Searches;

namespace Kmg.Lumini.LeadGenSearch.Domain.UnitTests.Searches;

public class SearchTests
{
    private const string Source = "google-places";

    private static readonly Guid OrganizationId = new("a1000000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset StartedAt = new(2026, 10, 30, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset FinishedAt = StartedAt.AddSeconds(5);

    private static Search Started() => Search.Start(OrganizationId, "plumbers", "Utrecht", StartedAt);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Start_BlankLocation_ThrowsEnterALocation(string? location)
    {
        var exception = Should.Throw<ArgumentException>(() => Search.Start(OrganizationId, "plumbers", location!, StartedAt));

        exception.Message.ShouldBe("Enter a location.");
        exception.ParamName.ShouldBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Start_BlankQuery_ThrowsEnterWhatToSearchFor(string? query)
    {
        var exception = Should.Throw<ArgumentException>(() => Search.Start(OrganizationId, query!, "Utrecht", StartedAt));

        exception.Message.ShouldBe("Enter what to search for.");
        exception.ParamName.ShouldBeNull();
    }

    [Fact]
    public void Start_201CharLocation_ThrowsLocationTooLong()
    {
        var exception = Should.Throw<ArgumentException>(
            () => Search.Start(OrganizationId, "plumbers", new string('a', 201), StartedAt));

        exception.Message.ShouldBe("Location must be 200 characters or fewer.");
        exception.ParamName.ShouldBeNull();
        Search.Start(OrganizationId, "plumbers", new string('a', 200), StartedAt).Location.Length.ShouldBe(200);
    }

    [Fact]
    public void Start_201CharQuery_ThrowsSearchTextTooLong()
    {
        var exception = Should.Throw<ArgumentException>(
            () => Search.Start(OrganizationId, new string('q', 201), "Utrecht", StartedAt));

        exception.Message.ShouldBe("Search text must be 200 characters or fewer.");
        exception.ParamName.ShouldBeNull();
        Search.Start(OrganizationId, new string('q', 200), "Utrecht", StartedAt).Query.Length.ShouldBe(200);
    }

    [Fact]
    public void Start_Input_IsTrimmed()
    {
        // 200 characters inside the padding: the limit applies to the trimmed text.
        var query = new string('q', 200);

        var search = Search.Start(OrganizationId, $"  {query}  ", "\tКиїв \n", StartedAt);

        search.Query.ShouldBe(query);
        search.Location.ShouldBe("Київ");
        search.OrganizationId.ShouldBe(OrganizationId);
        search.StartedAt.ShouldBe(StartedAt);
        search.FinishedAt.ShouldBeNull();
        search.Results.ShouldBeEmpty();
    }

    [Fact]
    public void Search_Complete_SetsStatusCountAndFinishedAt()
    {
        var search = Started();
        search.AddResult(Source, "place-1");
        search.AddResult(Source, "place-2");

        search.Complete(providerRequestCount: 1, FinishedAt);

        search.Status.ShouldBe(SearchStatus.Completed);
        search.IncompleteReason.ShouldBe(SearchIncompleteReason.None);
        search.ResultCount.ShouldBe(2);
        search.ProviderRequestCount.ShouldBe(1);
        search.FinishedAt.ShouldBe(FinishedAt);
        Should.Throw<InvalidOperationException>(() => search.AddResult(Source, "place-3"));
        Should.Throw<InvalidOperationException>(() => search.Complete(1, FinishedAt));
    }

    [Fact]
    public void Search_PartialOrFailed_RequiresAnIncompleteReason()
    {
        var withResult = Started();
        withResult.AddResult(Source, "place-1");
        var withoutResult = Started();

        Should.Throw<ArgumentException>(() => withResult.Stop(SearchIncompleteReason.None, 1, FinishedAt));
        withResult.FinishedAt.ShouldBeNull();

        withResult.Stop(SearchIncompleteReason.Timeout, 2, FinishedAt);
        withoutResult.Stop(SearchIncompleteReason.SourceUnavailable, 1, FinishedAt);

        withResult.Status.ShouldBe(SearchStatus.Partial);
        withResult.IncompleteReason.ShouldBe(SearchIncompleteReason.Timeout);
        withResult.ResultCount.ShouldBe(1);
        withResult.ProviderRequestCount.ShouldBe(2);
        withoutResult.Status.ShouldBe(SearchStatus.Failed);
        withoutResult.IncompleteReason.ShouldBe(SearchIncompleteReason.SourceUnavailable);
        withoutResult.ResultCount.ShouldBe(0);
        withoutResult.FinishedAt.ShouldBe(FinishedAt);
    }

    [Fact]
    public void Search_DuplicatePlaceId_KeepsOneResultWithContiguousRanks()
    {
        var search = Started();

        search.AddResult(Source, "place-1").ShouldBeTrue();
        search.AddResult(Source, "place-2").ShouldBeTrue();
        search.AddResult(Source, "place-1").ShouldBeFalse();
        search.AddResult(Source, "place-3").ShouldBeTrue();
        search.Complete(3, FinishedAt);

        search.Results.Select(r => (r.Rank, r.SourcePlaceId)).ShouldBe([(1, "place-1"), (2, "place-2"), (3, "place-3")]);
        search.Results.ShouldAllBe(r => r.SearchId == search.Id && r.Source == Source);
        search.ResultCount.ShouldBe(3);
    }
}
