using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands;
using Refit;
using static Kmg.Lumini.LeadGen.Web.UnitTests.Searches.SearchDetailFixtures;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class SearchDetailTests
{
    [Fact]
    public async Task SearchDetail_DirectOrRefreshedLoad_UsesOnlyStoredMetadataAndReferences()
    {
        var api = Api(Run(First, SearchStatus.Partial, IncompleteReason.Timeout, 3), () => Task.FromResult(Result<SearchDto?>.Success(Stored(First, Acme))));

        // A direct load, or a reload: a fresh application holds no run, so the view has only
        // what the stored search gives.
        var direct = new SearchRunState(api);
        direct.Claim(First, Acme).ShouldBeNull();
        await direct.LoadMetadataAsync(First);

        var view = SearchResults.Detail(direct, Acme);
        view.HoldsLiveRun.ShouldBeFalse();
        view.ReferencesState.ShouldBe(SearchReferencesState.Shown);
        view.References.Select(reference => reference.Maps.Href).ShouldBe(
        [
            "https://www.google.com/maps/place/?q=place_id:stored-place-1",
            "https://www.google.com/maps/place/?q=place_id:stored-place-2"
        ]);
        view.Fields.ShouldContain(new SearchField(SearchMessages.QueryLabel, "bakery"));
        view.Fields.ShouldContain(new SearchField(SearchMessages.EnteredLocationLabel, "Lviv, Ukraine"));
        view.Fields.ShouldContain(new SearchField(SearchMessages.ResultCountLabel, "2 results"));
        var outcome = view.Outcome.ShouldNotBeNull();
        outcome.ReceivedCount.ShouldBe(2);
        outcome.Reason.ShouldBe(SearchMessages.IncompleteReasonText(IncompleteReason.Timeout));

        // Leaving the detail view and opening it again - as a refresh does - holds no run either.
        var revisited = new SearchRunState(api);
        await revisited.RunAsync(Form(), Acme);
        revisited.Claim(First, Acme).ShouldNotBeNull();
        revisited.LeaveView();
        revisited.Claim(First, Acme).ShouldBeNull();
        await revisited.LoadMetadataAsync(First);
        SearchResults.Detail(revisited, Acme).HoldsLiveRun.ShouldBeFalse();

        // Only the one explicit run went to the service; every detail load was a stored read.
        await api.Received(1).RunAsync(Arg.Any<RunSearchCommand>(), Arg.Any<CancellationToken>());
        await api.Received(2).GetByIdAsync(First, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SearchDetail_OtherReachableOrganization_ShowsOwnerWithoutSwitching()
    {
        var api = Api(Run(First, SearchStatus.Completed, IncompleteReason.None, 0), () => Task.FromResult(Result<SearchDto?>.Success(Stored(First, AcmeNetherlands))));
        var run = new SearchRunState(api);
        run.Claim(First, Acme);
        await run.LoadMetadataAsync(First);

        var view = SearchResults.Detail(run, Acme);

        // The owner is named by its id; the view reads, and the caller still stands in Acme.
        view.OwnerNote.ShouldBe(SearchMessages.OwnedElsewhere(AcmeNetherlands));
        view.OwnerNote.ShouldNotBeNull().ShouldContain(AcmeNetherlands.ToString());
        view.References.Count.ShouldBe(2);
        run.MetadataState.ShouldBe(SearchMetadataState.Loaded);

        // Standing in the owner, the note is not needed.
        SearchResults.Detail(run, AcmeNetherlands).OwnerNote.ShouldBeNull();
    }

    [Fact]
    public async Task SearchDetail_ForbiddenNotFoundOrNull_DoesNotDiscloseExistence()
    {
        var forbidden = await ApiException.Create(
            new HttpRequestMessage(HttpMethod.Get, "https://leadgen.example/api/searches/x"),
            HttpMethod.Get,
            new HttpResponseMessage(HttpStatusCode.Forbidden),
            new RefitSettings());
        var answers = new Func<Task<Result<SearchDto?>>>[]
        {
            () => Task.FromResult(Result<SearchDto?>.Failure("Forbidden.", HttpStatusCode.Forbidden)),
            () => Task.FromResult(Result<SearchDto?>.Failure("Not found.", HttpStatusCode.NotFound)),
            () => Task.FromResult(Result<SearchDto?>.Success(null)),
            () => Task.FromException<Result<SearchDto?>>(forbidden)
        };

        var messages = new List<string>();
        foreach (var answer in answers)
        {
            var run = new SearchRunState(Api(Run(First, SearchStatus.Completed, IncompleteReason.None, 0), answer));
            run.Claim(First, Acme);
            await run.LoadMetadataAsync(First);

            run.MetadataState.ShouldBe(SearchMetadataState.Failed);
            var problem = run.MetadataProblem.ShouldNotBeNull();
            problem.Recovery.ShouldNotBe(SearchRecovery.Retry);
            messages.Add(problem.Message);

            // Nothing of the search is shown: no metadata, no owner, no references, no outcome.
            var view = SearchResults.Detail(run, Acme);
            view.Fields.ShouldBeEmpty();
            view.OwnerNote.ShouldBeNull();
            view.References.ShouldBeEmpty();
            view.Outcome.ShouldBeNull();
            view.ReferencesState.ShouldBe(SearchReferencesState.Unavailable);

            SearchPresentation.For(First, run).Announcement.ShouldNotBeNull().Text.ShouldBe(SearchMessages.SearchUnavailable);
        }

        // One message for all: it says neither that the search exists nor that it does not.
        messages.Distinct().ShouldBe([SearchMessages.SearchUnavailable]);
        SearchMessages.SearchUnavailable.ShouldContain("may not exist");
    }
}
