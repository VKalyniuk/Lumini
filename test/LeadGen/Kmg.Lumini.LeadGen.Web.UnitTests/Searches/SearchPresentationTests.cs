using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands;
using static Kmg.Lumini.LeadGen.Web.UnitTests.Searches.SearchDetailFixtures;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class SearchPresentationTests
{
    [Fact]
    public async Task SearchPresentation_StateTransitions_ExposeHeadingFocusAndAccessibleStatus()
    {
        var answer = new TaskCompletionSource<Result<SearchRunDto>>();
        var metadata = new TaskCompletionSource<Result<SearchDto?>>();
        var api = Substitute.For<ISearchApi>();
        api.RunAsync(Arg.Any<RunSearchCommand>(), Arg.Any<CancellationToken>()).Returns(_ => answer.Task);
        api.GetByIdAsync(First, Arg.Any<CancellationToken>()).Returns(_ => metadata.Task);
        var run = new SearchRunState(api);

        // New, before anything is submitted: its heading, and nothing to announce.
        var idle = SearchPresentation.For(null, run);
        idle.Heading.ShouldBe(SearchPresentation.NewHeading);
        idle.Announcement.ShouldBeNull();
        idle.IsBusy.ShouldBeFalse();

        // Running: busy, announced politely in words.
        var submitted = run.RunAsync(Form(), Acme);
        var running = SearchPresentation.For(null, run);
        running.IsBusy.ShouldBeTrue();
        running.FocusKey.ShouldBe(idle.FocusKey);
        var busy = running.Announcement.ShouldNotBeNull();
        busy.Text.ShouldBe(SearchMessages.RunningLabel);
        busy.Role.ShouldBe("status");
        busy.Live.ShouldBe("polite");

        // The run answers and the page moves to its detail: a new focus key, so the heading
        // takes focus, and the stored search's load is announced.
        answer.SetResult(Run(First, SearchStatus.Partial, IncompleteReason.SourceUnavailable, 2));
        (await submitted).ShouldBe(SearchNavigation.Detail(First));
        run.Claim(First, Acme).ShouldNotBeNull();
        var load = run.LoadMetadataAsync(First);

        var loading = SearchPresentation.For(First, run);
        loading.Heading.ShouldBe(SearchPresentation.DetailHeading);
        loading.FocusKey.ShouldNotBe(idle.FocusKey);
        loading.IsBusy.ShouldBeTrue();
        loading.Announcement.ShouldNotBeNull().Text.ShouldBe(SearchMessages.SearchLoading);

        // Loaded: the run's outcome is the status, with its actual count.
        metadata.SetResult(Result<SearchDto?>.Success(Stored(First, Acme)));
        await load;
        var loaded = SearchPresentation.For(First, run);
        loaded.FocusKey.ShouldBe(loading.FocusKey);
        loaded.IsBusy.ShouldBeFalse();
        var outcome = loaded.Announcement.ShouldNotBeNull();
        outcome.Text.ShouldBe(SearchMessages.RunOutcome(SearchStatus.Partial, 2));
        outcome.IsAlert.ShouldBeFalse();

        // A refused run is an alert in the service's words; a lost answer is one too.
        var quota = Substitute.For<ISearchApi>();
        quota.RunAsync(Arg.Any<RunSearchCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result<SearchRunDto>.Failure("The daily search quota is used up.", HttpStatusCode.Conflict));
        var refused = new SearchRunState(quota);
        await refused.RunAsync(Form(), Acme);
        var refusal = SearchPresentation.For(null, refused).Announcement.ShouldNotBeNull();
        refusal.Text.ShouldBe("The daily search quota is used up.");
        refusal.Role.ShouldBe("alert");
        refusal.Live.ShouldBe("assertive");

        var lostApi = Substitute.For<ISearchApi>();
        lostApi.RunAsync(Arg.Any<RunSearchCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<Result<SearchRunDto>>(new HttpRequestException("The network is down.")));
        var lost = new SearchRunState(lostApi);
        await lost.RunAsync(Form(), Acme);
        SearchPresentation.For(null, lost).Announcement.ShouldBe(new SearchAnnouncement(SearchMessages.RunOutcomeUnknown, IsAlert: true));

        // A stored search that fails to load is an alert, not a silent empty page.
        var failingApi = Substitute.For<ISearchApi>();
        failingApi.GetByIdAsync(First, Arg.Any<CancellationToken>())
            .Returns(Result<SearchDto?>.Failure("The service failed.", HttpStatusCode.InternalServerError));
        var failing = new SearchRunState(failingApi);
        failing.Claim(First, Acme);
        await failing.LoadMetadataAsync(First);
        SearchPresentation.For(First, failing).Announcement.ShouldBe(new SearchAnnouncement(SearchMessages.LoadFailed, IsAlert: true));
    }
}
