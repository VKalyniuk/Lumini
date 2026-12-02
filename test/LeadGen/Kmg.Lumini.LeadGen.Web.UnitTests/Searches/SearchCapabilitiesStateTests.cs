using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class SearchCapabilitiesStateTests
{
    private static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");

    private static readonly ProviderNotices Notices = new("https://leadgen.example/terms", "https://leadgen.example/privacy");

    private static Result<SearchCapabilitiesDto> Allowed(bool transform = true) =>
        Result<SearchCapabilitiesDto>.Success(new SearchCapabilitiesDto { CanRunSearch = true, CanTransformLiveResults = transform });

    private static FoundBusinessDto Business() => new(
        1, "place-1", "Bakery 1", "bakery", "Street 1", null, "https://bakery1.example", "https://maps.google.com/?cid=1", 4.5, 10, "OPERATIONAL")
    {
        Attributions = [new PlaceAttributionDto("City Guide", "https://cityguide.example/")]
    };

    /// <summary>Answers each capabilities GET with the next scripted task.</summary>
    private static (ISearchApi Api, Func<int> Sent) Api(params Func<Task<Result<SearchCapabilitiesDto>>>[] answers)
    {
        var sent = 0;
        var api = Substitute.For<ISearchApi>();
        api.GetCapabilitiesAsync(Arg.Any<CancellationToken>())
            .Returns(_ => answers[Math.Min(++sent, answers.Length) - 1]());
        return (api, () => sent);
    }

    private static void ShouldOfferNothing(SearchCapabilitiesState state)
    {
        state.CanRunSearch.ShouldBeFalse();
        state.CanShowLiveContent.ShouldBeFalse();
        state.CanTransformLiveResults.ShouldBeFalse();
        state.RunUnavailableReason.ShouldNotBeNull();
    }

    [Fact]
    public async Task SearchCapabilitiesState_MissingFailedOrStaleResponse_DoesNotEnableActions()
    {
        // Unknown before any answer.
        var (unknownApi, _) = Api(() => Task.FromResult(Allowed()));
        var unknown = new SearchCapabilitiesState(unknownApi, Notices);
        ShouldOfferNothing(unknown);
        unknown.RunUnavailableReason.ShouldBe(SearchMessages.CapabilitiesLoading);

        // Missing: a success without capabilities, or fields an older service leaves out.
        foreach (var missing in new[] { Result<SearchCapabilitiesDto>.Success(null!), Result<SearchCapabilitiesDto>.Success(new SearchCapabilitiesDto()) })
        {
            var (api, _) = Api(() => Task.FromResult(missing));
            var state = new SearchCapabilitiesState(api, Notices);
            await state.LoadAsync(Acme);
            ShouldOfferNothing(state);
        }

        // Failed: a refusal, a transport failure, or no envelope at all.
        foreach (var failure in new Func<Task<Result<SearchCapabilitiesDto>>>[]
        {
            () => Task.FromResult(Result<SearchCapabilitiesDto>.Failure("Forbidden", HttpStatusCode.Forbidden)),
            () => Task.FromException<Result<SearchCapabilitiesDto>>(new HttpRequestException("The network is down.")),
            () => Task.FromResult<Result<SearchCapabilitiesDto>>(null!)
        })
        {
            var (api, _) = Api(failure);
            var state = new SearchCapabilitiesState(api, Notices);
            await state.LoadAsync(Acme);
            ShouldOfferNothing(state);
            state.LoadState.ShouldBe(SearchCapabilitiesLoad.Failed);
            state.RunUnavailableReason.ShouldBe(SearchMessages.CapabilitiesLoadFailed);
        }

        // Stale: an answer to a request a context change overtook is dropped when it arrives.
        var late = new TaskCompletionSource<Result<SearchCapabilitiesDto>>();
        var (staleApi, sent) = Api(() => late.Task);
        var stale = new SearchCapabilitiesState(staleApi, Notices);
        var loading = stale.LoadAsync(Acme);
        stale.ContextChanged(AcmeNetherlands);
        late.SetResult(Allowed());
        await loading;
        ShouldOfferNothing(stale);
        stale.LoadState.ShouldBe(SearchCapabilitiesLoad.None);
        sent().ShouldBe(1);
    }

    [Fact]
    public async Task SearchCapabilitiesState_ContextInvalidated_ClearsLiveCreditsAndFlags()
    {
        var (api, sent) = Api(() => Task.FromResult(Allowed()), () => Task.FromResult(Allowed()));
        var state = new SearchCapabilitiesState(api, Notices);
        var revoked = 0;
        state.LiveContentRevoked += () => revoked++;

        await state.LoadAsync(Acme);
        state.CanRunSearch.ShouldBeTrue();
        state.CanTransformLiveResults.ShouldBeTrue();
        state.RunUnavailableReason.ShouldBeNull();
        var business = Business();
        state.LiveContent(business).ShouldBeSameAs(business);
        ProviderAttribution.For(state.LiveContent(business)!).Credits.ShouldHaveSingleItem();

        // A switch of organization: every flag and the live credits go at once, before any recheck.
        state.ContextChanged(AcmeNetherlands);
        state.CanRunSearch.ShouldBeFalse();
        state.CanTransformLiveResults.ShouldBeFalse();
        state.LiveContent(business).ShouldBeNull();
        state.LoadState.ShouldBe(SearchCapabilitiesLoad.None);
        revoked.ShouldBe(1);

        // The same context again changes nothing; the new one is asked anew.
        state.ContextChanged(AcmeNetherlands);
        revoked.ShouldBe(1);
        await state.LoadAsync(AcmeNetherlands);
        state.CanRunSearch.ShouldBeTrue();
        sent().ShouldBe(2);

        // A sign-out or auth refresh releases the same way.
        state.Release();
        state.CanShowLiveContent.ShouldBeFalse();
        state.LiveContent(business).ShouldBeNull();
        revoked.ShouldBe(2);
    }

    [Fact]
    public async Task SearchCapabilitiesState_DisplayCapabilityOrNoticesRevoked_DropsLiveCardsAndDiscovery()
    {
        var recheck = new TaskCompletionSource<Result<SearchCapabilitiesDto>>();
        var (api, _) = Api(
            () => Task.FromResult(Allowed()),
            () => recheck.Task,
            () => Task.FromResult(Allowed()),
            () => Task.FromException<Result<SearchCapabilitiesDto>>(new HttpRequestException("The network is down.")));
        var state = new SearchCapabilitiesState(api, Notices);

        // Expanded cards and a transient discovery are held only while live content is allowed.
        FoundBusinessDto? expandedCard = null;
        object? discovery = null;
        state.LiveContentRevoked += () =>
        {
            expandedCard = null;
            discovery = null;
        };

        await state.LoadAsync(Acme);
        expandedCard = state.LiveContent(Business());
        discovery = state.LiveContent(new object());
        expandedCard.ShouldNotBeNull();
        discovery.ShouldNotBeNull();

        // An explicit recheck keeps what is known until it answers, then the revocation drops them.
        var rechecking = state.LoadAsync(Acme);
        state.CanShowLiveContent.ShouldBeTrue();
        recheck.SetResult(Result<SearchCapabilitiesDto>.Success(new SearchCapabilitiesDto { CanRunSearch = false, CanTransformLiveResults = true }));
        await rechecking;
        state.CanShowLiveContent.ShouldBeFalse();
        state.CanTransformLiveResults.ShouldBeFalse();
        state.RunUnavailableReason.ShouldBe(SearchMessages.RunUnavailable);
        expandedCard.ShouldBeNull();
        discovery.ShouldBeNull();
        state.LiveContent(Business()).ShouldBeNull();

        // Allowed again, then a recheck that fails: unknown counts as revoked.
        await state.LoadAsync(Acme);
        expandedCard = state.LiveContent(Business());
        await state.LoadAsync(Acme);
        state.LoadState.ShouldBe(SearchCapabilitiesLoad.Failed);
        expandedCard.ShouldBeNull();

        // Without valid notices the service's permission does not make live content displayable.
        var (allowingApi, _) = Api(() => Task.FromResult(Allowed()));
        var withoutNotices = new SearchCapabilitiesState(allowingApi, ProviderNotices.None);
        await withoutNotices.LoadAsync(Acme);
        withoutNotices.LoadState.ShouldBe(SearchCapabilitiesLoad.Loaded);
        withoutNotices.CanShowLiveContent.ShouldBeFalse();
        withoutNotices.LiveContent(Business()).ShouldBeNull();
    }
}
