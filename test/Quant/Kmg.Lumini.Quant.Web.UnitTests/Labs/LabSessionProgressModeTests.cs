using System.Buffers.Binary;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// A lab session whose values may have no progress (spec Q-032, rules 6-12 and 7a), on ModeSession:
// HasProgress, the pinned playback and its re-pin, ProgressAfterChange on every values change, the
// size and work agreements, Try this, the canonical query and the ENG-04 failure. A state without
// progress runs 50 work items; sizes stay small (08).
public class LabSessionProgressModeTests
{
    private const string BaseUri = "https://quant.example/";

    private const string None = "mode=none";
    private const string Size20At5 = "mode=size&n=20&t=5";

    private const int Work = ModeParameters.NoProgressWork;

    // Small caps, so a 50-item fill takes several frames: a preview of 10 items, a hold of 20, a refill of 40.
    private static FillPolicy SmallPolicy() => new(10, 20, 40);

    // Caps that fill any test run in one frame.
    private static FillPolicy WidePolicy() => new(1_000, 1_000, 1_000);

    private static Seed FakeSeed(uint value) =>
        Seed.New(bytes => BinaryPrimitives.WriteUInt32LittleEndian(bytes, value));

    // A live session: one frame with a complete result.
    private static ModeSession Live(string query, ModeComputation? computation = null)
    {
        var session = ModeSession.Open(query, computation);
        session.Refresh(WidePolicy(), 0).View.ShouldBe(FillView.Final);
        return session;
    }

    private static void ShouldBePinnedAt(ModeSession session, int max)
    {
        session.HasProgress.ShouldBeFalse();
        session.Playback.Max.ShouldBe(max);
        session.Playback.Progress.ShouldBe(max);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Playback.FailureReason.ShouldBeNull();
    }

    private static bool HasT(string query) =>
        query.Split('&').Any(pair => pair.StartsWith("t=", StringComparison.Ordinal));

    // A live session whose last frame failed, at the current inputs.
    private static ModeSession Failed(string query)
    {
        var computation = new ModeComputation();
        var session = Live(query, computation);
        computation.ThrowOnFill = true;
        session.ApplySeed(FakeSeed(7));
        session.Refresh(WidePolicy(), 16).Failed.ShouldBeTrue();
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        computation.ThrowOnFill = false;
        return session;
    }

    [Fact]
    public void HasProgress_FollowsProgressMaxOf()
    {
        var session = ModeSession.Open(None);
        session.HasProgress.ShouldBeFalse();

        void ShouldFollow(bool expected)
        {
            session.HasProgress.ShouldBe(expected);
            session.HasProgress.ShouldBe(ModeLab.Definition.ProgressMaxOf(session.Values) is not null);
        }

        session.ApplyParameter(ModeLab.ModeId, ModeLab.Size);
        ShouldFollow(true);
        session.ApplyParameter(ModeLab.ModeId, ModeLab.Bound);
        ShouldFollow(true);
        session.ApplyParameter(ModeLab.XId, 0);
        ShouldFollow(false);
        session.ApplyParameter(ModeLab.ModeId, ModeLab.None);
        ShouldFollow(false);
    }

    [Fact]
    public void Open_NoProgress_PinsPlaybackAtWorkMax()
    {
        var session = ModeSession.Open(None);

        ShouldBePinnedAt(session, Work);
        session.Computation.Max.ShouldBe(Work);
        session.HasResult.ShouldBeTrue();
        session.Shown!.Snapshot.Progress.ShouldBe(Work);
        session.Shown.Snapshot.IsProvisional.ShouldBeFalse();
    }

    [Theory]
    [InlineData("t=5")]
    [InlineData("t=abc")]
    [InlineData("t=-1")]
    public void Open_NoProgressLinkWithT_IgnoresTWithoutNotice(string pair)
    {
        var session = ModeSession.Open(None + "&" + pair);

        session.Notices.ShouldBeEmpty();
        ShouldBePinnedAt(session, Work);
    }

    [Fact]
    public void CanonicalQuery_NoProgress_HasNoT()
    {
        var session = ModeSession.Open(None);

        HasT(session.CanonicalQuery).ShouldBeFalse();
        session.CanonicalQuery.ShouldBe(LabLink.Format(ModeLab.Definition, session.Values, session.Seed, 0));
        session.ShareUrl(BaseUri).ShouldBe(BaseUri + ModeSession.RelativePath + "?" + session.CanonicalQuery);

        // The flat bound state (x = 0) has no progress either; with progress t is written.
        session.ApplyParameter(ModeLab.ModeId, ModeLab.Bound);
        session.Playback.Seek(5);
        HasT(session.CanonicalQuery).ShouldBeTrue();
        session.ApplyParameter(ModeLab.XId, 0);
        HasT(session.CanonicalQuery).ShouldBeFalse();
    }

    [Fact]
    public void Advance_NoProgress_AddsNothing()
    {
        var session = Live(None);

        session.Advance(0).ShouldBe(0);
        session.Advance(1_000).ShouldBe(0);
        session.Advance(2_000).ShouldBe(0);

        ShouldBePinnedAt(session, Work);
    }

    [Fact]
    public void Refresh_NoProgress_FillsToWorkMaxAndShowsFinal()
    {
        var computation = new ModeComputation();
        var session = Live(None, computation);
        session.ApplySeed(FakeSeed(3));

        var fill = session.Refresh(WidePolicy(), 16);

        fill.View.ShouldBe(FillView.Final);
        fill.IsComplete.ShouldBeTrue();
        fill.ShownChanged.ShouldBeTrue();
        computation.Ready.ShouldBe(Work);
        session.Shown!.Snapshot.ShouldBe(new ModeSnapshot(Work, Work, false));
        ShouldBePinnedAt(session, Work);
    }

    [Fact]
    public void Refresh_NoProgressContinuousMove_ShowsProvisionalWhileFilling()
    {
        var computation = new ModeComputation();
        var session = Live(None, computation);
        var policy = SmallPolicy();

        session.ApplyParameter(ModeLab.XId, 2, drag: true);
        session.IsContinuousMove.ShouldBeTrue();

        var first = session.Refresh(policy, 16);
        first.View.ShouldBe(FillView.Provisional);
        session.Shown!.Snapshot.ShouldBe(new ModeSnapshot(Work, 10, true));
        session.Shown.Parameters.X.ShouldBe(2);

        // The provisional prefix is drawn: nothing more fills until the release.
        session.Refresh(policy, 32).View.ShouldBe(FillView.Provisional);
        computation.Ready.ShouldBe(10);

        session.DragEnd();
        double timestampMs = 32;
        LabFrameFill fill;
        do
        {
            timestampMs += 16;
            fill = session.Refresh(policy, timestampMs);
        }
        while (fill.View != FillView.Final && timestampMs < 1_000);

        fill.View.ShouldBe(FillView.Final);
        session.Shown!.Snapshot.ShouldBe(new ModeSnapshot(Work, Work, false));
        ShouldBePinnedAt(session, Work);
    }

    [Fact]
    public void Refresh_NoProgressDiscreteChange_HoldsUntilComplete()
    {
        var computation = new ModeComputation();
        var session = Live(None, computation);
        var before = session.Shown;
        var policy = SmallPolicy();
        computation.FillRequests.Clear();

        session.ApplyParameter(ModeLab.XId, 2);

        session.Refresh(policy, 16).View.ShouldBe(FillView.Hold);
        session.Shown.ShouldBeSameAs(before);
        session.Refresh(policy, 32).View.ShouldBe(FillView.Hold);
        session.Shown.ShouldBeSameAs(before);
        session.Refresh(policy, 48).View.ShouldBe(FillView.Final);

        computation.FillRequests.ShouldBe([(Work, 20), (Work, 20), (Work, 10)]);
        session.Shown!.Parameters.X.ShouldBe(2);
        session.Shown.Snapshot.Progress.ShouldBe(Work);
    }

    [Fact]
    public void Change_NoProgressSizeChange_StaysPinnedAtNewMax()
    {
        var computation = new ModeComputation();
        var session = Live(None, computation);

        // The next no-progress state runs 30 work items: the size and the run agree on it.
        session.SizeOverride = parameters => parameters.Bound ?? 30;
        computation.MaxOverride = 30;

        session.ApplyParameter(ModeLab.XId, 2);

        ShouldBePinnedAt(session, 30);
        session.Refresh(WidePolicy(), 16).View.ShouldBe(FillView.Final);
        session.Shown!.Snapshot.Progress.ShouldBe(30);
        ShouldBePinnedAt(session, 30);
    }

    [Theory]
    [InlineData(null, 0, PlaybackState.Ready)]
    [InlineData(7, 7, PlaybackState.Paused)]
    [InlineData(99, 10, PlaybackState.Completed)]
    public void Change_EnteringProgress_SeeksToHookValueClamped(int? hook, int expected, PlaybackState state)
    {
        var session = ModeSession.Open(None);
        if (hook is { } value)
        {
            session.Hook = (_, _, _) => value;
        }

        session.ApplyParameter(ModeLab.ModeId, ModeLab.Size);

        session.HasProgress.ShouldBeTrue();
        session.Playback.Max.ShouldBe(10);
        session.Playback.Progress.ShouldBe(expected);
        session.Playback.State.ShouldBe(state);
    }

    [Fact]
    public void Change_ProgressToProgress_HookReturnsOther_Seeks()
    {
        var session = ModeSession.Open(Size20At5);
        session.Hook = (_, _, _) => 12;

        session.ApplyParameter(ModeLab.SizeId, 30);

        session.Playback.Max.ShouldBe(30);
        session.Playback.Progress.ShouldBe(12);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
    }

    [Fact]
    public void Change_LeavingProgress_HookSeesProgressBefore()
    {
        var session = ModeSession.Open(Size20At5);
        var from = session.Values;

        session.ApplyParameter(ModeLab.ModeId, ModeLab.None);

        session.HookCalls.Count.ShouldBe(1);
        session.HookCalls[0].From.ShouldBe(from);
        session.HookCalls[0].To.ShouldBe(session.Values);
        session.HookCalls[0].Progress.ShouldBe(5);
    }

    [Fact]
    public void Change_LeavingProgress_PinsAtWorkMax()
    {
        var session = ModeSession.Open(Size20At5);
        session.Hook = (_, _, _) => 3;

        session.ApplyParameter(ModeLab.ModeId, ModeLab.None);

        ShouldBePinnedAt(session, Work);
        HasT(session.CanonicalQuery).ShouldBeFalse();
    }

    [Fact]
    public void Change_ProgressToProgress_BaseHook_ClampsAsToday()
    {
        var session = ModeSession.Open("mode=size&n=20&t=15");

        session.ApplyParameter(ModeLab.SizeId, 10);
        session.Playback.Progress.ShouldBe(10);
        session.Playback.State.ShouldBe(PlaybackState.Completed);

        session.ApplyParameter(ModeLab.SizeId, 30);
        session.Playback.Max.ShouldBe(30);
        session.Playback.Progress.ShouldBe(10);
        session.Playback.State.ShouldBe(PlaybackState.Paused);

        session.HookCalls.Select(call => call.Progress).ShouldBe([15, 10]);
    }

    [Fact]
    public void TryThis_NoProgress_IgnoresProgressDirective()
    {
        // A definition whose Try this ends a no-progress state: the invariant forbids it (C4), the
        // session ignores it either way.
        var definition = ModeLab.Definition with
        {
            TryThis =
            [
                .. ModeLab.Definition.TryThis,
                new TryThis("try-none-end", new Dictionary<string, double> { [ModeLab.ModeId] = ModeLab.None }, ProgressDirective.End),
            ],
        };

        foreach (var id in new[] { "try-none", "try-none-end", "try-flat" })
        {
            var session = ModeSession.Open(Size20At5, definition: definition);

            session.ApplyTryThis(id).Applied.ShouldBeTrue();

            ShouldBePinnedAt(session, Work);
            HasT(session.CanonicalQuery).ShouldBeFalse();
        }
    }

    [Fact]
    public void TryThis_EnteringProgressWithEnd_RunsToEnd()
    {
        var session = ModeSession.Open(None);

        session.ApplyTryThis("try-size");

        session.HasProgress.ShouldBeTrue();
        session.Playback.Max.ShouldBe(20);
        session.Playback.Progress.ShouldBe(20);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void SizeOf_DisagreesWithProgressMaxOf_Throws()
    {
        Should.Throw<InvalidOperationException>(
            () => ModeSession.Open(Size20At5, sizeOverride: parameters => parameters.Work + 1));

        var session = ModeSession.Open(None);
        session.SizeOverride = parameters => parameters.Bound is { } bound ? bound + 1 : parameters.Work;

        Should.Throw<InvalidOperationException>(() => session.ApplyParameter(ModeLab.ModeId, ModeLab.Size));
    }

    [Fact]
    public void SizeOf_DisagreesWithProgressMaxOf_LeavesSessionUnchanged()
    {
        var session = Live(None);
        var values = session.Values;
        var parameters = session.Parameters;
        var playback = session.Playback;
        var query = session.CanonicalQuery;
        var shown = session.Shown;
        session.SizeOverride = p => p.Bound is { } bound ? bound + 1 : p.Work;

        Should.Throw<InvalidOperationException>(() => session.ApplyParameter(ModeLab.ModeId, ModeLab.Size));
        Should.Throw<InvalidOperationException>(() => session.Reopen("mode=size&n=30"));

        session.Values.ShouldBe(values);
        session.Parameters.ShouldBe(parameters);
        session.Playback.ShouldBeSameAs(playback);
        ShouldBePinnedAt(session, Work);
        session.CanonicalQuery.ShouldBe(query);
        session.HookCalls.ShouldBeEmpty();
        session.Refresh(WidePolicy(), 16).View.ShouldBe(FillView.Final);
        session.Shown.ShouldBeSameAs(shown);
    }

    [Fact]
    public void Failure_NoProgress_KeepsLastResultAndPinnedProgress()
    {
        var computation = new ModeComputation();
        var session = Live(None, computation);
        var before = session.Shown;
        computation.ThrowOnFill = true;
        session.ApplyParameter(ModeLab.XId, 2);

        var fill = session.Refresh(WidePolicy(), 16);

        fill.Failed.ShouldBeTrue();
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(ModeSession.ComputationErrorReason);
        session.Playback.Progress.ShouldBe(Work);
        session.Playback.Max.ShouldBe(Work);
        session.IsPartial.ShouldBeTrue();
        session.Shown.ShouldBeSameAs(before);
        session.LastError.ShouldBeOfType<InvalidOperationException>();

        // Not retried for the same inputs, and the failed state is not re-pinned.
        var requests = computation.FillRequests.Count;
        session.Refresh(WidePolicy(), 32).Failed.ShouldBeTrue();
        computation.FillRequests.Count.ShouldBe(requests);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        HasT(session.CanonicalQuery).ShouldBeFalse();

        // A values change pins again, which leaves Failed.
        computation.ThrowOnFill = false;
        session.ApplyParameter(ModeLab.XId, 2.5);
        ShouldBePinnedAt(session, Work);
        session.Refresh(WidePolicy(), 48).View.ShouldBe(FillView.Final);
        session.IsPartial.ShouldBeFalse();
    }

    [Fact]
    public void IsFailedWithoutResult_FailBeforeFirstComplete_IsTrue()
    {
        // Above the level: no fill before live, so the first live frame is the first computation.
        var computation = new ModeComputation { ThrowOnFill = true };
        var session = ModeSession.Open(None, computation, level: Work - 1);

        session.Refresh(WidePolicy(), 0).Failed.ShouldBeTrue();

        session.IsFailedWithoutResult.ShouldBeTrue();
        session.IsPartial.ShouldBeFalse();
    }

    [Fact]
    public void IsFailedWithoutResult_FailAfterComplete_IsFalse()
    {
        var session = Failed(None);

        session.IsFailedWithoutResult.ShouldBeFalse();
        session.IsPartial.ShouldBeTrue();
    }

    [Fact]
    public void IsFailedWithoutResult_LaterSuccess_IsFalse()
    {
        // Above the level: no fill before live, so the first live frame is the first computation.
        var computation = new ModeComputation { ThrowOnFill = true };
        var session = ModeSession.Open(None, computation, level: Work - 1);
        session.Refresh(WidePolicy(), 0).Failed.ShouldBeTrue();
        computation.ThrowOnFill = false;

        session.ApplyParameter(ModeLab.XId, 2.5);
        session.Refresh(WidePolicy(), 16).View.ShouldBe(FillView.Final);

        session.IsFailedWithoutResult.ShouldBeFalse();
        session.IsPartial.ShouldBeFalse();
    }

    [Fact]
    public void Change_NoProgressToNoProgress_HookGetsNullProgress()
    {
        var session = ModeSession.Open(None);

        session.ApplyParameter(ModeLab.XId, 2);
        session.ApplyParameter(ModeLab.ModeId, ModeLab.Bound);
        session.ApplyParameter(ModeLab.XId, 0);
        session.ApplyParameter(ModeLab.ModeId, ModeLab.None);

        session.HookCalls.Select(call => call.Progress).ShouldBe([null, null, 0, null]);
    }

    [Fact]
    public void Reopen_NoProgress_KeepsSpeedAndPins()
    {
        var session = ModeSession.Open(Size20At5);
        var before = session.Playback;
        session.Playback.Speed = 4;

        session.Reopen(None + "&t=7").ShouldBeTrue();

        session.Playback.ShouldNotBeSameAs(before);
        session.Playback.Speed.ShouldBe(4);
        ShouldBePinnedAt(session, Work);
        session.Notices.ShouldBeEmpty();
    }

    [Fact]
    public void Change_LeavingProgressWhileFailed_PinsAndClearsFailed()
    {
        var session = Failed(Size20At5);

        session.ApplyParameter(ModeLab.ModeId, ModeLab.None);

        ShouldBePinnedAt(session, Work);
        session.IsPartial.ShouldBeFalse();
    }

    [Fact]
    public void Change_EnteringProgressWhileFailed_SeeksAndClearsFailed()
    {
        var session = Failed(None);

        session.ApplyParameter(ModeLab.ModeId, ModeLab.Size);

        session.Playback.State.ShouldBe(PlaybackState.Ready);
        session.Playback.Progress.ShouldBe(0);
        session.Playback.Max.ShouldBe(10);
        session.Playback.FailureReason.ShouldBeNull();
    }

    [Fact]
    public void Change_ProgressToProgressWhileFailed_BaseHook_StaysFailed()
    {
        var session = Failed(Size20At5);

        session.ApplyParameter(ModeLab.SizeId, 30);

        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.Progress.ShouldBe(5);
        session.Playback.Max.ShouldBe(30);
    }

    [Fact]
    public void Advance_NoProgressAfterRestartAndPlay_RepinsAtWorkMax()
    {
        var session = Live(None);
        session.Playback.Restart();
        session.Playback.Play().ShouldBeTrue();

        session.Advance(16).ShouldBe(0);

        ShouldBePinnedAt(session, Work);
    }

    [Fact]
    public void Refresh_NoProgressAfterSeek_RepinsBeforeKey()
    {
        var computation = new ModeComputation();
        var session = Live(None, computation);
        var shown = session.Shown;
        var requests = computation.FillRequests.Count;

        session.Playback.Seek(10);
        var fill = session.Refresh(WidePolicy(), 16);

        fill.View.ShouldBe(FillView.Final);
        fill.ShownChanged.ShouldBeFalse();
        session.Shown.ShouldBeSameAs(shown);
        ShouldBePinnedAt(session, Work);
        computation.FillRequests.Count.ShouldBe(requests);

        // The synchronous step re-pins too.
        session.Playback.Seek(3);
        session.Refresh().ShouldBeFalse();
        ShouldBePinnedAt(session, Work);
    }

    [Fact]
    public void PreviewCard_NoProgress_StopsAfterOneFrame()
    {
        var session = ModeSession.Open(None);
        var preview = new PreviewPolicy(PreviewMode.Card, session.Playback);
        const StageEnvironment environment = StageEnvironment.CanHover | StageEnvironment.HalfVisible;
        preview.Frame(0, environment).KeepRunning.ShouldBeFalse();

        preview.Hover(true);
        var playing = preview.Frame(16, environment);
        playing.KeepRunning.ShouldBeTrue();
        session.Advance(16).ShouldBe(0);
        session.Refresh(WidePolicy(), 16).View.ShouldBe(FillView.Final);

        var next = preview.Frame(32, environment);

        next.KeepRunning.ShouldBeFalse();
        next.NeedsSlot.ShouldBeFalse();
        ShouldBePinnedAt(session, Work);
    }

    [Fact]
    public void Refresh_NoProgress_ComputationMaxDisagreesWithSize_Throws()
    {
        var live = new ModeComputation();
        var session = Live(None, live);
        live.MaxOverride = Work - 1;
        session.ApplyParameter(ModeLab.XId, 2);

        var frame = Should.Throw<InvalidOperationException>(() => session.Refresh(WidePolicy(), 16));
        frame.Message.ShouldContain("MODE");
        frame.Message.ShouldContain("49");
        frame.Message.ShouldContain("50");

        var synchronous = new ModeComputation();
        var notLive = ModeSession.Open(None, synchronous);
        synchronous.MaxOverride = Work - 1;
        notLive.ApplyParameter(ModeLab.XId, 2);

        Should.Throw<InvalidOperationException>(() => notLive.Refresh());
    }

    [Fact]
    public void Refresh_NoProgress_ComputationMaxDisagreesWithSize_DoesNotFail()
    {
        var computation = new ModeComputation();
        var session = Live(None, computation);
        computation.MaxOverride = Work + 1;
        session.ApplyParameter(ModeLab.XId, 2);

        Should.Throw<InvalidOperationException>(() => session.Refresh(WidePolicy(), 16));
        Should.Throw<InvalidOperationException>(() => session.Refresh());

        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Playback.FailureReason.ShouldBeNull();
        session.LastError.ShouldBeNull();
        session.IsPartial.ShouldBeFalse();
    }

    [Theory]
    [InlineData(None)]
    [InlineData(Size20At5)]
    public void Refresh_RetargetThrows_StillFailsAsToday(string query)
    {
        var computation = new ModeComputation();
        var session = Live(query, computation);
        var shown = session.Shown;
        computation.ThrowOnRetarget = true;
        session.ApplyParameter(ModeLab.XId, 2);

        var fill = session.Refresh(WidePolicy(), 16);

        fill.Failed.ShouldBeTrue();
        fill.View.ShouldBe(FillView.Hold);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.LastError!.Message.ShouldBe("Simulated retarget failure.");
        session.Shown.ShouldBeSameAs(shown);

        var synchronous = new ModeComputation();
        var notLive = ModeSession.Open(query, synchronous);
        synchronous.ThrowOnRetarget = true;
        notLive.ApplyParameter(ModeLab.XId, 2);

        notLive.Refresh().ShouldBeFalse();
        notLive.Playback.State.ShouldBe(PlaybackState.Failed);
        notLive.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void SizeOf_EqualsComputationMaxAfterRetarget()
    {
        var definition = ModeLab.Definition;
        var defaults = definition.Defaults();
        var states = new List<ParameterValues> { defaults };
        states.AddRange(definition.Presets.Select(p => p.ApplyTo(defaults)));
        states.AddRange(definition.TryThis.Select(t => t.ApplyTo(defaults)));
        var session = ModeSession.Open(None);
        var computation = new ModeComputation();

        foreach (var state in states)
        {
            var parameters = ModeParameters.From(state);
            foreach (var seed in new[] { FakeSeed(1), FakeSeed(2) })
            {
                computation.Retarget(parameters, seed);
                session.SizeFor(parameters).ShouldBe(computation.Max);
                if (definition.ProgressMaxOf(state) is { } bound)
                {
                    session.SizeFor(parameters).ShouldBe(bound);
                }
            }
        }
    }
}
