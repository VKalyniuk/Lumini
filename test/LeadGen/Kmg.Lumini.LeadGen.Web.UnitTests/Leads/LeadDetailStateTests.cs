using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Leads;

public class LeadDetailStateTests
{
    private static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");
    private static readonly Guid LeadId = Guid.Parse("e1000000-0000-0000-0000-000000000001");
    private static readonly Guid SourceSearchId = Guid.Parse("d1000000-0000-0000-0000-000000000001");

    private static readonly ProductGrants LeadReadOnly = new(SearchRead: false, SearchWrite: false, LeadRead: true, LeadWrite: false);
    private static readonly ProductGrants LeadWriteOnly = new(SearchRead: false, SearchWrite: false, LeadRead: true, LeadWrite: true);
    private static readonly ProductGrants Everything = new(SearchRead: true, SearchWrite: true, LeadRead: true, LeadWrite: true);

    internal static LeadDto Lead(string mapsUrl = "https://www.google.com/maps/place/?q=place_id:place-1", string? note = "Call after the holidays.") => new(
        LeadId,
        Acme,
        Guid.Parse("b1000000-0000-0000-0000-000000000001"),
        "GooglePlaces",
        "place-1",
        mapsUrl,
        LeadStatus.Reviewing,
        new DateTimeOffset(2026, 11, 3, 9, 0, 0, TimeSpan.Zero),
        new DateTimeOffset(2026, 11, 4, 9, 0, 0, TimeSpan.Zero),
        SourceSearchId,
        note);

    internal static LeadState ReadyIn(Guid organizationId)
    {
        var state = new LeadState();
        state.Observe(AuthStatus.Ready, organizationId);
        return state;
    }

    internal static ILeadApi Api(LeadDto lead)
    {
        var api = Substitute.For<ILeadApi>();
        api.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Result<LeadDto?>.Success(lead));
        return api;
    }

    internal static Result Failure(HttpStatusCode status, string message) =>
        new() { IsSuccess = false, StatusCode = status, ExceptionMessage = message };

    [Fact]
    public async Task LeadDetail_ReferenceOnly_DoesNotInventProviderContentOrLoadSearchForLeadOnlyCaller()
    {
        // The detail depends on the Lead API and the shared lifetime only: it cannot load a search.
        typeof(LeadDetailState).GetConstructors().ShouldHaveSingleItem().GetParameters()
            .Select(parameter => parameter.ParameterType).ShouldBe([typeof(ILeadApi), typeof(LeadState)]);

        var leads = Api(Lead());
        using var detail = new LeadDetailState(leads, ReadyIn(Acme));
        await detail.LoadAsync(LeadId);
        detail.Load.ShouldBe(LeadDetailLoad.Loaded);
        await leads.Received(1).GetByIdAsync(LeadId, Arg.Any<CancellationToken>());

        // A Lead-only reader sees the reference, its provider, status, note and times, and a safe
        // Maps link - no source search, no Edit, no Delete, and nothing of the business.
        var view = detail.View(LeadNavigation.ControlsFor(LeadReadOnly)).ShouldNotBeNull();
        view.Fields.Select(field => field.Label).ShouldBe([
            LeadMessages.ProviderLabel, LeadMessages.ReferenceLabel, LeadMessages.StatusLabel,
            LeadMessages.NoteLabel, LeadMessages.CreatedLabel, LeadMessages.UpdatedLabel]);
        view.Fields.Take(4).Select(field => field.Text).ShouldBe(["GooglePlaces", "place-1", "Reviewing", "Call after the holidays."]);
        view.Maps.ShouldBe(new SearchLink(LeadMessages.MapsLinkLabel, "https://www.google.com/maps/place/?q=place_id:place-1",
            LeadMessages.MapsLinkLabel + SearchMessages.OpensInNewTab));
        view.SourceSearchPath.ShouldBeNull();
        view.ShowsEdit.ShouldBeFalse();
        view.ShowsDelete.ShouldBeFalse();
        view.ShowsProviderFields.ShouldBeFalse();

        // The source search is linked only with Search Read; its own page still decides access.
        detail.View(LeadNavigation.ControlsFor(Everything)).ShouldNotBeNull().SourceSearchPath.ShouldBe($"searches/{SourceSearchId}");

        // An unsafe Maps address stays inert text, and a missing note is said, not invented.
        var unsafeApi = Api(Lead(mapsUrl: "javascript:alert(1)", note: null));
        using var unsafeDetail = new LeadDetailState(unsafeApi, ReadyIn(Acme));
        await unsafeDetail.LoadAsync(LeadId);
        var unsafeView = unsafeDetail.View(LeadNavigation.ControlsFor(LeadReadOnly)).ShouldNotBeNull();
        unsafeView.Maps.Href.ShouldBeNull();
        unsafeView.Fields.Single(field => field.Label == LeadMessages.NoteLabel).Text.ShouldBe(LeadMessages.NoNote);

        // Unknown and out of reach read alike; nothing is said to exist.
        var refused = Substitute.For<ILeadApi>();
        refused.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Result<LeadDto?>.Failure("Forbidden.", HttpStatusCode.Forbidden), Result<LeadDto?>.Success(null));
        using var hidden = new LeadDetailState(refused, ReadyIn(Acme));
        await hidden.LoadAsync(LeadId);
        hidden.Problem.ShouldNotBeNull().Message.ShouldBe(LeadMessages.LeadUnavailable);
        hidden.View(LeadNavigation.ControlsFor(Everything)).ShouldBeNull();
        await hidden.LoadAsync(LeadId);
        hidden.Problem.ShouldNotBeNull().Message.ShouldBe(LeadMessages.LeadUnavailable);
    }

    [Fact]
    public async Task LeadDetail_ProviderCapabilityUnavailable_StillOffersReferenceTriageWithoutRefetch()
    {
        // Provider content cannot be shown before LG-011 - and the address is not even a link.
        SearchResults.ProviderFieldsEnabled.ShouldBeFalse();
        var leads = Api(Lead(mapsUrl: string.Empty));
        leads.UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateLeadCommand>(), Arg.Any<CancellationToken>()).Returns(new Result());
        var context = ReadyIn(Acme);
        using var detail = new LeadDetailState(leads, context);
        await detail.LoadAsync(LeadId);

        // Triage of the reference is still offered to a writer, Search grants or not.
        var view = detail.View(LeadNavigation.ControlsFor(LeadWriteOnly)).ShouldNotBeNull();
        view.ShowsProviderFields.ShouldBeFalse();
        view.Maps.Href.ShouldBeNull();
        view.Fields.Single(field => field.Label == LeadMessages.ReferenceLabel).Text.ShouldBe("place-1");
        view.ShowsEdit.ShouldBeTrue();
        view.ShowsDelete.ShouldBeTrue();

        // Editing works on what was read: no second read, and nothing but the update is sent.
        detail.BeginEdit();
        var draft = detail.Draft.ShouldNotBeNull();
        draft.Status.ShouldBe(LeadStatus.Reviewing);
        draft.Note.ShouldBe("Call after the holidays.");
        draft.Status = LeadStatus.Qualified;
        (await detail.SaveEditAsync()).ShouldBe($"leads/{LeadId}");

        await leads.Received(1).GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await leads.Received(1).UpdateAsync(LeadId, Arg.Is<UpdateLeadCommand>(command =>
            command.Id == LeadId && command.Status == LeadStatus.Qualified && command.Note == "Call after the holidays."), Arg.Any<CancellationToken>());
        leads.ReceivedCalls().Count().ShouldBe(2);
        context.TakeAnnouncement(LeadId).ShouldBe(LeadMessages.Saved);
    }
}
