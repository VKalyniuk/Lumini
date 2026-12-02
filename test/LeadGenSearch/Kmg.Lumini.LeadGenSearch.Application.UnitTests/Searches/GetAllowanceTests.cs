using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.LeadGenSearch.Application.Searches;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;
using Microsoft.Extensions.Time.Testing;
using NSubstitute.ExceptionExtensions;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests.Searches;

public class GetAllowanceTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");

    // 09:00 UTC is 02:00 Pacific daylight time: the same UTC day and Pacific month.
    private static readonly DateTimeOffset Now = new(2026, 10, 14, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 10, 14);
    private static readonly DateOnly October = new(2026, 10, 1);

    private static readonly SourceZone Pacific = SourceZone.Resolve();

    private readonly ISearchAllowanceReader _reader = Substitute.For<ISearchAllowanceReader>();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static ICallerContext StandingIn(Guid? active)
    {
        var context = Substitute.For<ICallerContext>();
        context.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns(active);
        return context;
    }

    private void Reads(int dailyReserved, int sourceReserved) =>
        _reader.ReadAsync(default, default, default!, default, default)
            .ReturnsForAnyArgs(new SearchAllowanceUsage(dailyReserved, sourceReserved));

    private GetAllowance Handler(
        Guid? active = null, SearchOptions? options = null, TimeProvider? clock = null, ICallerContext? context = null) =>
        new(_reader, context ?? StandingIn(active ?? Acme), options ?? new SearchOptions(), Pacific, clock ?? new FakeTimeProvider(Now));

    [Fact]
    public async Task GetAllowance_NoActiveOrganization_RefusesBeforeReadingCounters()
    {
        var clock = Substitute.For<TimeProvider>();

        await Should.ThrowAsync<ForbiddenException>(() =>
            Handler(clock: clock, context: StandingIn(null)).Handle(new GetSearchAllowanceQuery(), Token));

        await _reader.DidNotReceiveWithAnyArgs().ReadAsync(default, default, default!, default, default);
        clock.DidNotReceive().GetUtcNow();
    }

    [Fact]
    public async Task GetAllowance_ActiveOrganization_ReadsOnlyItsDailyUsage()
    {
        Reads(dailyReserved: 7, sourceReserved: 300);

        var allowance = await Handler(Acme).Handle(new GetSearchAllowanceQuery(), Token);

        // One read, of the active organization's own day and the source the runs reserve on.
        await _reader.Received(1).ReadAsync(Acme, Today, IBusinessSource.GooglePlaces, October, Arg.Any<CancellationToken>());
        await _reader.DidNotReceive().ReadAsync(Globex, Arg.Any<DateOnly>(), Arg.Any<string>(), Arg.Any<DateOnly>(), Arg.Any<CancellationToken>());
        allowance.OrganizationId.ShouldBe(Acme);
        allowance.DailyReserved.ShouldBe(7);
        allowance.DailyRemaining.ShouldBe(43);
    }

    [Fact]
    public async Task GetAllowance_MissingRows_ReturnsZeroDailyUsageAndAvailableSource()
    {
        // The reader answers 0 for a counter with no row.
        Reads(dailyReserved: 0, sourceReserved: 0);
        var options = new SearchOptions { MaxResults = 40, MaxSourceRequests = 2, Timeout = TimeSpan.FromSeconds(90) };

        var allowance = await Handler(options: options).Handle(new GetSearchAllowanceQuery(), Token);

        allowance.ShouldBe(new SearchAllowanceDto
        {
            OrganizationId = Acme,
            CapturedAt = Now,
            DailyLimit = 50,
            DailyReserved = 0,
            DailyRemaining = 50,
            DailyResetsAt = new DateTimeOffset(2026, 10, 15, 0, 0, 0, TimeSpan.Zero),
            SourceState = SourceAllowanceState.Available,
            SourceResetsAt = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.FromHours(-7)),
            MaxResults = 40,
            MaxSourceRequests = 2,
            Timeout = TimeSpan.FromSeconds(90),
        });
    }

    [Theory]
    [InlineData(5, 900, SourceAllowanceState.Available)]
    [InlineData(-3, 0, SourceAllowanceState.Disabled)]
    [InlineData(0, -1, SourceAllowanceState.Disabled)]
    public async Task GetAllowance_LoweredOrDisabledLimits_ClampsRemainingWithoutLosingReservedCount(
        int dailyLimit, int sourceLimit, SourceAllowanceState expectedSource)
    {
        // 12 reserved before the limit was lowered; the source counter is untouched, so a positive
        // monthly limit stays available and a nonpositive one is disabled, not unlimited.
        Reads(dailyReserved: 12, sourceReserved: 0);
        var options = new SearchOptions { DailySearchesPerOrganization = dailyLimit, MonthlySourceRequests = sourceLimit };

        var allowance = await Handler(options: options).Handle(new GetSearchAllowanceQuery(), Token);

        allowance.DailyLimit.ShouldBe(Math.Max(0, dailyLimit));
        allowance.DailyReserved.ShouldBe(12);
        allowance.DailyRemaining.ShouldBe(0);
        allowance.SourceState.ShouldBe(expectedSource);
    }

    [Theory]
    [InlineData(899, SourceAllowanceState.Available)]
    [InlineData(900, SourceAllowanceState.Exhausted)]
    [InlineData(1200, SourceAllowanceState.Exhausted)]
    public async Task GetAllowance_SharedSourceUsage_ReturnsOnlyCoarseAvailability(int sourceReserved, SourceAllowanceState expected)
    {
        Reads(dailyReserved: 3, sourceReserved: sourceReserved);

        var allowance = await Handler().Handle(new GetSearchAllowanceQuery(), Token);

        allowance.SourceState.ShouldBe(expected);
        // Nothing of the shared counter, its limit or other organizations' share leaves as a number.
        var numbers = typeof(SearchAllowanceDto).GetProperties()
            .Where(property => property.PropertyType == typeof(int))
            .Select(property => (int)property.GetValue(allowance)!)
            .ToArray();
        numbers.ShouldNotContain(sourceReserved);
        numbers.ShouldNotContain(900);
        numbers.ShouldNotContain(900 - sourceReserved);
        typeof(SearchAllowanceDto).GetProperties().Select(property => property.Name)
            .ShouldBe(
            [
                nameof(SearchAllowanceDto.OrganizationId), nameof(SearchAllowanceDto.CapturedAt),
                nameof(SearchAllowanceDto.DailyLimit), nameof(SearchAllowanceDto.DailyReserved),
                nameof(SearchAllowanceDto.DailyRemaining), nameof(SearchAllowanceDto.DailyResetsAt),
                nameof(SearchAllowanceDto.SourceState), nameof(SearchAllowanceDto.SourceResetsAt),
                nameof(SearchAllowanceDto.MaxResults), nameof(SearchAllowanceDto.MaxSourceRequests),
                nameof(SearchAllowanceDto.Timeout),
            ],
            ignoreOrder: true);
    }

    [Fact]
    public async Task GetAllowance_UtcDayBoundary_UsesOneCapturedInstant()
    {
        // A clock that has crossed midnight UTC by its second reading.
        var beforeMidnight = new DateTimeOffset(2026, 10, 14, 23, 59, 59, 999, TimeSpan.Zero);
        var clock = Substitute.For<TimeProvider>();
        clock.GetUtcNow().Returns(beforeMidnight, beforeMidnight.AddMilliseconds(1));
        Reads(dailyReserved: 50, sourceReserved: 0);

        var allowance = await Handler(clock: clock).Handle(new GetSearchAllowanceQuery(), Token);

        clock.Received(1).GetUtcNow();
        await _reader.Received(1).ReadAsync(Acme, Today, IBusinessSource.GooglePlaces, October, Arg.Any<CancellationToken>());
        allowance.CapturedAt.ShouldBe(beforeMidnight);
        allowance.DailyResetsAt.ShouldBe(new DateTimeOffset(2026, 10, 15, 0, 0, 0, TimeSpan.Zero));
        allowance.DailyRemaining.ShouldBe(0);
    }

    [Theory]
    // Late October Pacific daylight time: the month resets at 00:00 PDT on 1 November.
    [InlineData("2026-11-01T06:59:59Z", "2026-10-01", "2026-11-01T07:00:00Z")]
    // Just past the reset, before the clocks go back at 02:00: November ends at 00:00 PST.
    [InlineData("2026-11-01T07:00:00Z", "2026-11-01", "2026-12-01T08:00:00Z")]
    // March starts in standard time and ends in daylight time.
    [InlineData("2026-03-31T23:00:00Z", "2026-03-01", "2026-04-01T07:00:00Z")]
    // Still 31 December in Pacific time although already 1 January in UTC.
    [InlineData("2027-01-01T05:00:00Z", "2026-12-01", "2027-01-01T08:00:00Z")]
    public async Task GetAllowance_PacificMonthAcrossDst_ReturnsCorrectNextResetInstant(string now, string month, string resetsAt)
    {
        var capturedAt = DateTimeOffset.Parse(now, System.Globalization.CultureInfo.InvariantCulture);
        Reads(dailyReserved: 0, sourceReserved: 0);

        var allowance = await Handler(clock: new FakeTimeProvider(capturedAt)).Handle(new GetSearchAllowanceQuery(), Token);

        await _reader.Received(1).ReadAsync(
            Acme, Arg.Any<DateOnly>(), IBusinessSource.GooglePlaces, DateOnly.Parse(month, System.Globalization.CultureInfo.InvariantCulture), Arg.Any<CancellationToken>());
        var expected = DateTimeOffset.Parse(resetsAt, System.Globalization.CultureInfo.InvariantCulture);
        allowance.SourceResetsAt.UtcDateTime.ShouldBe(expected.UtcDateTime);
        // The offset is the one in force at the reset, not a fixed Pacific offset.
        allowance.SourceResetsAt.Offset.ShouldBe(Pacific.Zone.GetUtcOffset(expected));
    }

    [Fact]
    public async Task GetAllowance_ConcurrentReservation_DoesNotPromiseAdmissionOrMutateCounters()
    {
        // A search elsewhere reserves the last unit between two reads.
        _reader.ReadAsync(default, default, default!, default, default)
            .ReturnsForAnyArgs(new SearchAllowanceUsage(49, 0), new SearchAllowanceUsage(50, 0));
        var handler = Handler();

        var first = await handler.Handle(new GetSearchAllowanceQuery(), Token);
        var second = await handler.Handle(new GetSearchAllowanceQuery(), Token);

        first.DailyRemaining.ShouldBe(1);
        second.DailyRemaining.ShouldBe(0);
        await _reader.ReceivedWithAnyArgs(2).ReadAsync(default, default, default!, default, default);
        // The handler can reach neither the reserving quota nor the source, and answers no CanRun.
        typeof(GetAllowance).GetConstructors().Single().GetParameters().Select(parameter => parameter.ParameterType)
            .ShouldNotContain(type => type == typeof(ISearchQuota) || type == typeof(IBusinessSource));
        typeof(SearchAllowanceDto).GetProperties().ShouldNotContain(property => property.Name.StartsWith("Can", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GetAllowance_ReaderFailsOrCancels_DoesNotFabricateAllowance()
    {
        _reader.ReadAsync(default, default, default!, default, default)
            .ThrowsAsyncForAnyArgs(new InvalidOperationException("counter read failed"));

        await Should.ThrowAsync<InvalidOperationException>(() => Handler().Handle(new GetSearchAllowanceQuery(), Token));

        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        _reader.ReadAsync(default, default, default!, default, default)
            .ThrowsAsyncForAnyArgs(new OperationCanceledException(cancelled.Token));

        await Should.ThrowAsync<OperationCanceledException>(() => Handler().Handle(new GetSearchAllowanceQuery(), cancelled.Token));
        await _reader.Received(1).ReadAsync(Acme, Today, IBusinessSource.GooglePlaces, October, cancelled.Token);
    }
}
