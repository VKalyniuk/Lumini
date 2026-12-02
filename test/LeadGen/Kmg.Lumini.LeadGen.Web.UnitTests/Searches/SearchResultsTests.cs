using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using static Kmg.Lumini.LeadGen.Web.UnitTests.Searches.SearchDetailFixtures;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class SearchResultsTests
{
    [Fact]
    public async Task SearchResults_BeforeAttributedCapability_SuppressesProviderFieldsAndShowsStoredReferences()
    {
        var api = Api(Run(First, SearchStatus.Partial, IncompleteReason.Timeout, 3), () => Task.FromResult(Result<SearchDto?>.Success(Stored(First, Acme))));
        var run = new SearchRunState(api);
        await run.RunAsync(Form(), Acme);
        run.Claim(First, Acme).ShouldNotBeNull();
        await run.LoadMetadataAsync(First);

        var view = SearchResults.Detail(run, Acme);

        // The live response is held, and still shows nothing of the businesses themselves.
        view.HoldsLiveRun.ShouldBeTrue();
        view.ShowsProviderFields.ShouldBeFalse();
        SearchResults.ProviderFieldsEnabled.ShouldBeFalse();
        var texts = Texts(view);
        foreach (var value in ProviderValues(3))
        {
            texts.ShouldNotContain(text => text.Contains(value, StringComparison.OrdinalIgnoreCase));
        }

        // The stored references, in rank order, each only its rank and its Maps link.
        view.ReferencesState.ShouldBe(SearchReferencesState.Shown);
        view.References.Select(reference => reference.Rank).ShouldBe([1, 2]);
        view.References[0].Maps.Href.ShouldBe("https://www.google.com/maps/place/?q=place_id:stored-place-1");
        view.References[0].Maps.Text.ShouldBe("Result 1 in Maps");

        // The outcome is the run's own: its status, reason and the count it actually received.
        var outcome = view.Outcome.ShouldNotBeNull();
        outcome.Status.ShouldBe(SearchStatus.Partial);
        outcome.ReceivedCount.ShouldBe(3);
        outcome.Reason.ShouldBe(SearchMessages.IncompleteReasonText(IncompleteReason.Timeout));
    }

    [Fact]
    public async Task SearchResults_MissingMetadataOrAttribution_DoesNotReconstructProviderDetails()
    {
        var metadata = new TaskCompletionSource<Result<SearchDto?>>();
        var api = Api(Run(First, SearchStatus.Completed, IncompleteReason.None, 2), () => metadata.Task);
        var run = new SearchRunState(api);
        await run.RunAsync(Form(), Acme);
        run.Claim(First, Acme).ShouldNotBeNull();

        // While the stored search loads, nothing is listed, and nothing is taken from the live rows.
        var load = run.LoadMetadataAsync(First);
        var loading = SearchResults.Detail(run, Acme);
        loading.ReferencesState.ShouldBe(SearchReferencesState.Loading);
        loading.References.ShouldBeEmpty();
        loading.Fields.ShouldBeEmpty();

        // The stored search fails to load: the run's status and count stay, the list stays empty.
        metadata.SetResult(Result<SearchDto?>.Failure("The service failed.", HttpStatusCode.InternalServerError));
        await load;

        var failed = SearchResults.Detail(run, Acme);
        failed.ReferencesState.ShouldBe(SearchReferencesState.Unavailable);
        failed.References.ShouldBeEmpty();
        failed.Fields.ShouldBeEmpty();
        failed.OwnerNote.ShouldBeNull();
        failed.HoldsLiveRun.ShouldBeTrue();
        failed.Outcome.ShouldNotBeNull().ReceivedCount.ShouldBe(2);
        failed.Outcome.Status.ShouldBe(SearchStatus.Completed);

        // No attribution is held at all, and its absence enables no provider field.
        failed.ShowsProviderFields.ShouldBeFalse();
        var texts = Texts(failed);
        foreach (var value in ProviderValues(2))
        {
            texts.ShouldNotContain(text => text.Contains(value, StringComparison.OrdinalIgnoreCase));
        }
    }
}
