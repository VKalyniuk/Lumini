using System.Text.Json;
using Kmg.Lumini.LeadGen.Web.Auth;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Auth;

public class AccountSubmissionStateTests
{
    private const string Unavailable = "Unavailable.";

    [Fact]
    public async Task RunAsync_ReenteredBeforeCompletion_InvokesSubmissionOnce()
    {
        var state = new AccountSubmissionState();
        var pending = new TaskCompletionSource<string?>();
        var calls = 0;
        Task<string?> Submit()
        {
            calls++;
            return pending.Task;
        }

        var first = state.RunAsync(Submit, Unavailable);
        state.IsBusy.ShouldBeTrue();

        var second = await state.RunAsync(Submit, Unavailable);

        second.ShouldBeFalse();
        calls.ShouldBe(1);

        pending.SetResult(null);
        (await first).ShouldBeTrue();
        state.IsBusy.ShouldBeFalse();
    }

    public static TheoryData<Exception> TransportFailures() => new()
    {
        new HttpRequestException("The network is down."),
        new TaskCanceledException("The request timed out."),
        new JsonException("Not the JSON expected.")
    };

    [Theory]
    [MemberData(nameof(TransportFailures))]
    public async Task RunAsync_NetworkTimeoutOrJsonFailure_ReleasesBusyAndShowsGenericMessage(Exception failure)
    {
        var state = new AccountSubmissionState();

        var succeeded = await state.RunAsync(() => Task.FromException<string?>(failure), Unavailable);

        succeeded.ShouldBeFalse();
        state.IsBusy.ShouldBeFalse();
        state.Message.ShouldBe(Unavailable);
    }

    [Fact]
    public async Task RunAsync_ExplicitRetryAfterFailure_CanSubmitAgain()
    {
        var state = new AccountSubmissionState();
        var calls = 0;

        await state.RunAsync(() =>
        {
            calls++;
            throw new HttpRequestException("The network is down.");
        }, Unavailable);

        var retried = await state.RunAsync(() =>
        {
            calls++;
            return Task.FromResult<string?>(null);
        }, Unavailable);

        retried.ShouldBeTrue();
        calls.ShouldBe(2);
        state.Message.ShouldBeNull();
        state.IsBusy.ShouldBeFalse();
    }

    [Fact]
    public async Task RunAsync_UnexpectedException_ReleasesBusyAndPropagates()
    {
        var state = new AccountSubmissionState();
        var cleared = 0;

        await Should.ThrowAsync<InvalidOperationException>(() =>
            state.RunAsync(() => throw new InvalidOperationException("A defect."), Unavailable, () => cleared++));

        state.IsBusy.ShouldBeFalse();
        cleared.ShouldBe(1);
    }

    public static TheoryData<string> Outcomes() => ["success", "refusal", "failure"];

    [Theory]
    [MemberData(nameof(Outcomes))]
    public async Task RunAsync_SuccessRefusalOrFailure_CallsSecretCleanupOnce(string outcome)
    {
        var state = new AccountSubmissionState();
        var order = new List<string>();
        var cleared = 0;
        bool? busyAtCleanup = null;

        await state.RunAsync(
            () =>
            {
                order.Add("submit");
                return outcome switch
                {
                    "success" => Task.FromResult<string?>(null),
                    "refusal" => Task.FromResult<string?>("Refused."),
                    _ => Task.FromException<string?>(new HttpRequestException("The network is down."))
                };
            },
            Unavailable,
            () =>
            {
                order.Add("clear");
                cleared++;
                busyAtCleanup = state.IsBusy;
            });

        cleared.ShouldBe(1);
        order.ShouldBe(["submit", "clear"]);
        busyAtCleanup.ShouldBe(false);
    }

    [Fact]
    public async Task RunAsync_BusyReentry_DoesNotClearActiveSecrets()
    {
        var state = new AccountSubmissionState();
        var pending = new TaskCompletionSource<string?>();
        var cleared = 0;

        var first = state.RunAsync(() => pending.Task, Unavailable, () => cleared++);
        await state.RunAsync(() => Task.FromResult<string?>(null), Unavailable, () => cleared++);

        cleared.ShouldBe(0);

        pending.SetResult(null);
        await first;
        cleared.ShouldBe(1);
    }

    [Fact]
    public async Task RunAsync_SecretCleanupThrows_RemainsIdleAndPropagates()
    {
        var state = new AccountSubmissionState();
        var calls = 0;

        await Should.ThrowAsync<InvalidOperationException>(() =>
            state.RunAsync(
                () =>
                {
                    calls++;
                    return Task.FromResult<string?>(null);
                },
                Unavailable,
                () => throw new InvalidOperationException("Cleanup failed.")));

        calls.ShouldBe(1);
        state.IsBusy.ShouldBeFalse();
        (await state.RunAsync(() => Task.FromResult<string?>(null), Unavailable)).ShouldBeTrue();
    }
}
