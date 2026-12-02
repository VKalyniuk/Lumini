using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class SearchMessagesTests
{
    [Fact]
    public void SearchDetail_LocationMetadata_LabelsEnteredTextRatherThanResolvedArea()
    {
        var search = new SearchDto(
            Guid.Parse("d1000000-0000-0000-0000-000000000001"),
            Guid.Parse("c2000000-0000-0000-0000-000000000001"),
            "bakeries",
            "Springfield",
            SearchStatus.Completed,
            3,
            new DateTimeOffset(2026, 11, 3, 9, 30, 0, TimeSpan.Zero),
            IncompleteReason.None,
            1,
            new DateTimeOffset(2026, 11, 3, 9, 30, 5, TimeSpan.Zero),
            []);

        var location = SearchMessages.EnteredLocation(search);

        // The text exactly as stored - ambiguous as it may be - under the entered-location label.
        location.Text.ShouldBe("Springfield");
        location.Label.ShouldBe("Entered location");
        location.Label.ShouldNotContain("area", Case.Insensitive);
        location.Label.ShouldNotContain("resolved", Case.Insensitive);

        // The note says the provider interpreted it and LeadGen did not resolve it.
        SearchMessages.EnteredLocationNote.ShouldContain("provider interpreted");
        SearchMessages.EnteredLocationNote.ShouldContain("LeadGen did not check or resolve");
    }

    [Fact]
    public void SearchMessages_IncompleteReasonsAndCounts_DoNotPromiseExhaustiveCoverage()
    {
        // Every reason the SDK knows has its own words; None has none.
        SearchMessages.IncompleteReasonText(IncompleteReason.None).ShouldBeNull();
        SearchMessages.IncompleteReasonText(IncompleteReason.Timeout).ShouldBe("The search reached its time limit.");
        SearchMessages.IncompleteReasonText(IncompleteReason.SourceUnavailable).ShouldBe("The business source failed or could not be reached.");
        SearchMessages.IncompleteReasonText(IncompleteReason.MonthlyQuotaReached).ShouldBe("This month's allowance of source requests is used up.");
        Enum.GetValues<IncompleteReason>().Where(reason => reason != IncompleteReason.None)
            .Select(SearchMessages.IncompleteReasonText).Distinct().Count()
            .ShouldBe(Enum.GetValues<IncompleteReason>().Length - 1);

        // The counts are what the run received, and nothing claims they are everything there is.
        SearchMessages.RunOutcome(SearchStatus.Completed, 20).ShouldBe("The search completed and received 20 results.");
        SearchMessages.RunOutcome(SearchStatus.Partial, 1).ShouldBe("The search stopped early and received 1 result; they are kept.");
        SearchMessages.CountScope.ShouldContain("actually received within its limits");
        SearchMessages.CountScope.ShouldContain("not a complete count");
        SearchMessages.CountScope.ShouldContain("not a promise");

        var everything = Enum.GetValues<SearchStatus>().Select(status => SearchMessages.RunOutcome(status, 20))
            .Concat(Enum.GetValues<IncompleteReason>().Select(SearchMessages.IncompleteReasonText).OfType<string>());
        foreach (var text in everything)
        {
            text.ShouldNotContain("all ", Case.Insensitive);
            text.ShouldNotContain("every", Case.Insensitive);
            text.ShouldNotContain("guarantee", Case.Insensitive);
        }
    }

    [Fact]
    public async Task SearchMessages_Quota409_PreservesRefusalWithoutConcurrencyOrRetryAdvice()
    {
        const string daily = "The organization's daily search quota is used up.";
        const string monthly = "The initial monthly allowance of searches is used up.";

        // The service's words, as they are, and nothing to retry.
        SearchErrors.ForRun(HttpStatusCode.Conflict, daily).ShouldBe(new SearchProblem(daily, SearchRecovery.None));
        SearchErrors.ForRun(HttpStatusCode.Conflict, monthly).ShouldBe(new SearchProblem(monthly, SearchRecovery.None));

        // Without words, a generic refusal - not a conflicting change, not "try again".
        var fallback = SearchErrors.ForRun(HttpStatusCode.Conflict, "  ");
        fallback.ShouldBe(new SearchProblem(SearchMessages.RunRefused, SearchRecovery.None));
        foreach (var text in new[] { fallback.Message, SearchMessages.RunRefused })
        {
            text.ShouldNotContain("reload", Case.Insensitive);
            text.ShouldNotContain("try again", Case.Insensitive);
            text.ShouldNotContain("conflict", Case.Insensitive);
            text.ShouldNotContain("someone else", Case.Insensitive);
        }

        // The run is refused, holds nothing, and is not sent again.
        var api = Substitute.For<ISearchApi>();
        api.RunAsync(Arg.Any<RunSearchCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result<SearchRunDto>.Failure(daily, HttpStatusCode.Conflict));
        var run = new SearchRunState(api);

        (await run.RunAsync(new SearchForm { Query = "bakery", Location = "Lviv" }, Guid.Parse("c2000000-0000-0000-0000-000000000001"))).ShouldBeNull();

        run.Phase.ShouldBe(SearchRunPhase.Refused);
        run.Problem.ShouldBe(new SearchProblem(daily, SearchRecovery.None));
        run.Live.ShouldBeNull();
        await api.Received(1).RunAsync(Arg.Any<RunSearchCommand>(), Arg.Any<CancellationToken>());
    }
}
