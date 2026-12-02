using System.Buffers.Binary;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// A LAB14 session (spec Q-066, task 4): as LAB09's - the fill with one item per point (Q-065 R2),
// the continuous drag over held axes that fills nothing over a complete run (rule 2), the
// AfterMove release, the n hold, the fill before live through the level seam (DEC-54),
// transitions, query and Share - and LAB14's own: the canvas drag (rules 2 and 3), Fit OLS
// (rule 5, LAB14-1) and the clamp note. Sizes stay small (n <= 100); the above-level state is
// reached through an injected level, a fit no seeded run reaches through crafted sums.
public class Lab14SessionTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string BaseUri = "https://quant.example/";

    // The injected level: n 30 sits exactly at it; n 50 is above.
    private const int Level = 30;
    private const string AtLevel = "n=30&t=30";
    private const string AboveLevel = "n=50&t=50";

    // A small complete run.
    private const string Small = "n=100&t=100";

    // A run whose crafted fit has the slope 6, beyond c1's range: b1 3, s 3 and Sxe / Sxx = 1.
    private const string Steep = "b1=3&noise=3&n=3&t=3";

    // Small caps for the tests that need several frames: a preview of 10 points, a hold of 20, a
    // refill of 40.
    private static FillPolicy SmallPolicy() => new(10, 20, 40);

    private static Seed FakeNewSeed(uint value) =>
        Seed.New(bytes => BinaryPrimitives.WriteUInt32LittleEndian(bytes, value));

    private static FillPolicy Policy() =>
        new(Lab14Session.PreviewItemsPerFrame, Lab14Session.HoldItemsPerFrame, Lab14Session.RefillItemsPerFrame);

    // Frames 16 ms apart until the result is final (at most limit frames); returns the last.
    private static LabFrameFill FramesUntilFinal(Lab14Session session, FillPolicy policy, ref double timestampMs, int limit = 200)
    {
        LabFrameFill fill = default;
        for (var i = 0; i < limit; i++)
        {
            timestampMs += 16;
            fill = session.Refresh(policy, timestampMs);
            fill.View.ShouldNotBe(FillView.Provisional);
            if (fill.View == FillView.Final)
            {
                return fill;
            }
        }

        return fill;
    }

    // The exact result: a new run with the session's final inputs.
    private static Lab14Snapshot Fresh(Lab14Session session) =>
        new Lab14Run(session.Parameters, session.Seed).Snapshot(session.Playback.Progress);

    private static void ShouldEqualEstimate(Estimate shown, Estimate fresh)
    {
        shown.IsDefined.ShouldBe(fresh.IsDefined);
        shown.Reason.ShouldBe(fresh.Reason);
        if (fresh.IsDefined)
        {
            shown.Value.ShouldBe(fresh.Value);
        }
    }

    private static void ShouldEqualFresh(Lab14Snapshot shown, Lab14Snapshot fresh)
    {
        shown.Progress.ShouldBe(fresh.Progress);
        shown.Prefix.ShouldBe(fresh.Prefix);
        shown.Points.ShouldBe(fresh.Points);
        shown.Fit.Count.ShouldBe(fresh.Fit.Count);
        ShouldEqualEstimate(shown.Fit.Intercept, fresh.Fit.Intercept);
        ShouldEqualEstimate(shown.Fit.Slope, fresh.Fit.Slope);
        ShouldEqualEstimate(shown.Fit.Sse, fresh.Fit.Sse);
        ShouldEqualEstimate(shown.Fit.RSquared, fresh.Fit.RSquared);
        ShouldEqualEstimate(shown.TrialSse, fresh.TrialSse);
        (shown.FitWithoutExtra is null).ShouldBe(fresh.FitWithoutExtra is null);
        shown.Theory.YRange.ShouldBe(fresh.Theory.YRange);
    }

    // A session over the steep crafted fit, with its clamp note shown.
    private static Lab14Session Clamped(string query = Steep)
    {
        var session = Lab14Session.Open(En, query, new CraftedComputation());
        session.FitOls().ShouldBeTrue();
        session.ShowsClampNote.ShouldBeTrue();
        return session;
    }

    [Fact]
    public void FromLink_OpensParsedState()
    {
        var link = LabLink.Parse(
            Lab14.Definition, "v=1&s=0000abcd&b0=2&b1=-1&noise=0.5&h=0.5&n=100&c0=1&c1=0.5&extra=on&xo=3&yo=4&squares=on&t=40");

        var session = Lab14Session.FromLink(En, link);

        session.Parameters.ShouldBe(new Lab14Parameters(2, -1, 0.5, 0.5, 100, 1, 0.5, true, 3, 4, true, false));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(40);
        session.Playback.Max.ShouldBe(100);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
        session.WorkWarningLevel.ShouldBe(Lab14.WorkWarningLevel);
        session.HasResult.ShouldBeTrue();
        session.Shown!.Snapshot.Progress.ShouldBe(40);
        session.Shown.Snapshot.Prefix.ShouldBe(40);
        session.Shown.Snapshot.Points.ShouldBe(100);
        session.Shown.Parameters.ShouldBe(session.Parameters);
        session.HeldAxes.ShouldBeNull();
        session.ShowsClampNote.ShouldBeFalse();
        session.Notices.ShouldBeEmpty();
    }

    [Fact]
    public void FromLink_InvalidKey_OpensDefaultWithNotice()
    {
        var link = LabLink.Parse(Lab14.Definition, "noise=9&n=30&t=10");

        var session = Lab14Session.FromLink(En, link);

        session.Parameters.Noise.ShouldBe(1);
        session.Parameters.Points.ShouldBe(30);
        session.Playback.Progress.ShouldBe(10);
        session.Notices.ShouldBe(Lab14LinkNotices.For(link, En.Lab, En.Lab14));
        var notice = session.Notices.ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldContain("Noise s");
    }

    [Fact]
    public void Open_AtOrBelowLevel_FillsSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab14Session.Open(En, AtLevel, computation, Level);

        session.WorkTotal.ShouldBe(Level);
        session.WorkWarningLevel.ShouldBe(Level);
        session.IsLive.ShouldBeFalse();
        computation.Ready.ShouldBe(30);
        computation.Max.ShouldBe(30);
        computation.FillRequests.ShouldBe([(30, int.MaxValue)]);
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
        session.DrawPendingReason.ShouldBeNull();
        session.Complete!.Snapshot.Progress.ShouldBe(30);
        session.Shown.ShouldBeSameAs(session.Complete);
        session.ShowsWorkWarning.ShouldBeFalse();
        session.WorkWarning.ShouldBeNull();
    }

    [Fact]
    public void Open_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab14Session.Open(En, AboveLevel, computation, Level);

        session.Shown.ShouldBeNull();
        session.Complete.ShouldBeNull();
        session.HasResult.ShouldBeFalse();
        session.IsProvisional.ShouldBeFalse();
        session.Prefix.ShouldBe(0);
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
        session.DrawPendingReason.ShouldBe(En.Lab.AboveLevelReason);
        computation.Retargets.ShouldBe(0);
        computation.FillRequests.ShouldBeEmpty();
        computation.Ready.ShouldBe(0);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.WorkWarning.ShouldBe(En.Lab14.WorkWarning(50));

        // The theory is drawn with no run.
        var theory = Lab14Theory.For(session.Parameters);
        session.Theory.YRange.ShouldBe(theory.YRange);
        session.Theory.RSquared.Value.ShouldBe(theory.RSquared.Value);
    }

    [Fact]
    public void ModelDrag_IsContinuousFillsNothingAndHoldsTheDragStartAxes()
    {
        var computation = new WatchedComputation();
        var session = Lab14Session.Open(En, Small + "&extra=on", computation);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;
        var start = Lab14ChartModel.AxesFor(session.Parameters);

        foreach (var (id, value) in new[]
        {
            (Lab14.InterceptId, 2.0), (Lab14.SlopeId, -1.5), (Lab14.NoiseId, 2), (Lab14.HeteroskedasticityId, 1),
            (Lab14.TrialInterceptId, 3), (Lab14.TrialSlopeId, -2), (Lab14.ExtraXId, -5), (Lab14.ExtraYId, 12),
        })
        {
            session.ApplyParameter(id, value, drag: true).Transition.ShouldBe(Transition.None);

            session.IsContinuousMove.ShouldBeTrue(id);
            session.Change.ShouldBe(FillChange.Continuous);
            session.HeldAxes.ShouldBe(start);

            // A model, trial or extra change keeps every computed point (R2): every frame is final and fills nothing.
            var fill = session.Refresh(policy, timestampMs += 16);
            fill.View.ShouldBe(FillView.Final);
            session.IsProvisional.ShouldBeFalse();
            session.Prefix.ShouldBe(100);
            computation.Ready.ShouldBe(100);
            session.Shown!.Parameters.ShouldBe(session.Parameters);
            ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
        }

        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems == 0);

        // The axes of the end state differ from the held ones: the release morphs to them.
        session.DragEnd().ShouldBeTrue();

        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);
    }

    [Fact]
    public void ModelDragEnd_IsAfterMoveAndAsksForMorphWhenAxisMoved()
    {
        var session = Lab14Session.Open(En, Small);
        session.Refresh(Policy(), 0).View.ShouldBe(FillView.Final);
        session.ApplyParameter(Lab14.NoiseId, 2.5, drag: true);
        session.HeldAxes.ShouldNotBeNull();
        session.TakePendingTransition().ShouldBe(Transition.None);

        session.DragEnd().ShouldBeTrue();

        session.Change.ShouldBe(FillChange.AfterMove);
        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // A held key move releases the same way.
        session.ApplyParameter(Lab14.SlopeId, 2, drag: true);
        session.SliderKeyEnd().ShouldBeTrue();
        session.Change.ShouldBe(FillChange.AfterMove);
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // A trial line drag never moves the axes: its release has nothing to morph to.
        var trial = Lab14Session.Open(En, Small);
        trial.ApplyParameter(Lab14.TrialSlopeId, 4, drag: true);
        trial.HeldAxes.ShouldNotBeNull();
        trial.DragEnd().ShouldBeTrue();
        trial.HeldAxes.ShouldBeNull();
        trial.TakePendingTransition().ShouldBe(Transition.None);

        // An n drag holds no axes.
        var sizes = Lab14Session.Open(En, Small);
        sizes.ApplyParameter(Lab14.PointsId, 50, drag: true);
        sizes.HeldAxes.ShouldBeNull();
        sizes.DragEnd().ShouldBeFalse();
        sizes.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void PointsChange_Grows()
    {
        var session = Lab14Session.Open(En, "n=50&t=20");

        session.ApplyParameter(Lab14.PointsId, 100).Transition.ShouldBe(Transition.Grow);
        session.ApplyParameter(Lab14.PointsId, 30).Transition.ShouldBe(Transition.Grow);

        session.TakePendingTransition().ShouldBe(Transition.Grow);
        session.Shown!.Snapshot.Points.ShouldBe(30);
        session.Playback.Progress.ShouldBe(20);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void ViewToggles_CrossFade()
    {
        var computation = new WatchedComputation();
        var session = Lab14Session.Open(En, "n=50&t=20", computation);
        var before = session.Shown!.Snapshot;
        var fills = computation.FillRequests.Count;

        session.ApplyParameter(Lab14.SquaresId, Lab14.On).Transition.ShouldBe(Transition.CrossFade);
        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.ApplyParameter(Lab14.ReverseId, Lab14.On).Transition.ShouldBe(Transition.CrossFade);

        (session.Shown!.Parameters.ShowSquares, session.Shown.Parameters.ShowReverse).ShouldBe((true, true));
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.Target <= computation.Ready);
        ShouldEqualFresh(session.Shown.Snapshot, before);
    }

    [Fact]
    public void ModelValueTyped_Morphs()
    {
        var computation = new WatchedComputation();
        var session = Lab14Session.Open(En, "n=50&t=20", computation);
        var fills = computation.FillRequests.Count;

        foreach (var (id, text) in new[]
        {
            (Lab14.InterceptId, "2"), (Lab14.SlopeId, "-0.5"), (Lab14.NoiseId, "2"), (Lab14.HeteroskedasticityId, "0.5"),
            (Lab14.TrialInterceptId, "1.25"), (Lab14.TrialSlopeId, "0.3"),
        })
        {
            var change = session.ApplyTypedValue(id, text);

            change.Applied.ShouldBeTrue(id);
            change.Transition.ShouldBe(Transition.Morph, id);
            session.TakePendingTransition().ShouldBe(Transition.Morph, id);
        }

        // The same draws under new model values: no point is computed again.
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.Target <= computation.Ready);
        session.Playback.Progress.ShouldBe(20);
        session.Parameters.ShouldBe(new Lab14Parameters(2, -0.5, 2, 0.5, 50, 1.25, 0.3, false, 5, -5, false, false));
        ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));
    }

    [Fact]
    public void SeedChange_CrossFadesAndKeepsProgress()
    {
        var session = Lab14Session.Open(En, "n=50&t=20");

        var seed = session.ApplySeed(FakeNewSeed(0x12345678));

        seed.Transition.ShouldBe(Transition.CrossFade);
        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.Seed.ShouldBe(new Seed(0x12345678));
        session.Playback.Progress.ShouldBe(20);
        session.Shown!.Snapshot.Progress.ShouldBe(20);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void Reopen_ClearsHeldAxes()
    {
        var session = Lab14Session.Open(En, Small);
        session.ApplyParameter(Lab14.SlopeId, 2, drag: true);
        session.HeldAxes.ShouldNotBeNull();

        session.Reopen("b1=2&n=50").ShouldBeTrue();

        session.HeldAxes.ShouldBeNull();
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void PointsDrag_Holds()
    {
        var computation = new WatchedComputation();
        var session = Lab14Session.Open(En, "n=10&t=10", computation);
        var policy = SmallPolicy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var before = session.Shown;
        var timestampMs = 0.0;

        foreach (var n in new[] { 50, 100 })
        {
            var change = session.ApplyParameter(Lab14.PointsId, n, drag: true);
            session.Playback.Seek(n);

            change.Transition.ShouldBe(Transition.None);
            session.IsContinuousMove.ShouldBeFalse();
            session.Change.ShouldBe(FillChange.Held);
            session.HeldAxes.ShouldBeNull();
            session.Refresh(policy, timestampMs += 16).View.ShouldBe(FillView.Hold);
            session.Shown.ShouldBeSameAs(before);

            // The rung is drawn once it is ready, while the drag goes on.
            FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
            session.Change.ShouldBe(FillChange.Held);
            session.Shown!.Parameters.Points.ShouldBe(n);
            session.Shown.Snapshot.Progress.ShouldBe(n);
            ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
            before = session.Shown;
        }

        // One item per point (R2): a hold frame fills at most 20 points.
        computation.FillRequests.Skip(1).ShouldAllBe(request => request.MaxItems <= 20);
        session.DragEnd().ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void Playback_OneX_AddsTwoAndAHalfPointsPerSecond()
    {
        var session = Lab14Session.Open(En, "n=50");
        session.Playback.Speed.ShouldBe(1);
        session.Playback.Play().ShouldBeTrue();

        var added = session.Advance(0);
        for (var timestampMs = 10.0; timestampMs <= 2_000; timestampMs += 10)
        {
            added += session.Advance(timestampMs);
        }

        Lab14Session.PointsPerSecond.ShouldBe(2.5);
        added.ShouldBe(5);
        session.Playback.Progress.ShouldBe(5);
    }

    [Fact]
    public void Preset_SetsSlopeNoiseAndHeteroskedasticityKeepsTheRest()
    {
        var session = Lab14Session.Open(
            En, "s=0000abcd&b0=2&b1=-1&noise=0.5&h=1&n=100&c0=1&c1=0.5&extra=on&xo=3&yo=4&t=40");

        var change = session.ApplyPreset("noisy");

        change.Transition.ShouldBe(Transition.Morph);
        session.Parameters.ShouldBe(new Lab14Parameters(2, 0.8, 2.5, 0, 100, 1, 0.5, true, 3, 4, false, false));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(40);
    }

    [Fact]
    public void TryThis_End_SetsProgressToNewN()
    {
        var session = Lab14Session.Open(En, "n=100&t=10&c0=3");

        session.ApplyTryThis("try-few").Applied.ShouldBeTrue();

        session.Parameters.ShouldBe(new Lab14Parameters(1, 0.8, 1, 0, 5, 0, 0, false, 5, -5, false, false));
        session.Playback.Max.ShouldBe(5);
        session.Playback.Progress.ShouldBe(5);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void TypedValue_OutOfRange_IsRefusedKeepingLastValid()
    {
        var session = Lab14Session.Open(En, "b1=0.5&n=100");

        var slope = session.ApplyTypedValue(Lab14.SlopeId, "4");
        var noise = session.ApplyTypedValue(Lab14.NoiseId, "-1");
        var trial = session.ApplyTypedValue(Lab14.TrialInterceptId, "11");
        var points = session.ApplyTypedValue(Lab14.PointsId, "2.5");
        var largePoints = session.ApplyTypedValue(Lab14.PointsId, "1001");
        var unparsed = session.ApplyTypedValue(Lab14.HeteroskedasticityId, "abc");

        slope.Applied.ShouldBeFalse();
        slope.Message.ShouldBe(En.Lab.RangeMessage(En.Lab14.ParameterSymbol(Lab14.SlopeId), -3, 3));
        noise.Applied.ShouldBeFalse();
        noise.Message.ShouldBe(En.Lab.RangeMessage("s", 0, 3));
        trial.Applied.ShouldBeFalse();
        trial.Message.ShouldBe(En.Lab.RangeMessage(En.Lab14.ParameterSymbol(Lab14.TrialInterceptId), -10, 10));
        points.Applied.ShouldBeFalse();
        points.Message.ShouldBe(En.Lab.WholeNumberMessage("n", 3, 1_000));
        largePoints.Applied.ShouldBeFalse();
        largePoints.Message.ShouldBe(En.Lab.WholeNumberMessage("n", 3, 1_000));
        unparsed.Applied.ShouldBeFalse();
        unparsed.Message.ShouldBe(En.Lab.NumberMessage("h", 0, 2));
        session.Parameters.ShouldBe(new Lab14Parameters(1, 0.5, 1, 0, 100, 0, 0, false, 5, -5, false, false));
    }

    [Fact]
    public void CanonicalQuery_IsLabLinkFormatOfCurrentState()
    {
        var session = Lab14Session.Open(En, "s=0badcafe&b0=2&n=30&squares=on&t=10");

        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab14.Definition, session.Values, session.Seed, 10));
        session.CanonicalQuery.ShouldBe("v=1&s=0badcafe&b0=2&n=30&squares=on&t=10");
    }

    [Fact]
    public void ShareUrl_IsAbsoluteLab14Link()
    {
        var session = Lab14Session.Open(En, "s=12345678&n=30&t=20");

        session.ShareUrl(BaseUri).ShouldBe(
            "https://quant.example/labs/linear-regression-and-least-squares?v=1&s=12345678&n=30&t=20");
        session.ShareUrl("https://quant.example").ShouldBe(session.ShareUrl(BaseUri));
    }

    [Fact]
    public void ComputationError_SetsFailedAndKeepsLastSnapshot()
    {
        var computation = new WatchedComputation();
        var session = Lab14Session.Open(En, "n=50&t=20", computation);
        var last = session.Complete;
        computation.ThrowOnFill = true;

        session.ApplyParameter(Lab14.PointsId, 100);

        session.Complete.ShouldBeSameAs(last);
        session.Shown.ShouldBeSameAs(last);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab14Session.ComputationErrorReason);
        session.Playback.Progress.ShouldBe(20);
        session.IsPartial.ShouldBeTrue();
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void ItemsPerUnit_IsOne()
    {
        var computation = new WatchedComputation();
        var session = Lab14Session.Open(En, "n=50&t=50", computation);
        session.ApplySeed(FakeNewSeed(3));

        // 50 points = 50 items, below the hold cap: the plan's cap is the remaining items.
        session.Refresh(Policy(), 0).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((50, 50));

        session.ApplyParameter(Lab14.PointsId, 100);
        session.Playback.Seek(100);
        session.ApplySeed(FakeNewSeed(4));
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((100, 100));
    }

    [Fact]
    public void Caps_AreTheDecidedValues()
    {
        var maxPoints = (int)Lab14.Definition.Parameter(Lab14.PointsId).Max;

        maxPoints.ShouldBe(1_000);
        Lab14Session.PreviewItemsPerFrame.ShouldBe(1_000);
        Lab14Session.HoldItemsPerFrame.ShouldBe(1_000);
        Lab14Session.RefillItemsPerFrame.ShouldBe(Lab14Session.HoldItemsPerFrame);
        Lab14Session.HoldItemsPerFrame.ShouldBeGreaterThanOrEqualTo(maxPoints);
    }

    // ------------------------------------------------------------------------------ stage drag

    [Fact]
    public void ApplyStageDrag_LineLeft_KeepsRightHandleY()
    {
        var session = Lab14Session.Open(En, Small + "&c0=1&c1=0.5");

        session.ApplyStageDrag(Lab14DragTarget.LineLeft, 1, 0, final: false).ShouldBeTrue();

        // The left handle at y 1, the right one still at c0 + 2 c1 = 2.
        session.Parameters.TrialIntercept.ShouldBe(1.5, 1e-12);
        session.Parameters.TrialSlope.ShouldBe(0.25, 1e-12);
        (session.Parameters.TrialIntercept + (2 * session.Parameters.TrialSlope)).ShouldBe(2, 1e-12);

        // And the right handle keeps the left one at its y.
        session.ApplyStageDrag(Lab14DragTarget.LineRight, 4, 0, final: false).ShouldBeTrue();
        (session.Parameters.TrialIntercept - (2 * session.Parameters.TrialSlope)).ShouldBe(1, 1e-12);
        (session.Parameters.TrialIntercept + (2 * session.Parameters.TrialSlope)).ShouldBe(4, 1e-12);
    }

    [Fact]
    public void ApplyStageDrag_HandleOutOfRange_ClampsInHandleSpace()
    {
        var session = Lab14Session.Open(En, Small + "&c0=1&c1=0.5");

        // Up: c0 reaches 10 first, at y 18 with the right handle at 2.
        session.ApplyStageDrag(Lab14DragTarget.LineLeft, 100, 0, final: false).ShouldBeTrue();
        (session.Parameters.TrialIntercept, session.Parameters.TrialSlope).ShouldBe((10, -4));

        // Down: c1 reaches 5 first, at y -18.
        session.ApplyStageDrag(Lab14DragTarget.LineLeft, -100, 0, final: false).ShouldBeTrue();
        (session.Parameters.TrialIntercept, session.Parameters.TrialSlope).ShouldBe((-8, 5));
        (session.Parameters.TrialIntercept + (2 * session.Parameters.TrialSlope)).ShouldBe(2);

        // The map point and the extra point clamp each value to its range.
        session.ApplyStageDrag(Lab14DragTarget.MapPoint, -40, 9, final: false).ShouldBeTrue();
        (session.Parameters.TrialIntercept, session.Parameters.TrialSlope).ShouldBe((-10, 5));
        session.ApplyParameter(Lab14.ExtraId, Lab14.On);
        session.ApplyStageDrag(Lab14DragTarget.Extra, 9, -99, final: false).ShouldBeTrue();
        (session.Parameters.ExtraX, session.Parameters.ExtraY).ShouldBe((6, -15));
    }

    [Fact]
    public void ApplyStageDrag_QuantisesToSliderStep()
    {
        var session = Lab14Session.Open(En, Small + "&c0=1&c1=0.5&extra=on");

        // The left handle's y to c0's step 0.05: 0.123 -> 0.1; the right handle stays at 2.
        session.ApplyStageDrag(Lab14DragTarget.LineLeft, 0.123, 0, final: false).ShouldBeTrue();
        session.Parameters.TrialIntercept.ShouldBe(1.05, 1e-12);
        session.Parameters.TrialSlope.ShouldBe(0.475, 1e-12);
        (session.Parameters.TrialIntercept + (2 * session.Parameters.TrialSlope)).ShouldBe(2, 1e-12);

        // The map point to c0's 0.05 and c1's 0.01, the extra point to 0.1 each.
        session.ApplyStageDrag(Lab14DragTarget.MapPoint, 1.234, 0.567, final: false).ShouldBeTrue();
        (session.Parameters.TrialIntercept, session.Parameters.TrialSlope).ShouldBe((1.25, 0.57));
        session.ApplyStageDrag(Lab14DragTarget.Extra, 3.14, -2.26, final: false).ShouldBeTrue();
        (session.Parameters.ExtraX, session.Parameters.ExtraY).ShouldBe((3.1, -2.3));
    }

    [Fact]
    public void ApplyStageDrag_ExtraWhenOff_ReturnsFalse()
    {
        var session = Lab14Session.Open(En, Small);
        var values = session.Values;

        session.ApplyStageDrag(Lab14DragTarget.Extra, 1, 1, final: false).ShouldBeFalse();
        session.ApplyStageDrag(Lab14DragTarget.Extra, 0, 0, final: true).ShouldBeFalse();

        session.Values.ShouldBe(values);
        session.IsContinuousMove.ShouldBeFalse();
    }

    [Fact]
    public void ApplyStageDrag_FinalWithoutMove_ChangesNothing()
    {
        var session = Lab14Session.Open(En, Small);
        var values = session.Values;
        var shown = session.Shown;

        session.ApplyStageDrag(Lab14DragTarget.LineRight, 0, 0, final: true).ShouldBeFalse();

        session.Values.ShouldBe(values);
        session.Shown.ShouldBeSameAs(shown);
        session.Change.ShouldBe(FillChange.Discrete);
        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void ApplyStageDrag_Final_EndsTheMoveAndReleasesHeldAxes()
    {
        var session = Lab14Session.Open(En, Small + "&extra=on");
        var start = Lab14ChartModel.AxesFor(session.Parameters);

        session.ApplyStageDrag(Lab14DragTarget.Extra, 0, 15, final: false).ShouldBeTrue();

        session.IsContinuousMove.ShouldBeTrue();
        session.HeldAxes.ShouldBe(start);
        session.TakePendingTransition().ShouldBe(Transition.None);

        session.ApplyStageDrag(Lab14DragTarget.Extra, 0, 0, final: true).ShouldBeTrue();

        // The final values are the last move's: final applies none.
        (session.Parameters.ExtraX, session.Parameters.ExtraY).ShouldBe((0, 15));
        session.IsContinuousMove.ShouldBeFalse();
        session.Change.ShouldBe(FillChange.AfterMove);
        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // A second final is a click: nothing to end.
        session.ApplyStageDrag(Lab14DragTarget.Extra, 0, 0, final: true).ShouldBeFalse();
    }

    [Fact]
    public void ApplyStageDrag_DuringDrag_NeverRefillsTheRun()
    {
        var computation = new WatchedComputation();
        var session = Lab14Session.Open(En, Small + "&extra=on", computation);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var fills = computation.FillRequests.Count;
        var retargets = computation.Retargets;
        var timestampMs = 0.0;

        foreach (var (target, a, b) in new[]
        {
            (Lab14DragTarget.LineLeft, 1.0, 0.0), (Lab14DragTarget.LineLeft, 2, 0), (Lab14DragTarget.LineRight, -1, 0),
            (Lab14DragTarget.MapPoint, 4, -3), (Lab14DragTarget.Extra, -6, 10), (Lab14DragTarget.Extra, 2, -14),
        })
        {
            session.ApplyStageDrag(target, a, b, final: false).ShouldBeTrue();

            session.Refresh(policy, timestampMs += 16).View.ShouldBe(FillView.Final);
            session.Prefix.ShouldBe(100);
            computation.Ready.ShouldBe(100);
            ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));
        }

        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems == 0);
        computation.Ready.ShouldBe(100);
        session.ApplyStageDrag(Lab14DragTarget.Extra, 0, 0, final: true).ShouldBeTrue();
        session.Refresh(policy, timestampMs + 16).View.ShouldBe(FillView.Final);
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems == 0 || request.Target <= 100);
        computation.Retargets.ShouldBeGreaterThan(retargets);
    }

    // ---------------------------------------------------------------------------------- Fit OLS

    [Fact]
    public void FitOls_DefinedFit_SetsTrialToFitAndTrialSseEqualsSse()
    {
        var session = Lab14Session.Open(En, Small);
        var fit = session.Shown!.Snapshot.Fit;
        session.CanFitOls.ShouldBeTrue();
        session.FitOlsHint.ShouldBeNull();

        session.FitOls().ShouldBeFalse();

        // Full precision, off the step grid (LAB14-1).
        (session.Parameters.TrialIntercept, session.Parameters.TrialSlope).ShouldBe((fit.Intercept.Value, fit.Slope.Value));
        var snapshot = session.Shown!.Snapshot;
        var sse = snapshot.Fit.Sse.Value;
        Math.Abs(snapshot.TrialSse.Value - sse).ShouldBeLessThanOrEqualTo(1e-12 * sse);
        session.ShowsClampNote.ShouldBeFalse();
        session.ClampNote.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void FitOls_FitOutsideRanges_ClampsAndReportsIt()
    {
        var session = Lab14Session.Open(En, Steep, new CraftedComputation());
        var fit = session.Shown!.Snapshot.Fit;
        fit.Slope.Value.ShouldBe(6, 1e-12);

        session.FitOls().ShouldBeTrue();

        (session.Parameters.TrialIntercept, session.Parameters.TrialSlope).ShouldBe((fit.Intercept.Value, 5));
        session.ShowsClampNote.ShouldBeTrue();
        session.ClampNote.ShouldBe(En.Lab14.FitOlsClampNote);
    }

    [Fact]
    public void FitOls_UndefinedFit_ChangesNothing()
    {
        var session = Lab14Session.Open(En, "n=3&t=1&c0=2&c1=1");
        var values = session.Values;
        session.Shown!.Snapshot.Fit.Count.ShouldBe(1);

        session.CanFitOls.ShouldBeFalse();
        session.FitOls().ShouldBeFalse();

        session.Values.ShouldBe(values);
        session.ShowsClampNote.ShouldBeFalse();
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void FitOls_UndefinedFit_HintNamesTheReason()
    {
        // One point: the fit needs two.
        Lab14Session.Open(En, "n=3&t=1").FitOlsHint.ShouldBe(En.Lab14.NeedsTwoPoints);

        // Every x equal: no spread in x.
        var flat = Lab14Session.Open(En, "n=3&t=3", new CraftedComputation(sxx: 0, sxe: 0));
        flat.Shown!.Snapshot.Fit.Sxx.ShouldBe(0);
        flat.CanFitOls.ShouldBeFalse();
        flat.FitOlsHint.ShouldBe(En.Lab14.XNoSpread);

        // Defined: no hint.
        Lab14Session.Open(En, "n=3&t=3").FitOlsHint.ShouldBeNull();
    }

    [Fact]
    public void FitOls_DuringPlayback_UsesShownSnapshot()
    {
        var session = Lab14Session.Open(En, "n=100&t=10");
        session.Playback.Play().ShouldBeTrue();
        for (var timestampMs = 0.0; timestampMs <= 2_000; timestampMs += 10)
        {
            session.Advance(timestampMs);
        }

        session.Playback.Progress.ShouldBe(15);
        var shown = session.Shown!.Snapshot;
        shown.Progress.ShouldBe(15);

        session.FitOls().ShouldBeFalse();

        // The fit of the frame on screen, and the playback runs on.
        (session.Parameters.TrialIntercept, session.Parameters.TrialSlope).ShouldBe((shown.Fit.Intercept.Value, shown.Fit.Slope.Value));
        session.Playback.State.ShouldBe(PlaybackState.Playing);
        session.Playback.Progress.ShouldBe(15);
    }

    [Fact]
    public void FitOls_NoResult_Disabled()
    {
        var session = Lab14Session.Open(En, AboveLevel, new WatchedComputation(), Level);
        var values = session.Values;
        session.HasResult.ShouldBeFalse();

        session.CanFitOls.ShouldBeFalse();
        session.FitOlsHint.ShouldBeNull();
        session.FitOls().ShouldBeFalse();

        session.Values.ShouldBe(values);
    }

    [Fact]
    public void ClampNote_ClearsOnAnyChangeThatMovesALine()
    {
        var changes = new (string Name, Action<Lab14Session> Change)[]
        {
            ("c0", s => s.ApplyParameter(Lab14.TrialInterceptId, 2)),
            ("c1 typed", s => s.ApplyTypedValue(Lab14.TrialSlopeId, "2")),
            ("c1 drag", s => s.ApplyParameter(Lab14.TrialSlopeId, 4.9, drag: true)),
            ("handle drag", s => s.ApplyStageDrag(Lab14DragTarget.LineRight, 3, 0, final: false)),
            ("map drag", s => s.ApplyStageDrag(Lab14DragTarget.MapPoint, 1, 4, final: false)),
            ("b0", s => s.ApplyParameter(Lab14.InterceptId, 2)),
            ("h", s => s.ApplyParameter(Lab14.HeteroskedasticityId, 0.5)),
            ("extra", s => s.ApplyParameter(Lab14.ExtraId, Lab14.On)),
            ("n", s => s.ApplyParameter(Lab14.PointsId, 5)),
            ("n drag", s => s.ApplyParameter(Lab14.PointsId, 10, drag: true)),
            ("seed", s => s.ApplySeed(FakeNewSeed(7))),
            ("progress", s => s.Playback.Seek(1)),
            ("preset", s => s.ApplyPreset("clean")),
            ("try this", s => s.ApplyTryThis("try-fit")),
            ("reset", s => s.Reset()),
            ("reopen", s => s.Reopen("b1=3&noise=3&n=3&t=2")),
        };

        foreach (var (name, change) in changes)
        {
            var session = Clamped();

            change(session);

            session.ShowsClampNote.ShouldBeFalse(name);
            session.ClampNote.ShouldBeNull(name);
        }

        // A change and back again still clears it.
        var back = Clamped();
        var c0 = back.Parameters.TrialIntercept;
        back.ApplyParameter(Lab14.TrialInterceptId, 0);
        back.ApplyParameter(Lab14.TrialInterceptId, c0);
        back.ShowsClampNote.ShouldBeFalse();
    }

    [Fact]
    public void ClampNote_ViewSwitch_Stays()
    {
        var session = Clamped();

        session.ApplyParameter(Lab14.SquaresId, Lab14.On);
        session.ApplyParameter(Lab14.ReverseId, Lab14.On);
        session.ApplyParameter(Lab14.SquaresId, Lab14.Off);

        session.ShowsClampNote.ShouldBeTrue();
        session.ClampNote.ShouldBe(En.Lab14.FitOlsClampNote);

        // A stage drag's click (a final without a move) changes nothing either.
        session.ApplyStageDrag(Lab14DragTarget.LineLeft, 0, 0, final: true).ShouldBeFalse();
        session.ShowsClampNote.ShouldBeTrue();
    }

    // ------------------------------------------------------------------------------ transitions

    [Fact]
    public void TransitionBetween_TrialChange_MorphsBySliderNoneByDrag()
    {
        var computation = new WatchedComputation();
        var session = Lab14Session.Open(En, Small, computation);
        var fills = computation.FillRequests.Count;

        session.ApplyParameter(Lab14.TrialInterceptId, 2).Transition.ShouldBe(Transition.Morph);
        session.TakePendingTransition().ShouldBe(Transition.Morph);
        session.ApplyParameter(Lab14.TrialSlopeId, 1).Transition.ShouldBe(Transition.Morph);
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        session.ApplyParameter(Lab14.TrialSlopeId, 1.5, drag: true).Transition.ShouldBe(Transition.None);
        session.TakePendingTransition().ShouldBe(Transition.None);
        session.ApplyStageDrag(Lab14DragTarget.MapPoint, 3, 1, final: false).ShouldBeTrue();
        session.TakePendingTransition().ShouldBe(Transition.None);
        session.IsContinuousMove.ShouldBeTrue();

        // The trial line computes no point.
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.Target <= computation.Ready);
    }

    [Fact]
    public void TransitionBetween_ExtraToggle_Morphs()
    {
        var session = Lab14Session.Open(En, "n=50&t=20");

        session.ApplyParameter(Lab14.ExtraId, Lab14.On).Transition.ShouldBe(Transition.Morph);
        session.TakePendingTransition().ShouldBe(Transition.Morph);
        session.Shown!.Snapshot.FitWithoutExtra.ShouldNotBeNull();

        // Its point's values morph while it is on; while off they do not apply and change nothing drawn.
        session.ApplyParameter(Lab14.ExtraYId, 3).Transition.ShouldBe(Transition.Morph);
        session.ApplyParameter(Lab14.ExtraId, Lab14.Off).Transition.ShouldBe(Transition.Morph);
        session.ApplyParameter(Lab14.ExtraXId, 1).Transition.ShouldBe(Transition.None);
        session.Shown!.Snapshot.FitWithoutExtra.ShouldBeNull();
    }

    // The default computation, watched: every fill request and failures on demand.
    internal sealed class WatchedComputation : ILab14Computation
    {
        private readonly Lab14RunComputation _inner = new();

        public bool ThrowOnFill { get; set; }

        public int? MaxPointsPerFill { get; set; }

        public int Retargets { get; private set; }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab14Parameters parameters, Seed seed)
        {
            Retargets++;
            _inner.Retarget(parameters, seed);
        }

        public int Fill(int target, int maxItems)
        {
            FillRequests.Add((target, maxItems));
            if (ThrowOnFill)
            {
                throw new InvalidOperationException("Simulated fill failure.");
            }

            var limited = MaxPointsPerFill is { } most ? Math.Min(target, _inner.Ready + most) : target;
            return _inner.Fill(limited, maxItems);
        }

        public Lab14Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab14Snapshot Provisional(int progress) => _inner.Provisional(progress);

        public double X(int point) => _inner.X(point);

        public double Y(int point) => _inner.Y(point);
    }

    // The default computation, with snapshots the engine assembles from crafted sums (by default
    // Sxx = Sxe = 1, See = 2: the slope b1 + s); the run still fills and reads its points.
    internal sealed class CraftedComputation(double sxx = 1, double sxe = 1) : ILab14Computation
    {
        private readonly Lab14RunComputation _inner = new();
        private Lab14Parameters _parameters = null!;

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab14Parameters parameters, Seed seed)
        {
            _parameters = parameters;
            _inner.Retarget(parameters, seed);
        }

        public int Fill(int target, int maxItems) => _inner.Fill(target, maxItems);

        public Lab14Snapshot Snapshot(int progress) =>
            Lab14ChartModelTests.Assemble(progress, _parameters, progress, xBar: 0, sxx: progress > 1 ? sxx : 0, sxe: progress > 1 ? sxe : 0, see: 2);

        public Lab14Snapshot Provisional(int progress) => Snapshot(Math.Min(progress, Ready));

        public double X(int point) => _inner.X(point);

        public double Y(int point) => _inner.Y(point);
    }
}
