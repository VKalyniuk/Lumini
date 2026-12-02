using System.Buffers.Binary;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// A LAB05 session (spec Q-020, task 4): the fill with n + 1 items per replicate (R2), the exact
// model drags, holds, the held axes (DEC-116, DEC-117), the product stop and refusal (R5), the
// bounded fill before live through the level seam (DEC-54), transitions, the work warning, query
// and Share. Sizes stay small (n <= 20, R <= 300) or the defaults; the above-level state is reached
// through an injected level, or by a product-limit size that is never computed.
public class Lab05SessionTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string BaseUri = "https://quant.example/";

    // The injected level: n x R = 10 x 200 sits exactly at it; R 201 is above.
    private const int Level = 2_000;
    private const string AtLevel = "n=10&reps=200";
    private const string AboveLevel = "n=10&reps=201&t=201";

    // A small run with an effect, so the Z axis depends on n, mu, mu0 and sigma.
    private const string Small = "mu=0.8&n=10&reps=200&t=200";

    // Small caps for the tests that need several frames to fill at small sizes.
    private static FillPolicy SmallPolicy() => new(105, 210, 210);

    private static Seed FakeNewSeed(uint value) =>
        Seed.New(bytes => BinaryPrimitives.WriteUInt32LittleEndian(bytes, value));

    private static FillPolicy Policy() =>
        new(Lab05Session.PreviewItemsPerFrame, Lab05Session.HoldItemsPerFrame, Lab05Session.RefillItemsPerFrame);

    // Frames 16 ms apart until the result is final (at most limit frames); returns the last.
    private static LabFrameFill FramesUntilFinal(Lab05Session session, FillPolicy policy, ref double timestampMs, int limit = 200)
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
    private static Lab05Snapshot Fresh(Lab05Session session) =>
        new Lab05Run(session.Parameters, session.Seed).Snapshot(session.Playback.Progress);

    private static void ShouldEqualFresh(Lab05Snapshot shown, Lab05Snapshot fresh)
    {
        shown.Progress.ShouldBe(fresh.Progress);
        shown.Prefix.ShouldBe(fresh.Prefix);
        shown.Rejections.ShouldBe(fresh.Rejections);
        shown.FamilyRejections.ShouldBe(fresh.FamilyRejections);
        shown.CompleteBlocks.ShouldBe(fresh.CompleteBlocks);
        shown.Histogram.Counts.ToArray().ShouldBe(fresh.Histogram.Counts.ToArray());
        shown.Histogram.Below.ShouldBe(fresh.Histogram.Below);
        shown.Histogram.Above.ShouldBe(fresh.Histogram.Above);
        shown.Theory.ShouldBe(fresh.Theory);
    }

    [Fact]
    public void FromLink_OpensParsedState()
    {
        var link = LabLink.Parse(
            Lab05.Definition, "v=1&s=0000abcd&mu0=0.5&mu=1&sigma=2&n=20&alpha=0.1&reps=300&family=10&t=120");

        var session = Lab05Session.FromLink(En, link);

        session.Parameters.ShouldBe(new Lab05Parameters(0.5, 1, 2, 20, 0.1, 300, 10));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(120);
        session.Playback.Max.ShouldBe(300);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
        session.WorkWarningLevel.ShouldBe(Lab05.WorkWarningLevel);
        session.HasResult.ShouldBeTrue();
        session.Shown!.Snapshot.Progress.ShouldBe(120);
        session.Shown.Snapshot.Completed.ShouldBe(120);
        session.Shown.Parameters.ShouldBe(session.Parameters);
        session.HeldAxes.ShouldBeNull();
        session.Notices.ShouldBeEmpty();
    }

    [Fact]
    public void FromLink_InvalidKey_OpensDefaultWithNotice()
    {
        var link = LabLink.Parse(Lab05.Definition, "alpha=2&n=5&reps=200&t=50");

        var session = Lab05Session.FromLink(En, link);

        session.Parameters.Alpha.ShouldBe(0.05);
        session.Parameters.Observations.ShouldBe(5);
        session.Playback.Progress.ShouldBe(50);
        session.Notices.ShouldBe(Lab05LinkNotices.For(link, En.Lab, En.Lab05));
        var notice = session.Notices.ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldContain("Significance level α");
    }

    [Fact]
    public void FromLink_OverProductLimit_DropsRepsWithNotice()
    {
        // n x R = 500 x 10 000 is over 2 000 000: reps is dropped to its default, 1 000 (above the
        // level, so nothing is computed).
        var link = LabLink.Parse(Lab05.Definition, "n=500&reps=10000&t=10000");

        var session = Lab05Session.FromLink(En, link);

        session.Parameters.Observations.ShouldBe(500);
        session.Parameters.Replicates.ShouldBe(1_000);
        session.Playback.Max.ShouldBe(1_000);
        session.Playback.Progress.ShouldBe(1_000);
        session.Notices.ShouldBe(Lab05LinkNotices.For(link, En.Lab, En.Lab05));
        var notice = session.Notices.ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldContain("Replicates R");
    }

    [Fact]
    public void Open_AtOrBelowLevel_FillsSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab05Session.Open(En, AtLevel + "&t=200", computation, Level);

        session.WorkTotal.ShouldBe(Level);
        session.WorkWarningLevel.ShouldBe(Level);
        session.IsLive.ShouldBeFalse();
        computation.Ready.ShouldBe(200);
        computation.Max.ShouldBe(200);
        computation.FillRequests.ShouldBe([(200, int.MaxValue)]);
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
        session.DrawPendingReason.ShouldBeNull();
        session.Complete!.Snapshot.Progress.ShouldBe(200);
        session.Shown.ShouldBeSameAs(session.Complete);
    }

    [Fact]
    public void Open_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab05Session.Open(En, AboveLevel, computation, Level);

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

        // The theory parts are drawn with no run (rule 3).
        session.Theory.ShouldBe(Lab05Theory.For(session.Parameters));
    }

    [Fact]
    public void Reopen_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();
        var session = Lab05Session.Open(En, AtLevel, computation, Level);
        session.HasResult.ShouldBeTrue();
        var fills = computation.FillRequests.Count;

        session.Reopen(AboveLevel).ShouldBeTrue();

        session.HasResult.ShouldBeFalse();
        session.Shown.ShouldBeNull();
        session.Complete.ShouldBeNull();
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
        computation.FillRequests.Count.ShouldBe(fills);
        session.Parameters.Replicates.ShouldBe(201);
    }

    [Fact]
    public void Reopen_KeepsInjectedLevel()
    {
        var session = Lab05Session.Open(En, AtLevel, workWarningLevel: Level);
        session.ShowsWorkWarning.ShouldBeFalse();
        session.HasResult.ShouldBeTrue();

        session.Reopen(AboveLevel).ShouldBeTrue();

        session.WorkWarningLevel.ShouldBe(Level);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.HasResult.ShouldBeFalse();
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
    }

    [Fact]
    public void HasResult_FalseUntilFirstCompleteFrame()
    {
        // 50 replicates a fill: the first result takes several frames.
        var session = Lab05Session.Open(En, AboveLevel, new WatchedComputation { MaxReplicatesPerFill = 50 }, Level);
        var policy = Policy();
        session.ApplySeed(FakeNewSeed(9));
        var timestampMs = 0.0;
        var holds = 0;

        LabFrameFill fill = default;
        for (var i = 0; i < 200; i++)
        {
            fill = session.Refresh(policy, timestampMs += 16);
            if (fill.View == FillView.Final)
            {
                break;
            }

            holds++;
            fill.View.ShouldBeOneOf(FillView.Hold, FillView.Updating);
            session.HasResult.ShouldBeFalse();
            session.Shown.ShouldBeNull();
            session.DrawState.ShouldBe(LabDrawState.Computing);
            session.DrawPendingReason.ShouldBe(En.Lab.Computing);
        }

        holds.ShouldBeGreaterThan(0);
        fill.View.ShouldBe(FillView.Final);
        fill.ShownChanged.ShouldBeTrue();
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
        session.Shown!.Snapshot.Progress.ShouldBe(201);

        // The first complete frame is drawn with no morph: the seed's cross-fade was dropped.
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void AboveLevel_FirstLiveComputationFails_SetsFailedAndKeepsPrerenderState()
    {
        var computation = new WatchedComputation { ThrowOnFill = true };
        var session = Lab05Session.Open(En, AboveLevel, computation, Level);

        var fill = Should.NotThrow(() => session.Refresh(Policy(), 0));
        var again = session.Refresh(Policy(), 16);

        fill.Failed.ShouldBeTrue();
        again.Failed.ShouldBeTrue();
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab05Session.ComputationErrorReason);
        session.HasResult.ShouldBeFalse();
        session.Shown.ShouldBeNull();
        session.IsPartial.ShouldBeFalse();
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
        session.DrawPendingReason.ShouldBe(En.Lab.AboveLevelReason);
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void AlphaDrag_RecountsWithoutFillAndHoldsNoAxes()
    {
        var computation = new WatchedComputation();
        var session = Lab05Session.Open(En, "mu=0.3&n=10&reps=200&t=200", computation);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;

        foreach (var alpha in new[] { 0.1, 0.2, 0.01, 0.5 })
        {
            session.ApplyParameter(Lab05.AlphaId, alpha, drag: true).Transition.ShouldBe(Transition.None);
            var fill = session.Refresh(policy, timestampMs += 16);

            session.IsContinuousMove.ShouldBeTrue();
            session.HeldAxes.ShouldBeNull();
            fill.View.ShouldBe(FillView.Final);
            fill.ShownChanged.ShouldBeTrue();
            session.IsProvisional.ShouldBeFalse();
            session.Shown!.Parameters.Alpha.ShouldBe(alpha);
            ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
        }

        computation.FillRequests.Count.ShouldBe(fills);
        session.DragEnd().ShouldBeTrue();
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void FamilyDrag_RegroupsWithoutFill()
    {
        var computation = new WatchedComputation();
        var session = Lab05Session.Open(En, "n=10&alpha=0.2&reps=200&t=200", computation);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var rejections = session.Shown!.Snapshot.Rejections;
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;

        foreach (var m in new[] { 5, 7, 1, 100 })
        {
            session.ApplyParameter(Lab05.FamilySizeId, m, drag: true).Transition.ShouldBe(Transition.None);
            var fill = session.Refresh(policy, timestampMs += 16);

            session.IsContinuousMove.ShouldBeTrue();
            session.HeldAxes.ShouldBeNull();
            fill.View.ShouldBe(FillView.Final);
            var shown = session.Shown!.Snapshot;
            shown.CompleteBlocks.ShouldBe(200 / m);
            shown.Rejections.ShouldBe(rejections);
            ShouldEqualFresh(shown, Fresh(session));
        }

        computation.FillRequests.Count.ShouldBe(fills);
    }

    [Theory]
    [InlineData(Lab05.MuId, new[] { 0.5, 1.0, 1.5 })]
    [InlineData(Lab05.Mu0Id, new[] { 0.5, -0.5 })]
    [InlineData(Lab05.SigmaId, new[] { 0.5, 2.0 })]
    [InlineData(Lab05.ObservationsId, new[] { 11.0, 12.0, 20.0 })]
    public void MuMu0SigmaOrObservationsDrag_HoldsTheDragStartAxes(string id, double[] values)
    {
        var session = Lab05Session.Open(En, Small);
        var policy = Policy();
        session.Refresh(policy, 0);
        var start = Lab05ChartModel.AxesFor(session.Parameters);
        var timestampMs = 0.0;

        foreach (var value in values)
        {
            session.ApplyParameter(id, value, drag: true).Applied.ShouldBeTrue();
            FramesUntilFinal(session, policy, ref timestampMs);

            session.HeldAxes.ShouldBe(start);
            Lab05ChartModel.AxesFor(session.Parameters).ShouldNotBe(start);
        }

        session.DragEnd();

        session.HeldAxes.ShouldBeNull();
    }

    [Fact]
    public void MuMu0OrSigmaDragEnd_AsksForMorph()
    {
        foreach (var (id, value) in new[] { (Lab05.MuId, 1.0), (Lab05.Mu0Id, 0.5), (Lab05.SigmaId, 2.0) })
        {
            var session = Lab05Session.Open(En, Small);
            session.ApplyParameter(id, value, drag: true);
            session.TakePendingTransition().ShouldBe(Transition.None);

            session.SliderKeyEnd().ShouldBeTrue();

            session.Change.ShouldBe(FillChange.Discrete);
            session.HeldAxes.ShouldBeNull();
            session.TakePendingTransition().ShouldBe(Transition.Morph);
        }

        // A drag that ends where it began has no axes to morph to.
        var back = Lab05Session.Open(En, Small);
        back.ApplyParameter(Lab05.SigmaId, 2, drag: true);
        back.ApplyParameter(Lab05.SigmaId, 1, drag: true);
        back.DragEnd().ShouldBeTrue();
        back.HeldAxes.ShouldBeNull();
        back.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void ObservationsDragEnd_AsksForMorphWhenAxisMoved()
    {
        // With an effect, Delta grows with n and the Z axis moves.
        var effect = Lab05Session.Open(En, Small);
        effect.ApplyParameter(Lab05.ObservationsId, 12, drag: true);
        effect.HeldAxes.ShouldNotBeNull();
        effect.TakePendingTransition().ShouldBe(Transition.None);

        effect.DragEnd().ShouldBeFalse();

        effect.Change.ShouldBe(FillChange.Discrete);
        effect.HeldAxes.ShouldBeNull();
        effect.TakePendingTransition().ShouldBe(Transition.Morph);

        // Under H0 Delta stays 0: n moves neither axis, so the release asks for nothing.
        var noEffect = Lab05Session.Open(En, "n=10&reps=200&t=200");
        noEffect.ApplyParameter(Lab05.ObservationsId, 12, drag: true);
        noEffect.HeldAxes.ShouldBe(Lab05ChartModel.AxesFor(noEffect.Parameters));
        noEffect.TakePendingTransition().ShouldBe(Transition.None);

        noEffect.DragEnd().ShouldBeFalse();

        noEffect.HeldAxes.ShouldBeNull();
        noEffect.TakePendingTransition().ShouldBe(Transition.None);

        // An R drag holds nothing.
        var reps = Lab05Session.Open(En, Small);
        reps.ApplyParameter(Lab05.ReplicatesId, 100, drag: true);
        reps.HeldAxes.ShouldBeNull();
    }

    [Fact]
    public void Reopen_ClearsHeldAxes()
    {
        var session = Lab05Session.Open(En, Small);
        session.ApplyParameter(Lab05.MuId, 1.2, drag: true);
        session.HeldAxes.ShouldNotBeNull();

        session.Reopen("mu=1&n=10&reps=200").ShouldBeTrue();

        session.HeldAxes.ShouldBeNull();
    }

    [Theory]
    [InlineData(Lab05.MuId, 1.5)]
    [InlineData(Lab05.Mu0Id, 0.5)]
    [InlineData(Lab05.SigmaId, 2)]
    [InlineData(Lab05.AlphaId, 0.1)]
    [InlineData(Lab05.FamilySizeId, 7)]
    public void ModelDrag_ReleaseNeverReachesAfterMove(string id, double value)
    {
        var session = Lab05Session.Open(En, Small);
        var policy = Policy();
        session.Refresh(policy, 0);
        session.ApplyParameter(id, value, drag: true);
        session.Change.ShouldBe(FillChange.Continuous);
        session.Refresh(policy, 16);

        session.DragEnd().ShouldBeTrue();

        session.Change.ShouldBe(FillChange.Discrete);
        session.Refresh(policy, 32).View.ShouldBe(FillView.Final);
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void ModelDrag_WhileFilling_IsProvisionalUntilFilled()
    {
        var computation = new WatchedComputation();
        var session = Lab05Session.Open(En, "n=10&reps=300&t=300", computation);
        var policy = SmallPolicy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);

        // An n release: each replicate extends its sample, and one hold frame of 210 items fills
        // 19 replicates of their 10 missing observations plus one test each.
        session.ApplyParameter(Lab05.ObservationsId, 20).Transition.ShouldBe(Transition.Morph);
        session.Refresh(policy, 16).View.ShouldBe(FillView.Hold);
        session.Ready.ShouldBe(19);

        // An alpha drag before the fill has caught up previews the ready prefix (DEC-44).
        session.ApplyParameter(Lab05.AlphaId, 0.1, drag: true);
        var fill = session.Refresh(policy, 32);

        fill.View.ShouldBe(FillView.Provisional);
        session.IsProvisional.ShouldBeTrue();
        session.Prefix.ShouldBe(19);
        session.Shown!.Parameters.Alpha.ShouldBe(0.1);
        session.Shown.Snapshot.Progress.ShouldBe(300);

        session.DragEnd();
        var timestampMs = 32.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);

        session.IsProvisional.ShouldBeFalse();
        ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));
    }

    [Fact]
    public void ObservationsDrag_Holds_UpdatesPerReadyRung()
    {
        var computation = new WatchedComputation();
        var session = Lab05Session.Open(En, "n=10&reps=300&t=300", computation);
        var policy = SmallPolicy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var before = session.Shown;
        var timestampMs = 0.0;

        foreach (var n in new[] { 11, 12 })
        {
            var change = session.ApplyParameter(Lab05.ObservationsId, n, drag: true);

            change.Transition.ShouldBe(Transition.None);
            session.IsContinuousMove.ShouldBeFalse();
            session.Change.ShouldBe(FillChange.Held);
            session.ItemsPerReplicate.ShouldBe(n + 1);
            var fill = session.Refresh(policy, timestampMs += 16);
            fill.View.ShouldBe(FillView.Hold);
            session.Shown.ShouldBeSameAs(before);

            // The rung is drawn once it is ready, while the drag goes on.
            FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
            session.Change.ShouldBe(FillChange.Held);
            session.Shown!.Parameters.Observations.ShouldBe(n);
            session.Shown.Snapshot.Progress.ShouldBe(300);
            ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
            before = session.Shown;
        }

        computation.FillRequests.Skip(1).ShouldAllBe(request => request.MaxItems <= 210);
        session.DragEnd().ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void ReplicatesDrag_Holds()
    {
        var session = Lab05Session.Open(En, "n=10&reps=100&t=100");
        var policy = SmallPolicy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var before = session.Shown!;

        var change = session.ApplyParameter(Lab05.ReplicatesId, 300, drag: true);
        session.Playback.Seek(300);

        change.Transition.ShouldBe(Transition.None);
        session.IsContinuousMove.ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Held);
        session.Refresh(policy, 16).View.ShouldBe(FillView.Hold);
        session.Shown.ShouldBeSameAs(before);

        var timestampMs = 16.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
        session.Shown!.Snapshot.Progress.ShouldBe(300);
        session.Shown.Snapshot.Completed.ShouldBe(300);
    }

    [Fact]
    public void ReplicatesChange_Grows()
    {
        var session = Lab05Session.Open(En, "n=10&reps=200&t=100");

        session.ApplyParameter(Lab05.ReplicatesId, 300).Transition.ShouldBe(Transition.Grow);
        session.ApplyParameter(Lab05.ReplicatesId, 150).Transition.ShouldBe(Transition.Grow);

        session.TakePendingTransition().ShouldBe(Transition.Grow);
        session.Shown!.Snapshot.Progress.ShouldBe(100);
        session.Playback.Progress.ShouldBe(100);
    }

    [Fact]
    public void Drag_AsksForNoTransition()
    {
        var session = Lab05Session.Open(En, "n=10&reps=200&t=100");

        session.ApplyParameter(Lab05.ObservationsId, 5, drag: true).Transition.ShouldBe(Transition.None);
        session.ApplyParameter(Lab05.ReplicatesId, 300, drag: true).Transition.ShouldBe(Transition.None);
        session.ApplyParameter(Lab05.Mu0Id, 0.5, drag: true).Transition.ShouldBe(Transition.None);
        session.ApplyParameter(Lab05.MuId, 2, drag: true).Transition.ShouldBe(Transition.None);
        session.ApplyParameter(Lab05.SigmaId, 2, drag: true).Transition.ShouldBe(Transition.None);
        session.ApplyParameter(Lab05.AlphaId, 0.1, drag: true).Transition.ShouldBe(Transition.None);
        session.ApplyParameter(Lab05.FamilySizeId, 5, drag: true).Transition.ShouldBe(Transition.None);

        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void SeedChange_CrossFadesAndKeepsProgress()
    {
        var session = Lab05Session.Open(En, "n=10&reps=200&t=100");

        var seed = session.ApplySeed(FakeNewSeed(0x12345678));

        seed.Transition.ShouldBe(Transition.CrossFade);
        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.Seed.ShouldBe(new Seed(0x12345678));
        session.Playback.Progress.ShouldBe(100);
        session.Shown!.Snapshot.Progress.ShouldBe(100);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void ReplicatesChange_ClampsProgress()
    {
        var session = Lab05Session.Open(En, "n=10&reps=200&t=200");

        session.ApplyParameter(Lab05.ReplicatesId, 100).Applied.ShouldBeTrue();

        session.Playback.Max.ShouldBe(100);
        session.Playback.Progress.ShouldBe(100);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Shown!.Snapshot.Progress.ShouldBe(100);

        session.ApplyParameter(Lab05.ReplicatesId, 300).Applied.ShouldBeTrue();

        session.Playback.Max.ShouldBe(300);
        session.Playback.Progress.ShouldBe(100);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
    }

    [Fact]
    public void Playback_OneX_AddsFiftyReplicatesPerSecond()
    {
        var session = Lab05Session.Open(En, "n=10&reps=200");
        session.Playback.Speed.ShouldBe(1);
        session.Playback.Play().ShouldBeTrue();

        var added = session.Advance(0);
        for (var timestampMs = 10.0; timestampMs <= 1_000; timestampMs += 10)
        {
            added += session.Advance(timestampMs);
        }

        Lab05Session.ReplicatesPerSecond.ShouldBe(50);
        added.ShouldBe(50);
        session.Playback.Progress.ShouldBe(50);
    }

    [Fact]
    public void Step_AddsOneReplicate()
    {
        var session = Lab05Session.Open(En, "n=5&reps=200");
        session.Playback.Progress.ShouldBe(0);

        session.Playback.Step().ShouldBeTrue();

        var snapshot = session.Shown!.Snapshot;
        snapshot.Progress.ShouldBe(1);
        snapshot.Completed.ShouldBe(1);
        var test = new Lab05Run(session.Parameters, session.Seed).Test(0);
        snapshot.Rejections.ShouldBe(test.Rejected ? 1 : 0);
        snapshot.LatestPValue.Value.ShouldBe(test.PValue);
    }

    [Fact]
    public void Preset_SetsMu0SigmaAndMuKeepsSizesSeedAndProgress()
    {
        var session = Lab05Session.Open(En, "s=0000abcd&mu0=1&mu=2&sigma=2&n=20&alpha=0.1&reps=300&family=10&t=150");

        var change = session.ApplyPreset("small-effect");

        change.Transition.ShouldBe(Transition.Morph);
        session.Parameters.ShouldBe(new Lab05Parameters(0, 0.2, 1, 20, 0.1, 300, 10));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(150);
    }

    [Fact]
    public void TryThis_End_SetsProgressToNewReplicates()
    {
        var session = Lab05Session.Open(En, "n=7&reps=100&t=10");

        session.ApplyTryThis("try-grow-n").Applied.ShouldBeTrue();

        session.Parameters.Observations.ShouldBe(25);
        session.Parameters.Mu.ShouldBe(0.2);
        session.Parameters.Replicates.ShouldBe(500);
        session.Playback.Max.ShouldBe(500);
        session.Playback.Progress.ShouldBe(500);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Playback.State.ShouldNotBe(PlaybackState.Playing);
    }

    [Fact]
    public void TypedValue_OutOfRange_IsRefusedKeepingLastValid()
    {
        var session = Lab05Session.Open(En, "alpha=0.1&n=10&reps=200");

        var alpha = session.ApplyTypedValue(Lab05.AlphaId, "0.7");
        var n = session.ApplyTypedValue(Lab05.ObservationsId, "0");
        var family = session.ApplyTypedValue(Lab05.FamilySizeId, "2.5");
        var unparsed = session.ApplyTypedValue(Lab05.SigmaId, "abc");

        alpha.Applied.ShouldBeFalse();
        alpha.Message.ShouldBe(En.Lab.RangeMessage("α", 0.001, 0.5));
        n.Applied.ShouldBeFalse();
        n.Message.ShouldBe(En.Lab.WholeNumberMessage("n", 1, 500));
        family.Applied.ShouldBeFalse();
        family.Message.ShouldBe(En.Lab.WholeNumberMessage("m", 1, 100));
        unparsed.Applied.ShouldBeFalse();
        unparsed.Message.ShouldBe(En.Lab.NumberMessage("σ", 0.1, 5));
        session.Parameters.Alpha.ShouldBe(0.1);
        session.Parameters.Observations.ShouldBe(10);
        session.Parameters.FamilySize.ShouldBe(20);
        session.Parameters.Sigma.ShouldBe(1);
    }

    [Fact]
    public void ApplyTypedValue_NotANumber_RefusedWithNumberMessageNamingSymbol()
    {
        var session = Lab05Session.Open(En, null);
        var before = session.Parameters;

        var change = session.ApplyTypedValue(Lab05.AlphaId, "abc");

        change.Applied.ShouldBeFalse();
        change.Message.ShouldBe(En.Lab.NumberMessage("α", 0.001, 0.5));
        session.Parameters.ShouldBe(before);
    }

    [Fact]
    public void ProductLimit_TypedValueRefusedWithProductLimitMessage()
    {
        // Above the level throughout, so nothing is computed.
        var session = Lab05Session.Open(En, "n=500");

        var reps = session.ApplyTypedValue(Lab05.ReplicatesId, "5000");

        reps.Applied.ShouldBeFalse();
        reps.Message.ShouldBe(En.Lab05.ProductLimitMessage(Lab05.ReplicatesId, 500, 4_000));
        session.Parameters.Replicates.ShouldBe(1_000);

        session.ApplyTypedValue(Lab05.ObservationsId, "200").Applied.ShouldBeTrue();
        session.ApplyTypedValue(Lab05.ReplicatesId, "10000").Applied.ShouldBeTrue();
        var n = session.ApplyTypedValue(Lab05.ObservationsId, "201");

        n.Applied.ShouldBeFalse();
        n.Message.ShouldBe(En.Lab05.ProductLimitMessage(Lab05.ObservationsId, 10_000, 200));
        session.Parameters.Observations.ShouldBe(200);
        session.Parameters.Replicates.ShouldBe(10_000);
    }

    [Fact]
    public void StopAt_ObservationsAndReplicates_StopAtEffectiveMax()
    {
        // n 200, R 10 000 sits at the product limit and above the level: nothing is computed.
        var session = Lab05Session.Open(En, "n=200&reps=10000");

        session.EffectiveMax(Lab05.ObservationsId).ShouldBe(200);
        session.EffectiveMax(Lab05.ReplicatesId).ShouldBe(10_000);

        // A drag or key move stops at it with the boundary cue, End included.
        session.StopAt(Lab05.ObservationsId, 100, 500).ShouldBe(new ControlStop(200, true));
        var end = Lab05Controls.NextValue(Lab05.ObservationsId, 100, "End")!.Value;
        session.StopAt(Lab05.ObservationsId, 100, end).ShouldBe(new ControlStop(200, true));
        session.StopAt(Lab05.ObservationsId, 100, 150).ShouldBe(new ControlStop(150, false));

        session.ApplyParameter(Lab05.ReplicatesId, 4_000).Applied.ShouldBeTrue();
        session.ApplyParameter(Lab05.ObservationsId, 500).Applied.ShouldBeTrue();

        session.EffectiveMax(Lab05.ReplicatesId).ShouldBe(4_000);
        session.StopAt(Lab05.ReplicatesId, 2_000, 10_000).ShouldBe(new ControlStop(4_000, true));

        // A parameter outside the product limit moves unchanged.
        session.StopAt(Lab05.MuId, 0, 1).ShouldBe(new ControlStop(1, false));
    }

    [Fact]
    public void WorkWarning_AboveLevel_IsShown()
    {
        var session = Lab05Session.Open(En, AboveLevel, workWarningLevel: Level);

        session.WorkTotal.ShouldBe(10L * 201);
        session.WorkTotal.ShouldBeGreaterThan(Level);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.WorkWarning.ShouldBe(En.Lab05.WorkWarning(10, 201));
    }

    [Fact]
    public void WorkWarning_AtOrBelowLevel_IsHidden()
    {
        var atLevel = Lab05Session.Open(En, AtLevel, workWarningLevel: Level);
        var byDefault = Lab05Session.Open(En, null);

        atLevel.WorkTotal.ShouldBe(Level);
        atLevel.ShowsWorkWarning.ShouldBeFalse();
        atLevel.WorkWarning.ShouldBeNull();
        byDefault.WorkWarningLevel.ShouldBe(Lab05.WorkWarningLevel);
        byDefault.ShowsWorkWarning.ShouldBeFalse();
        byDefault.WorkWarning.ShouldBeNull();
    }

    [Fact]
    public void CanonicalQuery_IsLabLinkFormatOfCurrentState()
    {
        var session = Lab05Session.Open(En, "s=0badcafe&mu=1.5&n=20&alpha=0.1&reps=200&t=10");

        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab05.Definition, session.Values, session.Seed, 10));
        session.CanonicalQuery.ShouldBe("v=1&s=0badcafe&mu=1.5&n=20&alpha=0.1&reps=200&t=10");
    }

    [Fact]
    public void ShareUrl_IsAbsoluteHypothesisTestsLink()
    {
        var session = Lab05Session.Open(En, "s=12345678&n=20&reps=200&t=70");

        session.ShareUrl(BaseUri).ShouldBe(
            "https://quant.example/labs/hypothesis-tests?v=1&s=12345678&n=20&reps=200&t=70");
        session.ShareUrl("https://quant.example").ShouldBe(session.ShareUrl(BaseUri));
    }

    [Fact]
    public void ComputationError_SetsFailedAndKeepsLastSnapshot()
    {
        var computation = new WatchedComputation();
        var session = Lab05Session.Open(En, "n=10&reps=200&t=50", computation);
        var last = session.Complete;
        computation.ThrowOnFill = true;

        session.ApplyParameter(Lab05.ObservationsId, 5);

        session.Complete.ShouldBeSameAs(last);
        session.Shown.ShouldBeSameAs(last);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab05Session.ComputationErrorReason);
        session.Playback.Progress.ShouldBe(50);
        session.IsPartial.ShouldBeTrue();
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void ItemsPerReplicate_IsObservationsPlusOne()
    {
        var computation = new WatchedComputation();
        var session = Lab05Session.Open(En, "n=6&reps=300&t=300", computation);
        session.ItemsPerReplicate.ShouldBe(7);
        session.ApplySeed(FakeNewSeed(3));

        // 300 replicates x (6 + 1) = 2 100 items, below the hold cap: the plan's cap is the remaining items.
        session.Refresh(Policy(), 0).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((300, 2_100));
        session.ApplyParameter(Lab05.ObservationsId, 20);
        session.ItemsPerReplicate.ShouldBe(21);
    }

    [Fact]
    public void Caps_PreviewAtLeastDefaultWork()
    {
        var defaults = Lab05Parameters.From(Lab05.Definition.Defaults());
        var defaultWork = defaults.Replicates * (defaults.Observations + 1);

        defaultWork.ShouldBe(26_000);
        Lab05Session.PreviewItemsPerFrame.ShouldBeGreaterThanOrEqualTo(defaultWork);
        Lab05Session.PreviewItemsPerFrame.ShouldBe(30_000);
    }

    [Fact]
    public void Caps_HoldAtLeastPlaybackAdvanceAtDefaultObservations()
    {
        var defaults = Lab05Parameters.From(Lab05.Definition.Defaults());
        var replicates = Playback.Speeds.Max() * Lab05Session.ReplicatesPerSecond * Playback.MaxFrameMs / 1000;
        var advance = replicates * (defaults.Observations + 1);

        replicates.ShouldBe(160);
        advance.ShouldBe(4_160);
        Lab05Session.HoldItemsPerFrame.ShouldBeGreaterThanOrEqualTo((int)advance);
        Lab05Session.HoldItemsPerFrame.ShouldBe(20_000);
        Lab05Session.RefillItemsPerFrame.ShouldBe(Lab05Session.HoldItemsPerFrame);
    }

    // The default computation, watched: every fill request, failures on demand, and an optional
    // limit on the replicates one fill adds, so a small run takes several frames to fill.
    internal sealed class WatchedComputation : ILab05Computation
    {
        private readonly Lab05RunComputation _inner = new();

        public bool ThrowOnFill { get; set; }

        public int? MaxReplicatesPerFill { get; set; }

        public int Retargets { get; private set; }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab05Parameters parameters, Seed seed)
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

            var limited = MaxReplicatesPerFill is { } most ? Math.Min(target, _inner.Ready + most) : target;
            return _inner.Fill(limited, maxItems);
        }

        public Lab05Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab05Snapshot Provisional(int progress) => _inner.Provisional(progress);

        public bool FamilyHasRejection(int b) => _inner.FamilyHasRejection(b);

        public Lab05Test Test(int replicate) => _inner.Test(replicate);
    }
}
