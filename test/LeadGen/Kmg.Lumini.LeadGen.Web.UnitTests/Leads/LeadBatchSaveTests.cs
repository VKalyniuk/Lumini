using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;
using NSubstitute;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Leads;

public class LeadBatchSaveTests
{
    private static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");
    private static readonly Guid SearchId = Guid.Parse("d1000000-0000-0000-0000-000000000001");

    private static Guid LeadId(int rank) => Guid.Parse($"e1000000-0000-0000-0000-{rank:D12}");

    private static LeadState ReadyIn(Guid organizationId)
    {
        var state = new LeadState();
        state.Observe(AuthStatus.Ready, organizationId);
        return state;
    }

    private static LeadBatchRequest Request(params int[] ranks) => new(SearchId, Acme, ranks);

    private static Result<SaveLeadResultDto> Saved(int rank, SaveLeadOutcome outcome = SaveLeadOutcome.Added) =>
        Result<SaveLeadResultDto>.Success(new SaveLeadResultDto(LeadId(rank), outcome));

    private static Result<SaveLeadResultDto> Refused(HttpStatusCode status, string message) =>
        Result<SaveLeadResultDto>.Failure(message, status);

    /// <summary>An API whose save of each rank answers with <paramref name="answer"/>, recording the commands sent.</summary>
    private static ILeadApi Api(List<SaveLeadCommand> sent, Func<SaveLeadCommand, Task<Result<SaveLeadResultDto>>> answer)
    {
        var api = Substitute.For<ILeadApi>();
        api.SaveAsync(Arg.Any<SaveLeadCommand>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var command = call.Arg<SaveLeadCommand>();
                sent.Add(command);
                return answer(command);
            });
        return api;
    }

    [Fact]
    public async Task LeadBatchSave_ConfirmedSelection_DispatchesOneIndependentSaveAtATime()
    {
        var sent = new List<SaveLeadCommand>();
        var pending = new Dictionary<int, TaskCompletionSource<Result<SaveLeadResultDto>>>();
        using var dispatched = new SemaphoreSlim(0);
        var api = Api(sent, command =>
        {
            var answer = new TaskCompletionSource<Result<SaveLeadResultDto>>(TaskCreationOptions.RunContinuationsAsynchronously);
            pending[command.Rank] = answer;
            dispatched.Release();
            return answer.Task;
        });
        var batch = new LeadBatchSave(api, ReadyIn(Acme));

        var running = batch.RunAsync(Request(3, 1, 2));

        // Only the lowest rank is in flight, and a repeated activation starts nothing more.
        await NextDispatch(dispatched);
        batch.IsRunning.ShouldBeTrue();
        sent.Select(command => command.Rank).ShouldBe([1]);
        (await batch.RunAsync(Request(1, 2, 3))).ShouldBeNull();
        sent.Count.ShouldBe(1);

        // Each answer releases the next rank, never two at once.
        pending[1].SetResult(Saved(1));
        await NextDispatch(dispatched);
        sent.Select(command => command.Rank).ShouldBe([1, 2]);
        pending[2].SetResult(Saved(2));
        await NextDispatch(dispatched);
        pending[3].SetResult(Saved(3));
        var result = (await running).ShouldNotBeNull();

        // One single-item save per reference, from the stored search, into the active organization.
        sent.Select(command => command.Rank).ShouldBe([1, 2, 3]);
        sent.ShouldAllBe(command => command.SourceSearchId == SearchId && command.OrganizationId == null);
        result.Items.Select(item => item.Rank).ShouldBe([1, 2, 3]);
        result.Stop.ShouldBe(LeadBatchStop.None);
        batch.IsRunning.ShouldBeFalse();
    }

    [Fact]
    public async Task LeadBatchSave_MixedOutcomes_KeepsSuccessesAndCorrectSummary()
    {
        var sent = new List<SaveLeadCommand>();
        var api = Api(sent, command => Task.FromResult(command.Rank switch
        {
            1 => Saved(1),
            2 => Saved(2, SaveLeadOutcome.AlreadySaved),
            3 => Refused(HttpStatusCode.Conflict, "The result was removed from the search."),

            // A refusal the transport carried as a success is still a refusal.
            4 => new Result<SaveLeadResultDto> { IsSuccess = false, StatusCode = HttpStatusCode.BadRequest },
            _ => Saved(command.Rank)
        }));
        var batch = new LeadBatchSave(api, ReadyIn(Acme));
        var changes = 0;
        batch.Changed += () => changes++;

        var result = (await batch.RunAsync(Request(1, 2, 3, 4, 5))).ShouldNotBeNull();

        // A refused reference does not stop the others, and the committed saves are kept.
        sent.Count.ShouldBe(5);
        result.Stop.ShouldBe(LeadBatchStop.None);
        result.Items.ShouldBe(
        [
            new LeadBatchItem(1, LeadBatchItemOutcome.Added, LeadId(1), null),
            new LeadBatchItem(2, LeadBatchItemOutcome.AlreadySaved, LeadId(2), null),
            new LeadBatchItem(3, LeadBatchItemOutcome.Failed, null, new LeadProblem("The result was removed from the search.", LeadRecovery.None)),
            new LeadBatchItem(4, LeadBatchItemOutcome.Failed, null, new LeadProblem(LeadMessages.ChangeInvalid, LeadRecovery.None)),
            new LeadBatchItem(5, LeadBatchItemOutcome.Added, LeadId(5), null)
        ]);
        result.Summary.ShouldBe(new LeadBatchSummary(Added: 2, AlreadySaved: 1, Failed: 2, Unknown: 0, NotAttempted: 0));
        batch.Items.ShouldBe(result.Items);
        changes.ShouldBe(5);
    }

    [Fact]
    public async Task LeadBatchSave_ContextOrPermissionLost_StopsAndMarksRemainingNotAttempted()
    {
        // A 403 on the second reference: the grants are refreshed and nothing more is sent.
        var sent = new List<SaveLeadCommand>();
        var forbidden = new LeadBatchSave(
            Api(sent, command => Task.FromResult(command.Rank == 2 ? Refused(HttpStatusCode.Forbidden, "Forbidden.") : Saved(command.Rank))),
            ReadyIn(Acme));
        var lost = (await forbidden.RunAsync(Request(1, 2, 3, 4))).ShouldNotBeNull();
        sent.Select(command => command.Rank).ShouldBe([1, 2]);
        lost.Stop.ShouldBe(LeadBatchStop.PermissionLost);
        lost.Items.Select(item => item.Outcome).ShouldBe(
            [LeadBatchItemOutcome.Added, LeadBatchItemOutcome.Failed, LeadBatchItemOutcome.NotAttempted, LeadBatchItemOutcome.NotAttempted]);
        lost.Items[1].Problem.ShouldBe(new LeadProblem(LeadMessages.ChangeForbidden, LeadRecovery.RefreshPermissions));
        lost.Summary.ShouldBe(new LeadBatchSummary(Added: 1, AlreadySaved: 0, Failed: 1, Unknown: 0, NotAttempted: 2));

        // A 401: the session is asked for again, and nothing more is sent.
        sent.Clear();
        var ended = await new LeadBatchSave(
            Api(sent, _ => Task.FromResult(Refused(HttpStatusCode.Unauthorized, "Unauthorized."))),
            ReadyIn(Acme)).RunAsync(Request(1, 2));
        sent.Count.ShouldBe(1);
        ended.ShouldNotBeNull().Stop.ShouldBe(LeadBatchStop.SessionEnded);
        ended.Items[1].Outcome.ShouldBe(LeadBatchItemOutcome.NotAttempted);

        // A switch while the first save is in flight: its late answer is not the new context's,
        // and nothing more is sent.
        sent.Clear();
        var state = ReadyIn(Acme);
        var answer = new TaskCompletionSource<Result<SaveLeadResultDto>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var switched = new LeadBatchSave(Api(sent, _ => answer.Task), state);
        var running = switched.RunAsync(Request(1, 2, 3));
        state.Observe(AuthStatus.Ready, AcmeNetherlands);
        answer.SetResult(Saved(1));
        var late = (await running).ShouldNotBeNull();
        sent.Count.ShouldBe(1);
        late.Stop.ShouldBe(LeadBatchStop.ContextChanged);
        late.Items.Skip(1).ShouldAllBe(item => item.Outcome == LeadBatchItemOutcome.NotAttempted);
        state.IsCurrent(late.Ticket).ShouldBeFalse();

        // A batch confirmed for another organization than the current one sends nothing.
        sent.Clear();
        var foreign = await new LeadBatchSave(Api(sent, command => Task.FromResult(Saved(command.Rank))), ReadyIn(AcmeNetherlands))
            .RunAsync(Request(1, 2));
        sent.ShouldBeEmpty();
        foreign.ShouldNotBeNull().Stop.ShouldBe(LeadBatchStop.ContextChanged);
        foreign.Summary.NotAttempted.ShouldBe(2);

        // A page left between saves sends nothing more.
        sent.Clear();
        using var leaving = new CancellationTokenSource();
        var left = await new LeadBatchSave(
            Api(sent, command =>
            {
                leaving.Cancel();
                return Task.FromResult(Saved(command.Rank));
            }),
            ReadyIn(Acme)).RunAsync(Request(1, 2, 3), leaving.Token);
        sent.Count.ShouldBe(1);
        left.ShouldNotBeNull().Stop.ShouldBe(LeadBatchStop.Cancelled);
        left.Summary.ShouldBe(new LeadBatchSummary(Added: 1, AlreadySaved: 0, Failed: 0, Unknown: 0, NotAttempted: 2));
    }

    [Fact]
    public async Task LeadBatchSave_TransportUnknown_DoesNotReplayOrClaimRollback()
    {
        var unknown = new LeadProblem(LeadMessages.ChangeOutcomeUnknown, LeadRecovery.Reload);

        // No answer at all: the save may have been made. It is not sent again, it is not said
        // to have failed, and the references after it are not sent.
        var sent = new List<SaveLeadCommand>();
        var lostAnswer = new LeadBatchSave(
            Api(sent, command => command.Rank == 2
                ? Task.FromException<Result<SaveLeadResultDto>>(new HttpRequestException("The connection was reset."))
                : Task.FromResult(Saved(command.Rank))),
            ReadyIn(Acme));
        var result = (await lostAnswer.RunAsync(Request(1, 2, 3))).ShouldNotBeNull();
        sent.Select(command => command.Rank).ShouldBe([1, 2]);
        result.Stop.ShouldBe(LeadBatchStop.OutcomeUnknown);
        result.Items.ShouldBe(
        [
            new LeadBatchItem(1, LeadBatchItemOutcome.Added, LeadId(1), null),
            new LeadBatchItem(2, LeadBatchItemOutcome.Unknown, null, unknown),
            new LeadBatchItem(3, LeadBatchItemOutcome.NotAttempted, null, null)
        ]);
        result.Summary.ShouldBe(new LeadBatchSummary(Added: 1, AlreadySaved: 0, Failed: 0, Unknown: 1, NotAttempted: 1));

        // A fault in the envelope is no proof of a rollback either.
        sent.Clear();
        var fault = await new LeadBatchSave(
            Api(sent, _ => Task.FromResult(Refused(HttpStatusCode.GatewayTimeout, "Timed out."))),
            ReadyIn(Acme)).RunAsync(Request(1, 2));
        sent.Count.ShouldBe(1);
        fault.ShouldNotBeNull().Items[0].ShouldBe(new LeadBatchItem(1, LeadBatchItemOutcome.Unknown, null, unknown));
        fault.Stop.ShouldBe(LeadBatchStop.OutcomeUnknown);

        // A page left while a save is in flight: that save's outcome is unknown, never failed.
        sent.Clear();
        using var leaving = new CancellationTokenSource();
        var cancelled = await new LeadBatchSave(
            Api(sent, _ =>
            {
                leaving.Cancel();
                return Task.FromCanceled<Result<SaveLeadResultDto>>(leaving.Token);
            }),
            ReadyIn(Acme)).RunAsync(Request(1, 2), leaving.Token);
        sent.Count.ShouldBe(1);
        cancelled.ShouldNotBeNull().Items[0].ShouldBe(new LeadBatchItem(1, LeadBatchItemOutcome.Unknown, null, unknown));
        cancelled.Stop.ShouldBe(LeadBatchStop.Cancelled);

        // Running the same references again is an explicit later save: a duplicate answers as
        // already saved, which reconciles the unknown one.
        sent.Clear();
        var again = await new LeadBatchSave(
            Api(sent, command => Task.FromResult(Saved(command.Rank, SaveLeadOutcome.AlreadySaved))),
            ReadyIn(Acme)).RunAsync(Request(2));
        again.ShouldNotBeNull().Items.ShouldHaveSingleItem().Outcome.ShouldBe(LeadBatchItemOutcome.AlreadySaved);
        sent.Count.ShouldBe(1);
    }

    /// <summary>Waits for the next save to be sent; the timeout only guards a hung test.</summary>
    private static async Task NextDispatch(SemaphoreSlim dispatched) =>
        (await dispatched.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).ShouldBeTrue();
}
