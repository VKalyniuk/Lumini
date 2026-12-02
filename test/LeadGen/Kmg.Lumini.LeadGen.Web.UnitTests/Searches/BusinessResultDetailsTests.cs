using System.Globalization;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using static Kmg.Lumini.LeadGen.Web.UnitTests.Searches.SearchDetailFixtures;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class BusinessResultDetailsTests
{
    private static readonly ProductGrants Everything = new(SearchRead: true, SearchWrite: true, LeadRead: true, LeadWrite: true);
    private static readonly ProductGrants ReadOnly = new(SearchRead: true, SearchWrite: false, LeadRead: true, LeadWrite: false);

    /// <summary>A business whose provider details may be shown: its credit was checked.</summary>
    private static FoundBusinessDto Displayable(int rank) => Business(rank) with { Attributions = [] };

    /// <summary>A business listed by reference only: its credit cannot be checked.</summary>
    private static FoundBusinessDto ReferenceOnly(int rank) => Business(rank) with { Attributions = null };

    private static LiveSearchRun Live(Guid searchId, Guid organizationId, int generation, params FoundBusinessDto[] rows) =>
        new(new SearchRunDto(searchId, SearchStatus.Completed, IncompleteReason.None, rows), organizationId, "bakery", "Lviv, Ukraine", generation);

    /// <summary>The stored search of <see cref="First"/> in Acme, holding references for ranks 1 and 2.</summary>
    private static SearchDto StoredFirst => Stored(First, Acme);

    private static LeadSaveEntry Entry(ProductGrants grants, Guid searchOrganizationId) =>
        LeadPresentation.EntryFor(grants, searchOrganizationId, Acme);

    private static BusinessDetailField Field(BusinessDetailsView view, string label) =>
        view.Fields.Single(field => field.Label == label);

    [Fact]
    public void BusinessResultDetailsState_LiveOrReferenceRow_OffersOnlyValidExpansion()
    {
        var live = Live(First, Acme, 1, Displayable(1), ReferenceOnly(2));
        var state = new BusinessResultDetailsState();

        BusinessResultDetailsState.Offers(Displayable(1)).ShouldBeTrue();
        BusinessResultDetailsState.Offers(ReferenceOnly(2)).ShouldBeFalse();
        BusinessResultDetailsState.Offers(null).ShouldBeFalse();

        // A reference-only result, a rank the response does not hold, or no live response at all
        // has nothing to expand.
        state.Open(live, 2).ShouldBeFalse();
        state.Open(live, 9).ShouldBeFalse();
        state.Open(null, 1).ShouldBeFalse();
        state.ExpandedRank.ShouldBeNull();

        // Its details are not even presentable.
        BusinessResultDetailsPresentation.For(ReferenceOnly(2), First, StoredFirst, LeadSaveEntry.None).ShouldBeNull();

        state.Open(live, 1).ShouldBeTrue();
        state.ExpandedRank.ShouldBe(1);
        BusinessResultDetailsPresentation.For(Displayable(1), First, StoredFirst, LeadSaveEntry.None).ShouldNotBeNull().Rank.ShouldBe(1);
    }

    [Fact]
    public void BusinessResultDetailsState_SecondRowOpened_ClosesFirstByOriginalRank()
    {
        // Given out of rank order, as an alternate ordering draws them.
        var live = Live(First, Acme, 1, Displayable(3), Displayable(1), Displayable(2));
        var state = new BusinessResultDetailsState();
        var closed = new List<int>();
        state.Closed += closed.Add;

        state.Toggle(live, 3).ShouldBeTrue();
        state.Toggle(live, 1).ShouldBeTrue();

        // Only one open, identified by its original rank, never by where it was drawn.
        state.ExpandedRank.ShouldBe(1);
        state.IsExpanded(3).ShouldBeFalse();
        closed.ShouldBe([3]);

        // Toggling the open row closes it.
        state.Toggle(live, 1).ShouldBeFalse();
        state.ExpandedRank.ShouldBeNull();
        closed.ShouldBe([3, 1]);
    }

    [Fact]
    public void BusinessResultDetails_OptionalFieldsAndZeroReviews_DoesNotInventValues()
    {
        var sparse = new FoundBusinessDto(1, "place-1", "Bakery One", null, "   ", null, null, null, null, 0, null) { Attributions = [] };

        var view = BusinessResultDetailsPresentation.For(sparse, First, StoredFirst, LeadSaveEntry.None).ShouldNotBeNull();

        view.Heading.ShouldBe("Bakery One");
        foreach (var label in new[]
        {
            SearchMessages.CategoryLabel, SearchMessages.AddressLabel, SearchMessages.PhoneLabel, SearchMessages.WebsiteLabel,
            SearchMessages.MapsLabel, SearchMessages.RatingLabel, SearchMessages.BusinessStatusLabel
        })
        {
            var field = Field(view, label);
            field.Supplied.ShouldBeFalse();
            field.Value.Text.ShouldBe(SearchMessages.NotSupplied);
            field.Value.Href.ShouldBeNull();
        }

        // Zero reviews is zero; a missing rating is no rating, not zero stars.
        var reviews = Field(view, SearchMessages.ReviewCountLabel);
        reviews.Supplied.ShouldBeTrue();
        reviews.Value.Text.ShouldBe("0");
        Field(view, SearchMessages.RatingLabel).Value.Text.ShouldNotContain("0");

        // No closed status is inferred from a missing website, and no unknown status is renamed.
        Field(view, SearchMessages.BusinessStatusLabel).Value.Text.ShouldNotContain("closed", Case.Insensitive);
        var full = BusinessResultDetailsPresentation.For(Displayable(2) with { BusinessStatus = "SOMETHING_NEW" }, First, StoredFirst, LeadSaveEntry.None).ShouldNotBeNull();
        Field(full, SearchMessages.BusinessStatusLabel).Value.Text.ShouldBe("SOMETHING_NEW");
        Field(full, SearchMessages.CategoryLabel).Value.Text.ShouldBe("live-category");
        Field(full, SearchMessages.AddressLabel).Value.Text.ShouldBe("Live Street 2");
        Field(full, SearchMessages.PhoneLabel).Value.Text.ShouldBe("+380-live-2");
        Field(full, SearchMessages.RatingLabel).Value.Text.ShouldBe("4.5");
        Field(full, SearchMessages.ReviewCountLabel).Value.Text.ShouldBe("10");
    }

    [Fact]
    public void BusinessResultDetails_UnsafeLinksAndAttribution_UsesSharedSafePresentation()
    {
        var hostile = Displayable(1) with
        {
            Name = "<script>alert(1)</script>",
            WebsiteUrl = "javascript:alert(1)",
            MapsUrl = "//maps.example/place"
        };
        hostile = hostile with { Attributions = [new PlaceAttributionDto("Local Guide", "javascript:alert(2)"), new PlaceAttributionDto("Directory", "https://directory.example/x")] };

        var view = BusinessResultDetailsPresentation.For(hostile, First, StoredFirst, LeadSaveEntry.None).ShouldNotBeNull();

        // Unsafe supplied addresses stay inert text, with why they are not links.
        var website = Field(view, SearchMessages.WebsiteLabel);
        website.Value.ShouldBe(SearchLinks.For("javascript:alert(1)", "javascript:alert(1)"));
        website.Value.Href.ShouldBeNull();
        website.Note.ShouldBe(SearchMessages.LinkUnavailable);
        var maps = Field(view, SearchMessages.MapsLabel);
        maps.Value.Href.ShouldBeNull();
        maps.Note.ShouldBe(SearchMessages.LinkUnavailable);

        // The name is text for Razor to encode, never markup made safe by changing it.
        view.Heading.ShouldBe("<script>alert(1)</script>");

        // The section's credit is LG-011's, for this business only.
        var shared = ProviderAttribution.For(hostile);
        view.Credit.Kind.ShouldBe(shared.Kind);
        view.Credit.Credits.ShouldBe(shared.Credits);
        view.Credit.ShowsGoogleMaps.ShouldBeTrue();
        view.Credit.Credits.Select(credit => credit.Href).ShouldBe([null, "https://directory.example/x"]);
        view.Provider.Text.ShouldBe(ProviderAttribution.GoogleMapsText);

        // A safe address is a new-tab link under LG-007's rules.
        var safe = BusinessResultDetailsPresentation.For(Displayable(2), First, StoredFirst, LeadSaveEntry.None).ShouldNotBeNull();
        var safeWebsite = Field(safe, SearchMessages.WebsiteLabel);
        safeWebsite.Value.Href.ShouldBe("https://live-bakery2.example/");
        safeWebsite.Value.AccessibleName.ShouldEndWith(SearchMessages.OpensInNewTab);
        safeWebsite.Note.ShouldBeNull();
        Field(safe, SearchMessages.MapsLabel).Value.ShouldBe(SearchLinks.For("https://maps.example/live-2", SearchMessages.MapsLinkLabel(2)));
    }

    [Fact]
    public async Task BusinessResultDetails_MetadataAvailableOrFailed_SeparatesRunTimeFromVerification()
    {
        var finished = StoredFirst.FinishedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

        // Authorized metadata of the same search gives the run's completion time.
        var loaded = new SearchRunState(Api(Run(First, SearchStatus.Completed, IncompleteReason.None, 1), () => Task.FromResult(Result<SearchDto?>.Success(StoredFirst))));
        await loaded.LoadMetadataAsync(First);
        var available = BusinessResultDetailsPresentation.For(Displayable(1), First, loaded.Metadata, LeadSaveEntry.None).ShouldNotBeNull();
        available.RunCompletion.ShouldBe(new SearchField(SearchMessages.RunCompletedLabel, finished));

        // It is the run's completion, never a verification or freshness claim.
        SearchMessages.RunCompletedLabel.ShouldNotContain("verif", Case.Insensitive);
        SearchMessages.RunCompletedNote.ShouldContain("not when each detail was checked");
        available.Fields.ShouldAllBe(field => !field.Label.Contains("verif", StringComparison.OrdinalIgnoreCase));

        // A failed metadata read keeps the live details with the time unavailable.
        var failed = new SearchRunState(Api(Run(First, SearchStatus.Completed, IncompleteReason.None, 1), () => Task.FromResult(Result<SearchDto?>.Failure("Unavailable.", System.Net.HttpStatusCode.ServiceUnavailable))));
        await failed.LoadMetadataAsync(First);
        failed.MetadataState.ShouldBe(SearchMetadataState.Failed);
        var unavailable = BusinessResultDetailsPresentation.For(Displayable(1), First, failed.Metadata, LeadSaveEntry.None).ShouldNotBeNull();
        unavailable.RunCompletion.ShouldBe(new SearchField(SearchMessages.RunCompletedLabel, SearchMessages.RunCompletedUnavailable));
        unavailable.Fields.ShouldBe(available.Fields);

        // Metadata of another search is not this run's.
        BusinessResultDetailsPresentation.For(Displayable(1), Guid.Parse("d1000000-0000-0000-0000-000000000009"), StoredFirst, LeadSaveEntry.None)
            .ShouldNotBeNull().RunCompletion.Text.ShouldBe(SearchMessages.RunCompletedUnavailable);
    }

    [Fact]
    public void BusinessResultDetails_NoDiscoveryResult_ShowsNotChecked()
    {
        // A business missing every optional field still has no failed check: it is simply not checked.
        var sparse = new FoundBusinessDto(1, "place-1", "Bakery One", null, null, null, null, null, null, null, null) { Attributions = [] };

        foreach (var business in new[] { Displayable(1), sparse })
        {
            var view = BusinessResultDetailsPresentation.For(business, First, StoredFirst, LeadSaveEntry.None).ShouldNotBeNull();
            view.Discovery.ShouldBe(new SearchField(SearchMessages.SocialDiscoveryLabel, SearchMessages.NotChecked));
            view.Fields.ShouldAllBe(field => !field.Value.Text.Contains("failed", StringComparison.OrdinalIgnoreCase));
        }

        // A blank discovery text is no result either.
        BusinessResultDetailsPresentation.For(Displayable(1), First, StoredFirst, LeadSaveEntry.None, "  ")
            .ShouldNotBeNull().Discovery.Text.ShouldBe(SearchMessages.NotChecked);
        SearchMessages.NotCheckedNote.ShouldContain("not a failed check");
    }

    [Fact]
    public void BusinessResultDetailsState_CloseOrFilterHide_PreservesSelectionAndFilters()
    {
        var live = Live(First, Acme, 1, Displayable(1), Displayable(2), Displayable(3));
        var view = new SearchResultView();
        var selection = new LeadSelection(StoredFirst);
        selection.Toggle(1);
        var state = new BusinessResultDetailsState();
        var closed = new List<int>();
        state.Closed += closed.Add;

        view.Project(live, canTransform: true);
        state.Open(live, 1);

        // A filter that hides the open row closes it, focus untouched.
        view.Filters.Name = "Live Bakery 2";
        var projection = view.Project(live, canTransform: true);
        state.Sync(live, [.. projection.Rows.Select(business => business.Rank)]);

        state.ExpandedRank.ShouldBeNull();
        closed.ShouldBe([1]);
        state.TakeFocus(1).ShouldBeFalse();
        view.Filters.Name.ShouldBe("Live Bakery 2");
        selection.IsSelected(1).ShouldBeTrue();
        selection.Count.ShouldBe(1);

        // A visible open row stays open; closing it leaves filters and selection as they are.
        state.Open(live, 2).ShouldBeTrue();
        state.Sync(live, [.. projection.Rows.Select(business => business.Rank)]);
        state.ExpandedRank.ShouldBe(2);
        state.Close(focusInside: false);
        state.ExpandedRank.ShouldBeNull();
        view.Filters.Name.ShouldBe("Live Bakery 2");
        view.IsDefault.ShouldBeFalse();
        selection.IsSelected(1).ShouldBeTrue();
    }

    [Fact]
    public async Task BusinessResultDetailsState_DepartureReloadOrContextChange_DropsLiveContent()
    {
        var run = new SearchRunState(Api(Run(First, SearchStatus.Completed, IncompleteReason.None, 2), () => Task.FromResult(Result<SearchDto?>.Success(StoredFirst))));
        await run.RunAsync(Form(), Acme);
        var live = run.Claim(First, Acme).ShouldNotBeNull();
        var state = new BusinessResultDetailsState();
        var displayable = live with { Run = live.Run with { Results = [.. live.Run.Results.Select(business => business with { Attributions = [] })] } };

        state.Open(displayable, 1).ShouldBeTrue();

        // Leaving the view drops the live response; the state follows it.
        run.LeaveView();
        run.Live.ShouldBeNull();
        state.Sync(run.Live, [1, 2]);
        state.ExpandedRank.ShouldBeNull();

        // Another run of the same search, or another organization, is another response.
        foreach (var other in new[] { displayable with { Generation = displayable.Generation + 1 }, displayable with { OrganizationId = AcmeNetherlands } })
        {
            state.Open(displayable, 1).ShouldBeTrue();
            state.Sync(other, [1, 2]);
            state.ExpandedRank.ShouldBeNull();
        }

        // An explicit clear - a leave, sign-out or a revoked capability - drops it too.
        state.Open(displayable, 2).ShouldBeTrue();
        state.Clear();
        state.ExpandedRank.ShouldBeNull();

        // A reload holds no live run: nothing can be opened, and nothing is fetched to restore it.
        var reloaded = new SearchRunState(Api(Run(First, SearchStatus.Completed, IncompleteReason.None, 2), () => Task.FromResult(Result<SearchDto?>.Success(StoredFirst))));
        reloaded.Claim(First, Acme).ShouldBeNull();
        state.Open(reloaded.Live, 1).ShouldBeFalse();
    }

    [Fact]
    public void BusinessResultDetails_ReferenceHistory_OffersMapsAndNoRerunOfItsOwn()
    {
        var history = new SearchDetailView(
            [], null, SearchReferencesState.Shown,
            [new SearchReference(1, SearchLinks.For("https://www.google.com/maps/place/?q=place_id:stored-place-1", SearchMessages.MapsLinkLabel(1))),
             new SearchReference(2, SearchLinks.For("javascript:alert(1)", SearchMessages.MapsLinkLabel(2)))],
            null, HoldsLiveRun: false, ShowsProviderFields: false);

        var writer = BusinessResultDetailsPresentation.ForHistory(history).ShouldNotBeNull();
        writer.Explanation.ShouldBe(SearchMessages.ReferenceHistoryNote);
        writer.References.Select(reference => reference.Maps.Href).ShouldBe(["https://www.google.com/maps/place/?q=place_id:stored-place-1", null]);
        writer.References.Count.ShouldBe(2);

        // Rerun is the page's action row alone (SearchRerunPrefill.EntryFor), so the history view
        // carries no second link to it.
        typeof(BusinessReferenceHistoryView).GetProperties().Select(property => property.Name).ShouldNotContain("RerunPath");

        // Missing content is never a not-found claim.
        writer.Explanation.ShouldNotContain("not found", Case.Insensitive);

        // A held live response is not history; no references, nothing to explain.
        BusinessResultDetailsPresentation.ForHistory(history with { HoldsLiveRun = true }).ShouldBeNull();
        BusinessResultDetailsPresentation.ForHistory(history with { References = [] }).ShouldBeNull();
    }

    [Fact]
    public void BusinessResultDetails_SaveEntry_UsesOnlyAuthorizedSearchRankProof()
    {
        var view = BusinessResultDetailsPresentation.For(Displayable(2), First, StoredFirst, Entry(Everything, Acme)).ShouldNotBeNull();

        // The row's own save: Search ID and original rank only.
        view.SavePath.ShouldBe(LeadPresentation.SaveOnePath(First, 2));
        view.SaveLabel.ShouldBe(LeadMessages.SaveOneLabel(2));
        foreach (var value in ProviderValues(2))
        {
            view.SavePath.ShouldNotBeNull().ShouldNotContain(value);
        }

        // No save without Lead Write, from another organization, without authorized metadata, or
        // for a rank the stored search does not hold.
        BusinessResultDetailsPresentation.For(Displayable(2), First, StoredFirst, Entry(ReadOnly, Acme)).ShouldNotBeNull().SavePath.ShouldBeNull();
        BusinessResultDetailsPresentation.For(Displayable(2), First, StoredFirst, Entry(Everything, AcmeNetherlands)).ShouldNotBeNull().SavePath.ShouldBeNull();
        BusinessResultDetailsPresentation.For(Displayable(2), First, null, Entry(Everything, Acme)).ShouldNotBeNull().SavePath.ShouldBeNull();
        BusinessResultDetailsPresentation.For(Displayable(7), First, StoredFirst, Entry(Everything, Acme)).ShouldNotBeNull().SavePath.ShouldBeNull();
    }

    [Fact]
    public void BusinessResultDetails_DiscoveryPendingFailedOrMissingContacts_DoesNotBlockSave()
    {
        var entry = Entry(Everything, Acme);
        var expected = LeadPresentation.SaveOnePath(First, 1);
        var sparse = new FoundBusinessDto(1, "place-1", "Bakery One", null, null, null, null, null, null, null, null) { Attributions = [] };

        foreach (var business in new[] { Displayable(1), sparse })
        {
            foreach (var discovery in new[] { null, "Checking", "Failed" })
            {
                var view = BusinessResultDetailsPresentation.For(business, First, StoredFirst, entry, discovery).ShouldNotBeNull();
                view.SavePath.ShouldBe(expected);
                view.Discovery.Text.ShouldBe(discovery ?? SearchMessages.NotChecked);
            }
        }
    }

    [Fact]
    public void BusinessResultDetailsState_OpenAndClose_ExposesStableSectionAndFocusTarget()
    {
        var live = Live(First, Acme, 1, Displayable(4), Displayable(5));
        var state = new BusinessResultDetailsState();

        // Ids follow the original rank, so the toggle controls the same section however it is drawn.
        BusinessResultDetailsState.ToggleId(4).ShouldBe("business-toggle-4");
        BusinessResultDetailsState.SectionId(4).ShouldBe("business-details-4");
        BusinessResultDetailsState.HeadingId(4).ShouldBe("business-details-heading-4");
        BusinessResultDetailsState.SectionId(4).ShouldNotBe(BusinessResultDetailsState.SectionId(5));

        // Opening moves no focus.
        state.Open(live, 4).ShouldBeTrue();
        state.TakeFocus(4).ShouldBeFalse();

        // Closing from inside returns focus to the row's own toggle, once.
        state.Close(focusInside: true);
        state.ExpandedRank.ShouldBeNull();
        state.TakeFocus(5).ShouldBeFalse();
        state.TakeFocus(4).ShouldBeTrue();
        state.TakeFocus(4).ShouldBeFalse();

        // Closing with the toggle itself, or opening another row, moves none.
        state.Toggle(live, 4);
        state.Toggle(live, 4).ShouldBeFalse();
        state.TakeFocus(4).ShouldBeFalse();
        state.Open(live, 4);
        state.Open(live, 5);
        state.TakeFocus(4).ShouldBeFalse();
        state.TakeFocus(5).ShouldBeFalse();
    }
}
