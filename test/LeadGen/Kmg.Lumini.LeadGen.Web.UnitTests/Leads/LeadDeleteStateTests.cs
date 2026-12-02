using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Leads;

public class LeadDeleteStateTests
{
    private static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");
    private static readonly Guid LeadA = Guid.Parse("e1000000-0000-0000-0000-00000000000a");
    private static readonly Guid LeadB = Guid.Parse("e1000000-0000-0000-0000-00000000000b");

    private static ILeadApi Api(params Func<Task<Result>>[] answers)
    {
        var api = Substitute.For<ILeadApi>();
        var next = 0;
        api.DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(_ => answers[Math.Min(next++, answers.Length - 1)]());
        return api;
    }

    private static Func<Task<Result>> Pending(TaskCompletionSource<Result> answer) => () => answer.Task;

    private static Func<Task<Result>> Success() => () => Task.FromResult(new Result());

    private static Func<Task<Result>> Refusal(HttpStatusCode status, string message) =>
        () => Task.FromResult(LeadDetailStateTests.Failure(status, message));

    private static Func<Task<Result>> Lost() =>
        () => Task.FromException<Result>(new HttpRequestException("The network is down."));

    private static LeadDeleteState Shown(ILeadApi leads, LeadState context, Guid leadId, string reference = "place-a")
    {
        var deletion = new LeadDeleteState(leads, context);
        deletion.Bind(leadId, reference);
        return deletion;
    }

    [Fact]
    public async Task LeadDelete_ConfirmCancelOrFailure_PreservesDeclaredRemovalFlow()
    {
        var leads = Api(
            Refusal(HttpStatusCode.Conflict, "The lead changed meanwhile."),
            Success());
        using var deletion = Shown(leads, LeadDetailStateTests.ReadyIn(Acme), LeadA);

        // Nothing is sent without the confirmation.
        (await deletion.ConfirmAsync(LeadA, mayDelete: true)).ShouldBeNull();

        // Cancel in the confirmation sends nothing and keeps the lead.
        deletion.Open(LeadA, mayDelete: true).ShouldBeTrue();
        deletion.IsOpen.ShouldBeTrue();
        deletion.Close();
        deletion.IsOpen.ShouldBeFalse();
        await leads.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());

        // The confirmation says what is lost and what stays.
        LeadMessages.DeleteExplanation.ShouldContain("note");
        LeadMessages.DeleteExplanation.ShouldContain("search history");

        // A refusal keeps the detail with the service's words.
        deletion.Open(LeadA, mayDelete: true);
        (await deletion.ConfirmAsync(LeadA, mayDelete: true)).ShouldBeNull();
        deletion.IsOpen.ShouldBeFalse();
        deletion.Problem.ShouldBe(new LeadProblem("The lead changed meanwhile.", LeadRecovery.None));

        // A confirmed delete returns to the active organization's list.
        deletion.Open(LeadA, mayDelete: true);
        (await deletion.ConfirmAsync(LeadA, mayDelete: true)).ShouldBe("leads");
        await leads.Received(2).DeleteAsync(LeadA, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LeadDelete_OpenThenRouteChange_CannotDeleteNewIdentity()
    {
        var leads = Api(Success());
        using var deletion = Shown(leads, LeadDetailStateTests.ReadyIn(Acme), LeadA, "place-a");

        // The confirmation captures lead A and shows its reference.
        deletion.Open(LeadA, mayDelete: true).ShouldBeTrue();
        deletion.Target.ShouldNotBeNull().LeadId.ShouldBe(LeadA);
        deletion.Target.Reference.ShouldBe("place-a");

        // The route already says B before the page ended the view: confirming sends nothing.
        (await deletion.ConfirmAsync(LeadB, mayDelete: true)).ShouldBeNull();
        deletion.IsOpen.ShouldBeFalse();
        deletion.Target.ShouldBeNull();

        // The reused page moves to B: A's confirmation is closed and cannot send for B.
        deletion.Bind(LeadA, "place-a");
        deletion.Open(LeadA, mayDelete: true).ShouldBeTrue();
        deletion.Invalidate();
        deletion.IsOpen.ShouldBeFalse();
        (await deletion.ConfirmAsync(LeadB, mayDelete: true)).ShouldBeNull();
        deletion.Bind(LeadB, "place-b");
        (await deletion.ConfirmAsync(LeadB, mayDelete: true)).ShouldBeNull();
        deletion.Open(LeadA, mayDelete: true).ShouldBeFalse();
        await leads.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());

        // Only a confirmation opened on B deletes B - and never A.
        deletion.Open(LeadB, mayDelete: true).ShouldBeTrue();
        deletion.Target.ShouldNotBeNull().Reference.ShouldBe("place-b");
        (await deletion.ConfirmAsync(LeadB, mayDelete: true)).ShouldBe("leads");
        await leads.Received(1).DeleteAsync(LeadB, Arg.Any<CancellationToken>());
        await leads.DidNotReceive().DeleteAsync(LeadA, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LeadDelete_ContextOrPermissionLoss_InvalidatesConfirmation()
    {
        var leads = Api(Success());
        var context = LeadDetailStateTests.ReadyIn(Acme);
        using var deletion = Shown(leads, context, LeadA);

        // A switch closes the confirmation; nothing of the old organization's lead can be confirmed.
        deletion.Open(LeadA, mayDelete: true).ShouldBeTrue();
        context.Observe(AuthStatus.Ready, AcmeNetherlands);
        deletion.IsOpen.ShouldBeFalse();
        deletion.Target.ShouldBeNull();
        (await deletion.ConfirmAsync(LeadA, mayDelete: true)).ShouldBeNull();
        deletion.Open(LeadA, mayDelete: true).ShouldBeFalse();

        // Lead Write lost while open closes it too.
        deletion.Bind(LeadA, "place-a");
        deletion.Open(LeadA, mayDelete: true).ShouldBeTrue();
        deletion.Revalidate(mayDelete: true);
        deletion.IsOpen.ShouldBeTrue();
        deletion.Revalidate(mayDelete: false);
        deletion.IsOpen.ShouldBeFalse();
        (await deletion.ConfirmAsync(LeadA, mayDelete: true)).ShouldBeNull();

        // Confirm checks the grant itself, before any notice of the change arrived.
        deletion.Open(LeadA, mayDelete: true).ShouldBeTrue();
        (await deletion.ConfirmAsync(LeadA, mayDelete: false)).ShouldBeNull();
        deletion.IsOpen.ShouldBeFalse();

        // Nor may a caller without the grant open it at all.
        deletion.Open(LeadA, mayDelete: false).ShouldBeFalse();

        // A sign-out closes it as well.
        deletion.Open(LeadA, mayDelete: true).ShouldBeTrue();
        context.Observe(AuthStatus.SignedOut, null);
        deletion.IsOpen.ShouldBeFalse();
        (await deletion.ConfirmAsync(LeadA, mayDelete: true)).ShouldBeNull();

        await leads.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LeadDelete_RepeatedConfirmOrReopen_DispatchesAtMostOnceWhilePending()
    {
        var answer = new TaskCompletionSource<Result>();
        var leads = Api(Pending(answer));
        using var deletion = Shown(leads, LeadDetailStateTests.ReadyIn(Acme), LeadA);
        deletion.Open(LeadA, mayDelete: true);

        // A second click or Enter while the first is pending sends nothing.
        var first = deletion.ConfirmAsync(LeadA, mayDelete: true);
        deletion.IsPending.ShouldBeTrue();
        (await deletion.ConfirmAsync(LeadA, mayDelete: true)).ShouldBeNull();

        // Close and reopen: Delete is not offered again, and nothing is sent.
        deletion.Close();
        deletion.CanOpen.ShouldBeFalse();
        deletion.Open(LeadA, mayDelete: true).ShouldBeFalse();
        (await deletion.ConfirmAsync(LeadA, mayDelete: true)).ShouldBeNull();

        await leads.Received(1).DeleteAsync(LeadA, Arg.Any<CancellationToken>());

        answer.SetResult(new Result());
        (await first).ShouldBe("leads");
        deletion.IsPending.ShouldBeFalse();
        await leads.Received(1).DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LeadDelete_CloseBeforeOrAfterDispatch_DistinguishesDismissalFromRollback()
    {
        var answer = new TaskCompletionSource<Result>();
        var leads = Api(Pending(answer));
        using var deletion = Shown(leads, LeadDetailStateTests.ReadyIn(Acme), LeadA);

        // Before the delete is sent, closing sends nothing and leaves Delete offered.
        deletion.Open(LeadA, mayDelete: true);
        deletion.Close();
        deletion.IsOpen.ShouldBeFalse();
        deletion.IsPending.ShouldBeFalse();
        deletion.Notice.ShouldBeNull();
        deletion.Problem.ShouldBeNull();
        deletion.CanOpen.ShouldBeTrue();
        await leads.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());

        // After it is sent, closing only hides the confirmation: the delete is still requested,
        // nothing says it was cancelled, and Delete stays disabled.
        deletion.Open(LeadA, mayDelete: true);
        var pending = deletion.ConfirmAsync(LeadA, mayDelete: true);
        deletion.Close();
        deletion.IsOpen.ShouldBeFalse();
        deletion.IsPending.ShouldBeTrue();
        deletion.Notice.ShouldBe(LeadMessages.DeletionRequested);
        deletion.Notice.ShouldNotContain("cancel", Case.Insensitive);
        deletion.Problem.ShouldBeNull();
        deletion.CanOpen.ShouldBeFalse();
        LeadMessages.CloseLabel.ShouldNotBe(LeadMessages.CancelLabel);

        // The dismissed delete still completes for this view.
        answer.SetResult(new Result());
        (await pending).ShouldBe("leads");
        deletion.Notice.ShouldBeNull();
        await leads.Received(1).DeleteAsync(LeadA, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LeadDelete_CurrentSuccessOrStaleSuccess_NavigatesOnlyCurrentView()
    {
        // The current view's success navigates to the list.
        using (var current = Shown(Api(Success()), LeadDetailStateTests.ReadyIn(Acme), LeadA))
        {
            current.Open(LeadA, mayDelete: true);
            (await current.ConfirmAsync(LeadA, mayDelete: true)).ShouldBe("leads");
            current.IsOpen.ShouldBeFalse();
        }

        // A success arriving after the page moved to B neither navigates nor touches B's view.
        var late = new TaskCompletionSource<Result>();
        using var moved = Shown(Api(Pending(late)), LeadDetailStateTests.ReadyIn(Acme), LeadA);
        moved.Open(LeadA, mayDelete: true);
        var pending = moved.ConfirmAsync(LeadA, mayDelete: true);
        moved.Invalidate();
        moved.Bind(LeadB, "place-b");
        late.SetResult(new Result());
        (await pending).ShouldBeNull();
        moved.IsOpen.ShouldBeFalse();
        moved.Problem.ShouldBeNull();
        moved.Notice.ShouldBeNull();
        moved.CanOpen.ShouldBeTrue();

        // Nor after a switch of organization.
        var afterSwitch = new TaskCompletionSource<Result>();
        var context = LeadDetailStateTests.ReadyIn(Acme);
        using var switched = Shown(Api(Pending(afterSwitch)), context, LeadA);
        switched.Open(LeadA, mayDelete: true);
        var switchedPending = switched.ConfirmAsync(LeadA, mayDelete: true);
        context.Observe(AuthStatus.Ready, AcmeNetherlands);
        afterSwitch.SetResult(new Result());
        (await switchedPending).ShouldBeNull();
        switched.Problem.ShouldBeNull();

        // Nor after the page left.
        var afterLeave = new TaskCompletionSource<Result>();
        var left = Shown(Api(Pending(afterLeave)), LeadDetailStateTests.ReadyIn(Acme), LeadA);
        left.Open(LeadA, mayDelete: true);
        var leftPending = left.ConfirmAsync(LeadA, mayDelete: true);
        left.Dispose();
        afterLeave.SetResult(new Result());
        (await leftPending).ShouldBeNull();
    }

    [Fact]
    public async Task LeadDelete_KnownFailure_PreservesDetailWithSafeError()
    {
        var leads = Api(
            Refusal(HttpStatusCode.Conflict, "The lead changed meanwhile."),
            Refusal(HttpStatusCode.Forbidden, "Forbidden: tenant c2000000."),
            Refusal(HttpStatusCode.NotFound, "Lead e1000000 not found."),
            Refusal(HttpStatusCode.Unauthorized, "Unauthorized."));
        using var deletion = Shown(leads, LeadDetailStateTests.ReadyIn(Acme), LeadA);

        // A conflict keeps the detail with the service's safe words, and Delete stays offered.
        deletion.Open(LeadA, mayDelete: true);
        (await deletion.ConfirmAsync(LeadA, mayDelete: true)).ShouldBeNull();
        deletion.IsOpen.ShouldBeFalse();
        deletion.Problem.ShouldBe(new LeadProblem("The lead changed meanwhile.", LeadRecovery.None));
        deletion.RequiresReload.ShouldBeFalse();
        deletion.CanOpen.ShouldBeTrue();

        // A forbidden or unknown lead is said to be unavailable - not deleted, and not the service's words.
        deletion.Open(LeadA, mayDelete: true);
        (await deletion.ConfirmAsync(LeadA, mayDelete: true)).ShouldBeNull();
        deletion.Problem.ShouldBe(new LeadProblem(LeadMessages.LeadUnavailable, LeadRecovery.RefreshPermissions));

        deletion.Open(LeadA, mayDelete: true);
        (await deletion.ConfirmAsync(LeadA, mayDelete: true)).ShouldBeNull();
        deletion.Problem.ShouldBe(new LeadProblem(LeadMessages.LeadUnavailable, LeadRecovery.None));

        // A 401 asks for the session again; nothing is resent.
        deletion.Open(LeadA, mayDelete: true);
        (await deletion.ConfirmAsync(LeadA, mayDelete: true)).ShouldBeNull();
        deletion.Problem.ShouldBe(new LeadProblem(LeadMessages.SessionEnded, LeadRecovery.RefreshSession));

        await leads.Received(4).DeleteAsync(LeadA, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LeadDelete_TransportUnknown_RequiresReloadBeforeFreshConfirmation()
    {
        var leads = Api(
            Lost(),
            Refusal(HttpStatusCode.BadGateway, "Bad gateway."),
            Success());
        using var deletion = Shown(leads, LeadDetailStateTests.ReadyIn(Acme), LeadA);

        // A lost answer is an unknown outcome, not a refusal: Delete is not offered again.
        deletion.Open(LeadA, mayDelete: true);
        (await deletion.ConfirmAsync(LeadA, mayDelete: true)).ShouldBeNull();
        deletion.Problem.ShouldBe(new LeadProblem(LeadMessages.ChangeOutcomeUnknown, LeadRecovery.Reload));
        deletion.RequiresReload.ShouldBeTrue();
        deletion.CanOpen.ShouldBeFalse();
        deletion.Open(LeadA, mayDelete: true).ShouldBeFalse();
        (await deletion.ConfirmAsync(LeadA, mayDelete: true)).ShouldBeNull();
        await leads.Received(1).DeleteAsync(LeadA, Arg.Any<CancellationToken>());

        // Only a fresh read of the lead, then a fresh confirmation, sends a new delete.
        deletion.Bind(LeadA, "place-a");
        deletion.RequiresReload.ShouldBeFalse();
        deletion.Problem.ShouldBeNull();
        deletion.Open(LeadA, mayDelete: true).ShouldBeTrue();
        (await deletion.ConfirmAsync(LeadA, mayDelete: true)).ShouldBeNull();
        deletion.RequiresReload.ShouldBeTrue();
        await leads.Received(2).DeleteAsync(LeadA, Arg.Any<CancellationToken>());

        deletion.Bind(LeadA, "place-a");
        deletion.Open(LeadA, mayDelete: true).ShouldBeTrue();
        (await deletion.ConfirmAsync(LeadA, mayDelete: true)).ShouldBe("leads");
        await leads.Received(3).DeleteAsync(LeadA, Arg.Any<CancellationToken>());
    }
}
