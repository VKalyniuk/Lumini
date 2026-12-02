using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.LeadGenSearch.Application.Searches;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using Kmg.Lumini.LeadGenSearch.Application.UnitTests.TestDoubles;
using Kmg.Lumini.LeadGenSearch.Domain.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using ContractSearchStatus = Kmg.Lumini.LeadGenSearch.Sdk.Searches.SearchStatus;
using SearchStatus = Kmg.Lumini.LeadGenSearch.Domain.Searches.SearchStatus;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests.Searches;

public class RunSearchTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset Now = new(2026, 10, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _clock = new(Now);
    private readonly ISearchRepository _searches = Substitute.For<ISearchRepository>();
    private readonly ISearchQuota _quota = Substitute.For<ISearchQuota>();
    private readonly FakeSource _source = new();
    private readonly CapturingLogger<RunSearch> _logger = new();
    private readonly ISourceUsagePolicy _sourceUsage = Substitute.For<ISourceUsagePolicy>();

    public RunSearchTests()
    {
        _sourceUsage.CanRunSearch.Returns(true);
        _quota.TryReserveSearchAsync(default, default, default, default).ReturnsForAnyArgs(true);
        _quota.TryReserveSourceRequestAsync(default!, default, default, default).ReturnsForAnyArgs(true);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>A source answering each call with the next page, recording what it was asked.</summary>
    private sealed class FakeSource : IBusinessSource
    {
        private readonly Queue<Func<CancellationToken, Task<BusinessSourcePage>>> _pages = new();

        public List<(BusinessSourceQuery Query, string? PageToken)> Calls { get; } = [];

        public FakeSource Then(Func<CancellationToken, BusinessSourcePage> page) =>
            ThenAsync(cancellationToken => Task.FromResult(page(cancellationToken)));

        public FakeSource ThenAsync(Func<CancellationToken, Task<BusinessSourcePage>> page)
        {
            _pages.Enqueue(page);
            return this;
        }

        public FakeSource Then(BusinessSourcePage page) => Then(_ => page);

        public FakeSource ThenFail() => Then(_ => throw new BusinessSourceUnavailableException("The source failed."));

        public Task<BusinessSourcePage> SearchAsync(
            BusinessSourceQuery query,
            string? pageToken,
            CancellationToken cancellationToken = default)
        {
            Calls.Add((query, pageToken));
            return _pages.Dequeue()(cancellationToken);
        }
    }

    private static FoundBusinessDto Business(string placeId) =>
        new(0, placeId, $"Business {placeId}", null, null, null, null, null, null, null, null);

    // Places <prefix>-<from> .. <prefix>-<from + count - 1>, each ranked by its position on the page.
    private static BusinessSourcePage Page(int from, int count, string? next, string prefix = "place") =>
        new(Enumerable.Range(from, count).Select((n, i) => Business($"{prefix}-{n}") with { Rank = i + 1 }).ToList(), next);

    private static ICallerContext StandingIn(Guid? active)
    {
        var context = Substitute.For<ICallerContext>();
        context.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns(active);
        return context;
    }

    private RunSearch Handler(Guid? active = null, SearchOptions? options = null) =>
        new(_searches, _quota, _source, _sourceUsage, StandingIn(active ?? Acme), options ?? new SearchOptions(), new SourceZone(TimeZoneInfo.Utc), _clock, _logger);

    private static RunSearchCommand Command(string query = "dentists", string location = "Utrecht", Guid? organizationId = null) =>
        new() { OrganizationId = organizationId, Query = query, Location = location };

    private Search Stored() =>
        (Search)_searches.ReceivedCalls()
            .Single(call => call.GetMethodInfo().Name == nameof(ISearchRepository.AddAsync))
            .GetArguments()[0]!;

    private Task<SearchRunDto> Run(
        RunSearchCommand? command = null,
        CancellationToken? cancellationToken = null,
        SearchOptions? options = null) =>
        Handler(options: options).Handle(command ?? Command(), cancellationToken ?? Token);

    private async Task ReservedSourceRequests(int count) =>
        await _quota.Received(count).TryReserveSourceRequestAsync(
            "google-places", new DateOnly(2026, 10, 1), 900, Arg.Any<CancellationToken>());

    private async Task StoresNothing() =>
        await _searches.DidNotReceiveWithAnyArgs().AddAsync(default!, default);

    [Fact]
    public async Task Handle_InvalidInput_ReservesNothingAndCallsNoSource()
    {
        await Should.ThrowAsync<ArgumentException>(() => Run(Command(query: "   ")));

        _quota.ReceivedCalls().ShouldBeEmpty();
        _source.Calls.ShouldBeEmpty();
        await StoresNothing();
    }

    [Fact]
    public async Task Handle_Valid_StoresSearchAndReturnsLiveResults()
    {
        _source.Then(Page(1, 2, next: null));

        var run = await Run();

        var stored = Stored();
        stored.OrganizationId.ShouldBe(Acme);
        stored.Query.ShouldBe("dentists");
        stored.Location.ShouldBe("Utrecht");
        stored.Status.ShouldBe(SearchStatus.Completed);
        stored.ResultCount.ShouldBe(2);
        stored.ProviderRequestCount.ShouldBe(1);
        stored.StartedAt.ShouldBe(Now);
        stored.Results.Select(result => (result.Rank, result.SourcePlaceId)).ShouldBe([(1, "place-1"), (2, "place-2")]);

        run.Id.ShouldBe(stored.Id.Value);
        run.Status.ShouldBe(ContractSearchStatus.Completed);
        run.IncompleteReason.ShouldBe(IncompleteReason.None);
        run.Results.Select(business => (business.Rank, business.SourcePlaceId, business.Name))
            .ShouldBe([(1, "place-1", "Business place-1"), (2, "place-2", "Business place-2")]);
    }

    [Fact]
    public async Task Handle_Valid_StoresSourceGooglePlaces()
    {
        _source.Then(Page(1, 2, next: null));

        await Run();

        Stored().Results.ShouldAllBe(result => result.Source == "google-places");
    }

    [Fact]
    public async Task Handle_QueryAndLocation_AreJoinedAsQueryInLocation()
    {
        _source.Then(Page(1, 1, next: null));

        await Run(Command(query: "  dentists ", location: " Utrecht  "));

        _source.Calls.ShouldHaveSingleItem().Query.ShouldBe(new BusinessSourceQuery("dentists in Utrecht", 20));
    }

    [Fact]
    public async Task Handle_ThreePagesOf20_StopsAtSixtyResultsAndCompletes()
    {
        // The third page still names a next one: the caps stop the search, not the source.
        _source.Then(Page(1, 20, "t2")).Then(Page(21, 20, "t3")).Then(Page(41, 20, "t4"));

        var run = await Run();

        _source.Calls.Select(call => call.PageToken).ShouldBe([null, "t2", "t3"]);
        _source.Calls.Select(call => call.Query).Distinct().ShouldHaveSingleItem();
        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Completed);
        stored.IncompleteReason.ShouldBe(SearchIncompleteReason.None);
        stored.ResultCount.ShouldBe(60);
        stored.ProviderRequestCount.ShouldBe(3);
        run.Results.Select(business => business.Rank).ShouldBe(Enumerable.Range(1, 60));
    }

    [Fact]
    public async Task Handle_SourceReturnsNothing_StoresCompletedWithZero()
    {
        _source.Then(Page(1, 0, next: null));

        var run = await Run();

        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Completed);
        stored.ResultCount.ShouldBe(0);
        stored.ProviderRequestCount.ShouldBe(1);
        run.Status.ShouldBe(ContractSearchStatus.Completed);
        run.Results.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_SamePlaceIdOnTwoPages_StoresItOnce()
    {
        _source
            .Then(new BusinessSourcePage([Business("a"), Business("b")], "t2"))
            .Then(new BusinessSourcePage([Business("b"), Business("c")], null));

        var run = await Run();

        Stored().Results.Select(result => (result.Rank, result.SourcePlaceId)).ShouldBe([(1, "a"), (2, "b"), (3, "c")]);
        run.Results.Select(business => (business.Rank, business.SourcePlaceId)).ShouldBe([(1, "a"), (2, "b"), (3, "c")]);
    }

    [Fact]
    public async Task Handle_ThreePagesWithDuplicates_CompletesWithFewerThanSixty()
    {
        // Each later page repeats five places of the page before it.
        _source.Then(Page(1, 20, "t2")).Then(Page(16, 20, "t3")).Then(Page(31, 20, "t4"));

        await Run();

        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Completed);
        stored.ResultCount.ShouldBe(50);
        stored.ProviderRequestCount.ShouldBe(3);
        stored.Results.Select(result => result.Rank).ShouldBe(Enumerable.Range(1, 50));
    }

    [Fact]
    public async Task Handle_SourceFailsOnPageOne_StoresFailedSourceUnavailable()
    {
        _source.ThenFail();

        var run = await Run();

        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Failed);
        stored.IncompleteReason.ShouldBe(SearchIncompleteReason.SourceUnavailable);
        run.Status.ShouldBe(ContractSearchStatus.Failed);
        run.IncompleteReason.ShouldBe(IncompleteReason.SourceUnavailable);
    }

    [Fact]
    public async Task Handle_SourceFailsOnPageTwo_StoresPartialSourceUnavailable()
    {
        _source.Then(Page(1, 20, "t2")).ThenFail();

        var run = await Run();

        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Partial);
        stored.IncompleteReason.ShouldBe(SearchIncompleteReason.SourceUnavailable);
        stored.ResultCount.ShouldBe(20);
        stored.ProviderRequestCount.ShouldBe(2);
        run.Results.Count.ShouldBe(20);
    }

    [Fact]
    public async Task Handle_DeadlinePassesWithResults_StoresPartialTimeout()
    {
        _source.Then(Page(1, 20, "t2")).Then(deadline =>
        {
            _clock.Advance(TimeSpan.FromMinutes(2));
            deadline.ThrowIfCancellationRequested();
            return Page(21, 20, null);
        });

        var run = await Run();

        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Partial);
        stored.IncompleteReason.ShouldBe(SearchIncompleteReason.Timeout);
        stored.ResultCount.ShouldBe(20);
        run.IncompleteReason.ShouldBe(IncompleteReason.Timeout);
    }

    [Fact]
    public async Task Handle_DeadlinePassesWithoutResults_StoresFailedTimeout()
    {
        _source.Then(deadline =>
        {
            _clock.Advance(TimeSpan.FromMinutes(2));
            deadline.ThrowIfCancellationRequested();
            return Page(1, 20, null);
        });

        await Run();

        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Failed);
        stored.IncompleteReason.ShouldBe(SearchIncompleteReason.Timeout);
    }

    [Fact]
    public async Task Handle_RequestAborted_StoresNothingAndRethrows()
    {
        using var request = CancellationTokenSource.CreateLinkedTokenSource(Token);
        _source.Then(Page(1, 20, "t2")).Then(deadline =>
        {
            request.Cancel();
            deadline.ThrowIfCancellationRequested();
            return Page(21, 20, null);
        });

        await Should.ThrowAsync<OperationCanceledException>(() => Run(cancellationToken: request.Token));

        await StoresNothing();
    }

    [Fact]
    public async Task Handle_DailyLimitReached_Throws409AndCallsNoSource()
    {
        _quota.TryReserveSearchAsync(default, default, default, default).ReturnsForAnyArgs(false);

        var refused = await Should.ThrowAsync<BusinessRuleException>(() => Run());

        refused.Message.ShouldBe(
            "Your organization has reached its limit of 50 searches for today. You can search again after 00:00 UTC.");
        _source.Calls.ShouldBeEmpty();
        await _quota.DidNotReceiveWithAnyArgs().TryReserveSourceRequestAsync(default!, default, default, default);
    }

    [Fact]
    public async Task Handle_DailyLimitReached_StoresNothing()
    {
        _quota.TryReserveSearchAsync(default, default, default, default).ReturnsForAnyArgs(false);

        await Should.ThrowAsync<BusinessRuleException>(() => Run());

        await StoresNothing();
    }

    [Fact]
    public async Task Handle_MonthlyRefusedOnPageOne_Throws409StoresNothingAndKeepsTheDailySlot()
    {
        _quota.TryReserveSourceRequestAsync(default!, default, default, default).ReturnsForAnyArgs(false);

        var refused = await Should.ThrowAsync<BusinessRuleException>(() => Run());

        refused.Message.ShouldBe("Search is unavailable until next month: this month's search allowance has been used up.");
        _source.Calls.ShouldBeEmpty();
        await StoresNothing();
        // The day's slot was reserved and stays so: the port has no way to give one back.
        await _quota.Received(1).TryReserveSearchAsync(Acme, new DateOnly(2026, 10, 30), 50, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_MonthlyRefusedOnPageTwo_StoresPartialMonthlyQuotaReached()
    {
        _quota.TryReserveSourceRequestAsync(default!, default, default, default).ReturnsForAnyArgs(true, false);
        _source.Then(Page(1, 20, "t2"));

        var run = await Run();

        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Partial);
        stored.IncompleteReason.ShouldBe(SearchIncompleteReason.MonthlyQuotaReached);
        stored.ProviderRequestCount.ShouldBe(1);
        _source.Calls.ShouldHaveSingleItem();
        run.IncompleteReason.ShouldBe(IncompleteReason.MonthlyQuotaReached);
    }

    [Fact]
    public async Task Handle_MonthlyRefused_LogsError()
    {
        _quota.TryReserveSourceRequestAsync(default!, default, default, default).ReturnsForAnyArgs(true, false);
        _source.Then(Page(1, 20, "t2"));

        await Run();

        _logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Error);
    }

    [Fact]
    public async Task Handle_SourceFailsAfterReservation_KeepsTheMonthlyRequestCounted()
    {
        _source.ThenFail();

        await Run();

        await _quota.Received(1).TryReserveSourceRequestAsync(
            "google-places", new DateOnly(2026, 10, 1), 900, Arg.Any<CancellationToken>());
        Stored().ProviderRequestCount.ShouldBe(1);
    }

    // Spec LG-021, R4: a page the adapter rejects as malformed ends the run like any source failure -
    // the pages before it survive, and every reservation made stays counted.
    [Theory]
    [InlineData(0, 0, SearchStatus.Failed)]
    [InlineData(1, 0, SearchStatus.Failed)]
    [InlineData(1, 20, SearchStatus.Partial)]
    [InlineData(2, 5, SearchStatus.Partial)]
    public async Task Handle_RejectedProviderPage_PreservesPriorResultsAndReservations(
        int priorPages,
        int perPriorPage,
        SearchStatus expected)
    {
        for (var n = 0; n < priorPages; n++)
        {
            _source.Then(Page(1 + n * perPriorPage, perPriorPage, $"t{n + 2}"));
        }

        _source.ThenFail();

        var run = await Run();

        var accepted = priorPages * perPriorPage;
        var stored = Stored();
        stored.Status.ShouldBe(expected);
        stored.IncompleteReason.ShouldBe(SearchIncompleteReason.SourceUnavailable);
        stored.ResultCount.ShouldBe(accepted);
        stored.ProviderRequestCount.ShouldBe(priorPages + 1);
        stored.Results.Select(result => result.SourcePlaceId)
            .ShouldBe(Enumerable.Range(1, accepted).Select(n => $"place-{n}"));
        run.IncompleteReason.ShouldBe(IncompleteReason.SourceUnavailable);
        run.Results.Select(business => business.Rank).ShouldBe(Enumerable.Range(1, accepted));
        _source.Calls.Count.ShouldBe(priorPages + 1);
        await _quota.Received(priorPages + 1).TryReserveSourceRequestAsync(
            "google-places", new DateOnly(2026, 10, 1), 900, Arg.Any<CancellationToken>());
        await _quota.Received(1).TryReserveSearchAsync(Acme, new DateOnly(2026, 10, 30), 50, Arg.Any<CancellationToken>());
    }

    // Spec LG-022, R4: a page over the response budget is the source being unavailable - the pages
    // before it survive as a partial search, and the reservation of the refused page stays counted.
    [Fact]
    public async Task Handle_ResponseBudgetFailure_PreservesPriorPagesAndReservations()
    {
        _source.Then(Page(1, 20, "t2"))
            .Then(_ => throw new BusinessSourceUnavailableException("Places text search answered more than its response budget."));

        var run = await Run();

        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Partial);
        stored.IncompleteReason.ShouldBe(SearchIncompleteReason.SourceUnavailable);
        stored.ResultCount.ShouldBe(20);
        stored.ProviderRequestCount.ShouldBe(2);
        run.IncompleteReason.ShouldBe(IncompleteReason.SourceUnavailable);
        run.Results.Select(business => business.SourcePlaceId).ShouldBe(Enumerable.Range(1, 20).Select(n => $"place-{n}"));
        _source.Calls.Count.ShouldBe(2);
        await _quota.Received(2).TryReserveSourceRequestAsync(
            "google-places", new DateOnly(2026, 10, 1), 900, Arg.Any<CancellationToken>());
    }

    // Spec LG-025, R5: a classified failure ends the run exactly like any source failure - only the
    // coarse SourceUnavailable reason is public, the pages before it survive and every reservation
    // stays counted; the kind and status are not stored or returned.
    [Theory]
    [InlineData(BusinessSourceFailureKind.HttpStatus, 503)]
    [InlineData(BusinessSourceFailureKind.HttpStatus, 302)]
    [InlineData(BusinessSourceFailureKind.Transport, null)]
    [InlineData(BusinessSourceFailureKind.RequestTimeout, null)]
    [InlineData(BusinessSourceFailureKind.InvalidResponse, null)]
    [InlineData(BusinessSourceFailureKind.ResponseTooLarge, null)]
    [InlineData(BusinessSourceFailureKind.MissingConfiguration, null)]
    public async Task Handle_ClassifiedProviderFailure_ReturnsOnlyExistingPublicReason(
        BusinessSourceFailureKind kind,
        int? statusCode)
    {
        _source.Then(Page(1, 20, "t2"))
            .Then(_ => throw new BusinessSourceUnavailableException(kind, statusCode));

        var run = await Run();

        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Partial);
        stored.IncompleteReason.ShouldBe(SearchIncompleteReason.SourceUnavailable);
        stored.ResultCount.ShouldBe(20);
        stored.ProviderRequestCount.ShouldBe(2);
        run.Status.ShouldBe(ContractSearchStatus.Partial);
        run.IncompleteReason.ShouldBe(IncompleteReason.SourceUnavailable);
        run.Results.Select(business => business.SourcePlaceId).ShouldBe(Enumerable.Range(1, 20).Select(n => $"place-{n}"));
        _source.Calls.Count.ShouldBe(2);
        await _quota.Received(2).TryReserveSourceRequestAsync(
            "google-places", new DateOnly(2026, 10, 1), 900, Arg.Any<CancellationToken>());
        await _quota.Received(1).TryReserveSearchAsync(Acme, new DateOnly(2026, 10, 30), 50, Arg.Any<CancellationToken>());
    }

    // Spec LG-022, R3: when the search's own deadline passes while a page's body is still being
    // read, the cancellation the source passes on is the search's timeout, and the search is stored.
    [Fact]
    public async Task Handle_TotalDeadlineDuringBodyRead_StoresTimeout()
    {
        _source.Then(Page(1, 20, "t2")).ThenAsync(async deadline =>
        {
            var bodyRead = Task.Delay(Timeout.Infinite, deadline);
            _clock.Advance(new SearchOptions().Timeout);
            await bodyRead;
            return Page(21, 20, null);
        });

        var run = await Run();

        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Partial);
        stored.IncompleteReason.ShouldBe(SearchIncompleteReason.Timeout);
        stored.ResultCount.ShouldBe(20);
        stored.ProviderRequestCount.ShouldBe(2);
        run.IncompleteReason.ShouldBe(IncompleteReason.Timeout);
    }

    [Fact]
    public async Task Handle_FailedSearch_CountsTowardTheDailyLimit()
    {
        _source.ThenFail();

        await Run();

        Stored().Status.ShouldBe(SearchStatus.Failed);
        await _quota.Received(1).TryReserveSearchAsync(Acme, new DateOnly(2026, 10, 30), 50, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_NoOrganizationNamed_UsesTheActiveOne()
    {
        _source.Then(Page(1, 1, null));

        await Run(Command(organizationId: null));

        Stored().OrganizationId.ShouldBe(Acme);
    }

    [Fact]
    public async Task Handle_NoOrganizationAtAll_ThrowsForbidden()
    {
        var handler = new RunSearch(
            _searches, _quota, _source, _sourceUsage, StandingIn(null), new SearchOptions(), new SourceZone(TimeZoneInfo.Utc), _clock, _logger);

        await Should.ThrowAsync<ForbiddenException>(() => handler.Handle(Command(), Token));

        _quota.ReceivedCalls().ShouldBeEmpty();
        await StoresNothing();
    }

    [Fact]
    public async Task RunSearch_ProviderDisabled_RefusesBeforeQuotaOrSourceCalls()
    {
        _sourceUsage.CanRunSearch.Returns(false);
        var context = StandingIn(Acme);
        var handler = new RunSearch(
            _searches, _quota, _source, _sourceUsage, context, new SearchOptions(), new SourceZone(TimeZoneInfo.Utc), _clock, _logger);

        var refused = await Should.ThrowAsync<BusinessRuleException>(() => handler.Handle(Command(), Token));

        refused.Message.ShouldBe("Search is not available: running a new search is turned off.");
        _quota.ReceivedCalls().ShouldBeEmpty();
        _source.Calls.ShouldBeEmpty();
        context.ReceivedCalls().ShouldBeEmpty();
        await StoresNothing();
    }

    [Fact]
    public async Task RunSearch_RankedOrDuplicateBusinesses_PreservesAcceptedRowAttributions()
    {
        PlaceAttributionDto[] aCredits = [new("Provider A", "https://a.example/"), new("Second A", null)];
        PlaceAttributionDto[] bCredits = [new("Provider B", "not a uri")];
        PlaceAttributionDto[] bDuplicateCredits = [new("Other B", "https://other.example/")];
        _source
            .Then(new BusinessSourcePage(
                [
                    Business("a") with { Rank = 7, Attributions = aCredits },
                    Business("b") with { Rank = 8, Attributions = bCredits },
                ],
                "t2"))
            .Then(new BusinessSourcePage(
                [
                    Business("b") with { Rank = 1, Attributions = bDuplicateCredits },
                    Business("c") with { Rank = 2, Attributions = [] },
                    Business("d") with { Rank = 3 },
                ],
                null));

        var run = await Run();

        run.Results.Select(business => (business.Rank, business.SourcePlaceId)).ShouldBe([(1, "a"), (2, "b"), (3, "c"), (4, "d")]);
        run.Results[0].Attributions.ShouldBe(aCredits);
        // The accepted row keeps its own credits; the dropped duplicate's are never merged in.
        run.Results[1].Attributions.ShouldBe(bCredits);
        run.Results[2].Attributions.ShouldNotBeNull().ShouldBeEmpty();
        run.Results[3].Attributions.ShouldBeNull();
    }

    // Spec LG-023, R1/R2: a next page naming the token just sent stops the search before the
    // repeated request is reserved or sent; the page that names it is kept.
    [Fact]
    public async Task Handle_RepeatedContinuationToken_StopsBeforeAnotherReservation()
    {
        _source.Then(Page(1, 20, "t2")).Then(Page(21, 20, "t2"));

        var run = await Run();

        _source.Calls.Select(call => call.PageToken).ShouldBe([null, "t2"]);
        await ReservedSourceRequests(2);
        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Partial);
        stored.IncompleteReason.ShouldBe(SearchIncompleteReason.SourceUnavailable);
        stored.ProviderRequestCount.ShouldBe(2);
        stored.ResultCount.ShouldBe(40);
        run.IncompleteReason.ShouldBe(IncompleteReason.SourceUnavailable);
        run.Results.Select(business => business.Rank).ShouldBe(Enumerable.Range(1, 40));
    }

    // Spec LG-023, R1: a longer cycle back to any token sent earlier in the run stops it too.
    [Fact]
    public async Task Handle_ContinuationTokenCycle_StopsBeforeReusingAnySubmittedToken()
    {
        _source
            .Then(Page(1, 5, "a"))
            .Then(Page(6, 5, "b"))
            .Then(Page(11, 5, "c"))
            .Then(Page(16, 5, "a"));

        await Run(options: new SearchOptions { MaxSourceRequests = 10 });

        _source.Calls.Select(call => call.PageToken).ShouldBe([null, "a", "b", "c"]);
        await ReservedSourceRequests(4);
        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Partial);
        stored.IncompleteReason.ShouldBe(SearchIncompleteReason.SourceUnavailable);
        stored.ProviderRequestCount.ShouldBe(4);
        stored.ResultCount.ShouldBe(20);
    }

    // Spec LG-023, R2: the cycle ends the run through the existing incomplete states.
    [Theory]
    [InlineData(5, SearchStatus.Partial)]
    [InlineData(0, SearchStatus.Failed)]
    public async Task Handle_CycleWithOrWithoutResults_StoresExistingIncompleteState(int perPage, SearchStatus expected)
    {
        _source.Then(Page(1, perPage, "t2")).Then(Page(1 + perPage, perPage, "t2"));

        var run = await Run();

        var stored = Stored();
        stored.Status.ShouldBe(expected);
        stored.IncompleteReason.ShouldBe(SearchIncompleteReason.SourceUnavailable);
        stored.ResultCount.ShouldBe(2 * perPage);
        stored.ProviderRequestCount.ShouldBe(2);
        run.Status.ShouldBe(expected == SearchStatus.Partial ? ContractSearchStatus.Partial : ContractSearchStatus.Failed);
        run.IncompleteReason.ShouldBe(IncompleteReason.SourceUnavailable);
    }

    // Spec LG-023, R3: a page reaching a planned cap completes the search, even when the token it
    // names was already sent - the result cap (first row) or the request cap (second row).
    [Theory]
    [InlineData(5, 20, 60)]
    [InlineData(3, 5, 15)]
    public async Task Handle_CycleAtPlannedBound_CompletesPlannedVolume(int maxSourceRequests, int perPage, int expectedResults)
    {
        _source
            .Then(Page(1, perPage, "t2"))
            .Then(Page(1 + perPage, perPage, "t3"))
            .Then(Page(1 + 2 * perPage, perPage, "t2"));

        var run = await Run(options: new SearchOptions { MaxSourceRequests = maxSourceRequests });

        _source.Calls.Count.ShouldBe(3);
        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Completed);
        stored.IncompleteReason.ShouldBe(SearchIncompleteReason.None);
        stored.ResultCount.ShouldBe(expectedResults);
        stored.ProviderRequestCount.ShouldBe(3);
        run.Results.Select(business => business.Rank).ShouldBe(Enumerable.Range(1, expectedResults));
    }

    // Spec LG-023, R3/R4: a duplicate-only page with a fresh token continues, and the request cap
    // completes the search with its unique results ranked contiguously.
    [Fact]
    public async Task Handle_DuplicatePagesAtRequestBound_CompletesWithUniqueRanks()
    {
        _source.Then(Page(1, 20, "t2")).Then(Page(1, 20, "t3")).Then(Page(11, 20, "t4"));

        var run = await Run();

        _source.Calls.Select(call => call.PageToken).ShouldBe([null, "t2", "t3"]);
        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Completed);
        stored.ResultCount.ShouldBe(30);
        stored.ProviderRequestCount.ShouldBe(3);
        stored.Results.Select(result => (result.Rank, result.SourcePlaceId))
            .ShouldBe(Enumerable.Range(1, 30).Select(n => (n, $"place-{n}")));
        run.Results.Select(business => business.Rank).ShouldBe(Enumerable.Range(1, 30));
    }

    // Spec LG-023, R4: an empty page naming a fresh token continues, up to the request cap.
    [Fact]
    public async Task Handle_EmptyPageWithFreshToken_ContinuesWithinBounds()
    {
        _source.Then(Page(1, 0, "t2")).Then(Page(1, 0, "t3")).Then(Page(1, 5, "t4"));

        var run = await Run();

        _source.Calls.Select(call => call.PageToken).ShouldBe([null, "t2", "t3"]);
        await ReservedSourceRequests(3);
        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Completed);
        stored.ResultCount.ShouldBe(5);
        stored.ProviderRequestCount.ShouldBe(3);
        run.Results.Select(business => business.Rank).ShouldBe(Enumerable.Range(1, 5));
    }

    // Spec LG-023, R4: an empty page without a next one is a complete answer of nothing.
    [Fact]
    public async Task Handle_EmptyTokenlessPage_CompletesWithZeroResults()
    {
        _source.Then(Page(1, 0, next: null));

        var run = await Run();

        _source.Calls.ShouldHaveSingleItem();
        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Completed);
        stored.IncompleteReason.ShouldBe(SearchIncompleteReason.None);
        stored.ResultCount.ShouldBe(0);
        stored.ProviderRequestCount.ShouldBe(1);
        run.Status.ShouldBe(ContractSearchStatus.Completed);
        run.Results.ShouldBeEmpty();
    }

    // Spec LG-023, R1/R5: tokens are compared exactly as the source wrote them, never case-folded.
    [Fact]
    public async Task Handle_TokensDifferOnlyByCase_TreatsThemAsDistinct()
    {
        _source.Then(Page(1, 5, "tok")).Then(Page(6, 5, "TOK")).Then(Page(11, 5, null));

        await Run();

        _source.Calls.Select(call => call.PageToken).ShouldBe([null, "tok", "TOK"]);
        var stored = Stored();
        stored.Status.ShouldBe(SearchStatus.Completed);
        stored.ResultCount.ShouldBe(15);
        stored.ProviderRequestCount.ShouldBe(3);
    }

    // Spec LG-023, R5: a request cancelled while the cycle is being detected stores nothing.
    [Fact]
    public async Task Handle_CancelledBeforeCycleFinalization_StoresNothing()
    {
        using var request = CancellationTokenSource.CreateLinkedTokenSource(Token);
        _source.Then(Page(1, 20, "t2")).Then(_ =>
        {
            request.Cancel();
            return Page(21, 20, "t2");
        });

        await Should.ThrowAsync<OperationCanceledException>(() => Run(cancellationToken: request.Token));

        _source.Calls.Count.ShouldBe(2);
        await ReservedSourceRequests(2);
        await StoresNothing();
    }
}
