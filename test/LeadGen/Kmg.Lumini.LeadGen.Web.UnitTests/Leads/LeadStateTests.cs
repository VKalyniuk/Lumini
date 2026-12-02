using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Queries;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Leads;

public class LeadStateTests
{
    private static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");
    private static readonly Guid LeadId = Guid.Parse("e1000000-0000-0000-0000-000000000001");
    private static readonly Guid OtherLeadId = Guid.Parse("e1000000-0000-0000-0000-000000000002");

    private static LeadState ReadyIn(Guid organizationId)
    {
        var state = new LeadState();
        state.Observe(AuthStatus.Ready, organizationId);
        return state;
    }

    [Fact]
    public async Task LeadState_ReloadSwitchOrSignOut_ClearsTransientDataAndRejectsLateCompletion()
    {
        // A reload starts from nothing: the state depends on nothing it could be restored from.
        typeof(LeadState).GetConstructors().ShouldHaveSingleItem().GetParameters().ShouldBeEmpty();
        var reloaded = ReadyIn(Acme);
        reloaded.TakeAnnouncement(LeadId).ShouldBeNull();

        // In one context an outcome crosses one navigation, once, to its own lead only.
        var state = ReadyIn(Acme);
        var released = 0;
        state.Released += () => released++;
        state.Announce(LeadId, "Saved as a lead.", state.Begin());
        state.TakeAnnouncement(LeadId).ShouldBe("Saved as a lead.");
        state.TakeAnnouncement(LeadId).ShouldBeNull();
        state.Announce(LeadId, "Saved as a lead.", state.Begin());
        state.TakeAnnouncement(OtherLeadId).ShouldBeNull();
        state.TakeAnnouncement(LeadId).ShouldBeNull();

        // The same context observed again, as an auth refresh does, changes nothing.
        var ticket = state.Begin();
        state.Announce(LeadId, "Saved as a lead.", ticket);
        state.Observe(AuthStatus.Ready, Acme);
        state.IsCurrent(ticket).ShouldBeTrue();
        released.ShouldBe(0);

        // A switch: what was held is dropped, the views are told, and a request started before
        // can no longer act - nor can an outcome it tries to hand on.
        state.Observe(AuthStatus.Ready, AcmeNetherlands);
        released.ShouldBe(1);
        state.IsCurrent(ticket).ShouldBeFalse();
        state.TakeAnnouncement(LeadId).ShouldBeNull();
        state.Announce(LeadId, "Saved as a lead.", ticket);
        state.TakeAnnouncement(LeadId).ShouldBeNull();

        // Switching back does not revive the old ticket: the generation has moved on.
        state.Observe(AuthStatus.Ready, Acme);
        state.IsCurrent(ticket).ShouldBeFalse();

        // A sign-out, or any status in which the caller cannot work, drops everything too.
        var beforeSignOut = state.Begin();
        state.Announce(LeadId, "Saved as a lead.", beforeSignOut);
        state.Observe(AuthStatus.SignedOut, null);
        state.IsCurrent(beforeSignOut).ShouldBeFalse();
        state.TakeAnnouncement(LeadId).ShouldBeNull();
        state.IsCurrent(state.Begin()).ShouldBeFalse();
        state.OrganizationId.ShouldBeNull();

        // Signing in again in the same organization is a new context, not the old one.
        state.Observe(AuthStatus.Ready, Acme);
        state.IsCurrent(beforeSignOut).ShouldBeFalse();
        state.IsCurrent(state.Begin()).ShouldBeTrue();

        var unavailable = ReadyIn(Acme);
        var held = unavailable.Begin();
        unavailable.Observe(AuthStatus.ContextUnavailable, null);
        unavailable.IsCurrent(held).ShouldBeFalse();

        // A list load the page left, or a switch overtook, never replaces what came after it.
        var late = new TaskCompletionSource<Result<PaginatedList<LeadSummaryDto>>>();
        var calls = 0;
        var api = Substitute.For<ILeadApi>();
        api.GetListAsync(Arg.Any<GetLeadsQuery>(), Arg.Any<CancellationToken>())
            .Returns(_ => ++calls == 1
                ? late.Task
                : Task.FromResult(Result<PaginatedList<LeadSummaryDto>>.Success(PaginatedList<LeadSummaryDto>.Create([], 0, 50, 0))));
        using var history = new LeadHistory(api);

        var stale = history.LoadAsync(Acme);
        await history.ContextChangedAsync(AcmeNetherlands);
        history.State.ShouldBe(LeadHistoryState.Empty);

        late.SetResult(Result<PaginatedList<LeadSummaryDto>>.Success(PaginatedList<LeadSummaryDto>.Create(
            [new LeadSummaryDto(LeadId, Acme, Guid.Empty, "GooglePlaces", "place-1", "https://maps.test", LeadStatus.New, default, default)],
            0, 50, 1)));
        await stale;
        history.State.ShouldBe(LeadHistoryState.Empty);
        history.Rows.ShouldBeEmpty();
    }
}
