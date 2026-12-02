using System.Buffers.Binary;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// A LAB08 session (spec Q-029, task 3): the fill with M items per step (R2), the model drag over
// held axes that fills nothing over a complete run (rule 1, DEC-218), the AfterMove release (D5c),
// holds, the bounded fill before live through the level seam (DEC-54), transitions (R4, LAB08-4),
// the work warning, query and Share. Sizes stay small (K <= 100, M <= 50) or the defaults; the
// above-level state is reached through an injected level.
public class Lab08SessionTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string BaseUri = "https://quant.example/";

    // The injected level: K x M = 40 x 50 sits exactly at it; K 41 is above.
    private const int Level = 2_000;
    private const string AtLevel = "steps=40&paths=50";
    private const string AboveLevel = "steps=41&paths=50&t=41";

    // A small complete run.
    private const string Small = "steps=100&paths=50&t=100";

    // Small caps for the tests that need several frames at small sizes: a preview of 10 steps of
    // 50 paths, a hold of 20 steps, a refill of 40 steps.
    private static FillPolicy SmallPolicy() => new(500, 1_000, 2_000);

    private static Seed FakeNewSeed(uint value) =>
        Seed.New(bytes => BinaryPrimitives.WriteUInt32LittleEndian(bytes, value));

    private static FillPolicy Policy() =>
        new(Lab08Session.PreviewItemsPerFrame, Lab08Session.HoldItemsPerFrame, Lab08Session.RefillItemsPerFrame);

    // Frames 16 ms apart until the result is final (at most limit frames); returns the last.
    private static LabFrameFill FramesUntilFinal(Lab08Session session, FillPolicy policy, ref double timestampMs, int limit = 200)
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
    private static Lab08Snapshot Fresh(Lab08Session session) =>
        new Lab08Run(session.Parameters, session.Seed).Snapshot(session.Playback.Progress);

    private static void ShouldEqualEstimate(Estimate shown, Estimate fresh)
    {
        shown.IsDefined.ShouldBe(fresh.IsDefined);
        shown.Reason.ShouldBe(fresh.Reason);
        if (fresh.IsDefined)
        {
            shown.Value.ShouldBe(fresh.Value);
        }
    }

    private static void ShouldEqualFresh(Lab08Snapshot shown, Lab08Snapshot fresh)
    {
        shown.Progress.ShouldBe(fresh.Progress);
        shown.Prefix.ShouldBe(fresh.Prefix);
        shown.Paths.ShouldBe(fresh.Paths);
        shown.Time.ShouldBe(fresh.Time);
        ShouldEqualEstimate(shown.BrownianMean, fresh.BrownianMean);
        ShouldEqualEstimate(shown.BrownianVariance, fresh.BrownianVariance);
        ShouldEqualEstimate(shown.PriceMean, fresh.PriceMean);
        ShouldEqualEstimate(shown.PriceVariance, fresh.PriceVariance);
        shown.NegativeCount.ShouldBe(fresh.NegativeCount);
        shown.Prices.Counts.ToArray().ShouldBe(fresh.Prices.Counts.ToArray());
        shown.Prices.Below.ShouldBe(fresh.Prices.Below);
        shown.Prices.Above.ShouldBe(fresh.Prices.Above);
        shown.IncrementCounts.ToArray().ShouldBe(fresh.IncrementCounts.ToArray());
        shown.IncrementsBelow.ShouldBe(fresh.IncrementsBelow);
        shown.IncrementsAbove.ShouldBe(fresh.IncrementsAbove);
        ShouldEqualTheory(shown.Theory, fresh.Theory);
    }

    // Lab08Theory's Estimate members compare by reference, so the theory is compared member by member.
    private static void ShouldEqualTheory(Lab08Theory shown, Lab08Theory fresh)
    {
        shown.InitialPrice.ShouldBe(fresh.InitialPrice);
        shown.Volatility.ShouldBe(fresh.Volatility);
        shown.Drift.ShouldBe(fresh.Drift);
        shown.Horizon.ShouldBe(fresh.Horizon);
        shown.Steps.ShouldBe(fresh.Steps);
        shown.PriceRange.ShouldBe(fresh.PriceRange);
        ShouldEqualEstimate(shown.GbmVolatility, fresh.GbmVolatility);
        ShouldEqualEstimate(shown.GbmDrift, fresh.GbmDrift);
    }

    [Fact]
    public void FromLink_OpensParsedState()
    {
        var link = LabLink.Parse(
            Lab08.Definition, "v=1&s=0000abcd&s0=80&sigma=10&nu=5&horizon=2&steps=100&paths=30&gbm=on&incr=on&t=60");

        var session = Lab08Session.FromLink(En, link);

        session.Parameters.ShouldBe(new Lab08Parameters(80, 10, 5, 2, 100, 30, true, true));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(60);
        session.Playback.Max.ShouldBe(100);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
        session.WorkWarningLevel.ShouldBe(Lab08.WorkWarningLevel);
        session.HasResult.ShouldBeTrue();
        session.Shown!.Snapshot.Progress.ShouldBe(60);
        session.Shown.Snapshot.Prefix.ShouldBe(60);
        session.Shown.Snapshot.Paths.ShouldBe(30);
        session.Shown.Parameters.ShouldBe(session.Parameters);
        session.HeldAxes.ShouldBeNull();
        session.Notices.ShouldBeEmpty();
    }

    [Fact]
    public void FromLink_InvalidKey_OpensDefaultWithNotice()
    {
        var link = LabLink.Parse(Lab08.Definition, "sigma=0&steps=50&paths=20&t=10");

        var session = Lab08Session.FromLink(En, link);

        session.Parameters.Volatility.ShouldBe(20);
        session.Parameters.Steps.ShouldBe(50);
        session.Parameters.Paths.ShouldBe(20);
        session.Playback.Progress.ShouldBe(10);
        session.Notices.ShouldBe(Lab08LinkNotices.For(link, En.Lab, En.Lab08));
        var notice = session.Notices.ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldContain("Volatility σ (price/√yr)");
    }

    [Fact]
    public void Open_AtOrBelowLevel_FillsSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab08Session.Open(En, AtLevel + "&t=40", computation, Level);

        session.WorkTotal.ShouldBe(Level);
        session.WorkWarningLevel.ShouldBe(Level);
        session.IsLive.ShouldBeFalse();
        computation.Ready.ShouldBe(40);
        computation.Max.ShouldBe(40);
        computation.FillRequests.ShouldBe([(40, int.MaxValue)]);
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
        session.DrawPendingReason.ShouldBeNull();
        session.Complete!.Snapshot.Progress.ShouldBe(40);
        session.Shown.ShouldBeSameAs(session.Complete);
    }

    [Fact]
    public void Open_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab08Session.Open(En, AboveLevel, computation, Level);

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
        ShouldEqualTheory(session.Theory, Lab08Theory.For(session.Parameters));
    }

    [Fact]
    public void HasResult_FalseUntilFirstCompleteFrame()
    {
        // 5 steps a fill: the first result takes several frames.
        var session = Lab08Session.Open(En, AboveLevel, new WatchedComputation { MaxStepsPerFill = 5 }, Level);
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
        session.Shown!.Snapshot.Progress.ShouldBe(41);

        // The first complete frame is drawn with no morph: the seed's cross-fade was dropped.
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void ModelDrag_IsContinuousFillsNothingAndHoldsTheDragStartAxes()
    {
        var computation = new WatchedComputation();
        var session = Lab08Session.Open(En, Small, computation);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var start = Lab08ChartModel.AxesFor(session.Parameters);
        var startRange = session.Theory.PriceRange;
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;

        foreach (var (id, value) in new[]
        {
            (Lab08.VolatilityId, 25.0), (Lab08.InitialPriceId, 110.0), (Lab08.DriftId, 10.0), (Lab08.HorizonId, 2.0),
        })
        {
            session.ApplyParameter(id, value, drag: true).Transition.ShouldBe(Transition.None);

            session.IsContinuousMove.ShouldBeTrue();
            session.Change.ShouldBe(FillChange.Continuous);
            session.HeldAxes.ShouldBe(start);

            // The distribution's x range is held with the paths' axes (DEC-229).
            var held = session.HeldAxes.ShouldNotBeNull();
            (held.DistributionMin, held.DistributionMax).ShouldBe(startRange);
            session.Theory.PriceRange.ShouldNotBe(startRange);

            // A model change keeps every computed step (R2): every frame is final and fills nothing.
            var fill = session.Refresh(policy, timestampMs += 16);
            fill.View.ShouldBe(FillView.Final);
            fill.ShownChanged.ShouldBeTrue();
            session.IsProvisional.ShouldBeFalse();
            session.Prefix.ShouldBe(100);
            computation.Ready.ShouldBe(100);
            session.Shown!.Parameters.ShouldBe(session.Parameters);
            ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
        }

        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems == 0);
        Lab08ChartModel.AxesFor(session.Parameters).ShouldNotBe(start);

        session.DragEnd().ShouldBeTrue();

        session.HeldAxes.ShouldBeNull();
    }

    [Fact]
    public void ModelDragEnd_IsAfterMoveAndAsksForMorphWhenAxisMoved()
    {
        var session = Lab08Session.Open(En, Small);
        session.Refresh(Policy(), 0).View.ShouldBe(FillView.Final);
        session.ApplyParameter(Lab08.VolatilityId, 30, drag: true);
        session.HeldAxes.ShouldNotBeNull();
        session.TakePendingTransition().ShouldBe(Transition.None);

        session.DragEnd().ShouldBeTrue();

        session.Change.ShouldBe(FillChange.AfterMove);
        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // A held key move releases the same way.
        session.ApplyParameter(Lab08.HorizonId, 3, drag: true);
        session.SliderKeyEnd().ShouldBeTrue();
        session.Change.ShouldBe(FillChange.AfterMove);
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // A drag that ends where it began has no axes to morph to.
        var back = Lab08Session.Open(En, Small);
        back.ApplyParameter(Lab08.InitialPriceId, 120, drag: true);
        back.ApplyParameter(Lab08.InitialPriceId, 100, drag: true);
        back.DragEnd().ShouldBeTrue();
        back.HeldAxes.ShouldBeNull();
        back.TakePendingTransition().ShouldBe(Transition.None);

        // A K or M drag holds no axes.
        var sizes = Lab08Session.Open(En, Small);
        sizes.ApplyParameter(Lab08.StepsId, 50, drag: true);
        sizes.ApplyParameter(Lab08.PathsId, 20, drag: true);
        sizes.HeldAxes.ShouldBeNull();
        sizes.DragEnd().ShouldBeFalse();
        sizes.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void HorizonChange_Morphs()
    {
        var computation = new WatchedComputation();
        var session = Lab08Session.Open(En, "steps=100&paths=20&t=50", computation);
        var fills = computation.FillRequests.Count;

        session.ApplyParameter(Lab08.HorizonId, 4).Transition.ShouldBe(Transition.Morph);

        session.TakePendingTransition().ShouldBe(Transition.Morph);
        session.Playback.Progress.ShouldBe(50);
        session.Shown!.Parameters.Horizon.ShouldBe(4);
        session.Shown.Snapshot.Time.ShouldBe(2);

        // The same paths rescaled (LAB08-4): no step is computed again.
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.Target <= computation.Ready);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));

        // S0, sigma and nu morph too.
        session.ApplyParameter(Lab08.InitialPriceId, 50).Transition.ShouldBe(Transition.Morph);
        session.ApplyParameter(Lab08.VolatilityId, 5).Transition.ShouldBe(Transition.Morph);
        session.ApplyParameter(Lab08.DriftId, -10).Transition.ShouldBe(Transition.Morph);
    }

    [Fact]
    public void StepsChange_CrossFadesAndClampsProgress()
    {
        var session = Lab08Session.Open(En, "steps=100&paths=20&t=100");

        session.ApplyParameter(Lab08.StepsId, 50).Transition.ShouldBe(Transition.CrossFade);

        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.Playback.Max.ShouldBe(50);
        session.Playback.Progress.ShouldBe(50);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Shown!.Snapshot.Progress.ShouldBe(50);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));

        session.ApplyParameter(Lab08.StepsId, 75).Transition.ShouldBe(Transition.CrossFade);

        session.Playback.Max.ShouldBe(75);
        session.Playback.Progress.ShouldBe(50);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
    }

    [Fact]
    public void PathsChange_Grows()
    {
        var session = Lab08Session.Open(En, "steps=100&paths=20&t=50");

        session.ApplyParameter(Lab08.PathsId, 50).Transition.ShouldBe(Transition.Grow);
        session.ApplyParameter(Lab08.PathsId, 10).Transition.ShouldBe(Transition.Grow);

        session.TakePendingTransition().ShouldBe(Transition.Grow);
        session.Shown!.Snapshot.Paths.ShouldBe(10);
        session.Playback.Progress.ShouldBe(50);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void GbmAndIncrementsToggle_RedrawWithoutTransition()
    {
        var computation = new WatchedComputation();
        var session = Lab08Session.Open(En, "steps=100&paths=20&t=50", computation);
        var fills = computation.FillRequests.Count;

        var gbm = session.ApplyParameter(Lab08.GbmId, Lab08.On);
        var increments = session.ApplyParameter(Lab08.IncrementsId, Lab08.On);

        gbm.Applied.ShouldBeTrue();
        gbm.Transition.ShouldBe(Transition.None);
        increments.Applied.ShouldBeTrue();
        increments.Transition.ShouldBe(Transition.None);
        session.TakePendingTransition().ShouldBe(Transition.None);
        session.Shown!.Parameters.ShowGbm.ShouldBeTrue();
        session.Shown.Parameters.ShowIncrements.ShouldBeTrue();
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.Target <= computation.Ready);

        session.ApplyParameter(Lab08.GbmId, Lab08.Off).Transition.ShouldBe(Transition.None);
        session.Shown!.Parameters.ShowGbm.ShouldBeFalse();
    }

    [Fact]
    public void SeedChange_CrossFadesAndKeepsProgress()
    {
        var session = Lab08Session.Open(En, "steps=100&paths=20&t=50");

        var seed = session.ApplySeed(FakeNewSeed(0x12345678));

        seed.Transition.ShouldBe(Transition.CrossFade);
        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.Seed.ShouldBe(new Seed(0x12345678));
        session.Playback.Progress.ShouldBe(50);
        session.Shown!.Snapshot.Progress.ShouldBe(50);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void Reopen_ClearsHeldAxes()
    {
        var session = Lab08Session.Open(En, Small);
        session.ApplyParameter(Lab08.VolatilityId, 30, drag: true);
        session.HeldAxes.ShouldNotBeNull();

        session.Reopen("sigma=30&steps=50&paths=20").ShouldBeTrue();

        session.HeldAxes.ShouldBeNull();
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void StepsAndPathsDrag_Hold()
    {
        var computation = new WatchedComputation();
        var session = Lab08Session.Open(En, "steps=20&paths=50&t=20", computation);
        var policy = SmallPolicy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var before = session.Shown;
        var timestampMs = 0.0;

        foreach (var k in new[] { 50, 100 })
        {
            var change = session.ApplyParameter(Lab08.StepsId, k, drag: true);
            session.Playback.Seek(k);

            change.Transition.ShouldBe(Transition.None);
            session.IsContinuousMove.ShouldBeFalse();
            session.Change.ShouldBe(FillChange.Held);
            session.HeldAxes.ShouldBeNull();
            session.Refresh(policy, timestampMs += 16).View.ShouldBe(FillView.Hold);
            session.Shown.ShouldBeSameAs(before);

            // The rung is drawn once it is ready, while the drag goes on.
            FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
            session.Change.ShouldBe(FillChange.Held);
            session.Shown!.Parameters.Steps.ShouldBe(k);
            session.Shown.Snapshot.Progress.ShouldBe(k);
            ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
            before = session.Shown;
        }

        // M items per step (R2): a hold frame fills at most 20 steps of 50 paths.
        computation.FillRequests.Skip(1).ShouldAllBe(request => request.MaxItems <= 1_000);
        session.DragEnd().ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Discrete);

        // An M drag holds the same way.
        session.ApplyParameter(Lab08.PathsId, 10, drag: false);
        session.Refresh(policy, timestampMs += 16).View.ShouldBe(FillView.Final);
        before = session.Shown;

        session.ApplyParameter(Lab08.PathsId, 50, drag: true).Transition.ShouldBe(Transition.None);

        session.IsContinuousMove.ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Held);
        session.HeldAxes.ShouldBeNull();
        session.Refresh(policy, timestampMs += 16).View.ShouldBe(FillView.Hold);
        session.Shown.ShouldBeSameAs(before);
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
        session.Shown!.Snapshot.Paths.ShouldBe(50);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void Playback_OneX_AddsTwelveAndAHalfStepsPerSecond()
    {
        var session = Lab08Session.Open(En, "steps=100&paths=10");
        session.Playback.Speed.ShouldBe(1);
        session.Playback.Play().ShouldBeTrue();

        var added = session.Advance(0);
        for (var timestampMs = 10.0; timestampMs <= 2_000; timestampMs += 10)
        {
            added += session.Advance(timestampMs);
        }

        Lab08Session.StepsPerSecond.ShouldBe(12.5);
        added.ShouldBe(25);
        session.Playback.Progress.ShouldBe(25);
    }

    [Fact]
    public void Preset_SetsTheFourModelValuesKeepsSizesSeedAndProgress()
    {
        var session = Lab08Session.Open(En, "s=0000abcd&s0=50&sigma=10&nu=5&horizon=2&steps=100&paths=30&gbm=on&t=60");

        var change = session.ApplyPreset("drift-up");

        change.Transition.ShouldBe(Transition.Morph);
        session.Parameters.ShouldBe(new Lab08Parameters(100, 20, 20, 1, 100, 30, true, false));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(60);
    }

    [Fact]
    public void TryThis_End_SetsProgressToNewSteps()
    {
        var session = Lab08Session.Open(En, "steps=100&paths=20&t=10");

        session.ApplyTryThis("try-one-path").Applied.ShouldBeTrue();

        session.Parameters.ShouldBe(new Lab08Parameters(100, 20, 0, 1, 250, 1, false, false));
        session.Playback.Max.ShouldBe(250);
        session.Playback.Progress.ShouldBe(250);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Playback.State.ShouldNotBe(PlaybackState.Playing);
    }

    [Fact]
    public void TypedValue_OutOfRange_IsRefusedKeepingLastValid()
    {
        var session = Lab08Session.Open(En, "s0=80&sigma=10&steps=100&paths=20");

        var initialPrice = session.ApplyTypedValue(Lab08.InitialPriceId, "-1");
        var volatility = session.ApplyTypedValue(Lab08.VolatilityId, "0");
        var horizon = session.ApplyTypedValue(Lab08.HorizonId, "6");
        var steps = session.ApplyTypedValue(Lab08.StepsId, "5");
        var paths = session.ApplyTypedValue(Lab08.PathsId, "2.5");
        var unparsed = session.ApplyTypedValue(Lab08.VolatilityId, "abc");

        initialPrice.Applied.ShouldBeFalse();
        initialPrice.Message.ShouldBe(En.Lab.RangeMessage("S₀", 0, 200));
        volatility.Applied.ShouldBeFalse();
        volatility.Message.ShouldBe(En.Lab.RangeMessage("σ", 0.5, 50));
        horizon.Applied.ShouldBeFalse();
        horizon.Message.ShouldBe(En.Lab.RangeMessage("T", 0.1, 5));
        steps.Applied.ShouldBeFalse();
        steps.Message.ShouldBe(En.Lab.WholeNumberMessage("K", 10, 1_000));
        paths.Applied.ShouldBeFalse();
        paths.Message.ShouldBe(En.Lab.WholeNumberMessage("M", 1, 5_000));
        unparsed.Applied.ShouldBeFalse();
        unparsed.Message.ShouldBe(En.Lab.NumberMessage("σ", 0.5, 50));
        session.Parameters.ShouldBe(new Lab08Parameters(80, 10, 0, 1, 100, 20, false, false));
    }

    [Fact]
    public void WorkWarning_AboveLevel_IsShown()
    {
        var session = Lab08Session.Open(En, AboveLevel, workWarningLevel: Level);

        session.WorkTotal.ShouldBe(41L * 50);
        session.WorkTotal.ShouldBeGreaterThan(Level);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.WorkWarning.ShouldBe(En.Lab08.WorkWarning(41, 50));

        // At the level, and at the defaults with the real level, there is none.
        var atLevel = Lab08Session.Open(En, AtLevel, workWarningLevel: Level);
        atLevel.ShowsWorkWarning.ShouldBeFalse();
        atLevel.WorkWarning.ShouldBeNull();
        var byDefault = Lab08Session.Open(En, null);
        byDefault.WorkWarningLevel.ShouldBe(Lab08.WorkWarningLevel);
        byDefault.WorkWarning.ShouldBeNull();
    }

    [Fact]
    public void CanonicalQuery_IsLabLinkFormatOfCurrentState()
    {
        var session = Lab08Session.Open(En, "s=0badcafe&sigma=12.5&horizon=0.5&steps=100&paths=20&incr=on&t=10");

        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab08.Definition, session.Values, session.Seed, 10));
        session.CanonicalQuery.ShouldBe("v=1&s=0badcafe&sigma=12.5&horizon=0.5&steps=100&paths=20&incr=on&t=10");
    }

    [Fact]
    public void ShareUrl_IsAbsoluteLab08Link()
    {
        var session = Lab08Session.Open(En, "s=12345678&steps=100&paths=20&t=70");

        session.ShareUrl(BaseUri).ShouldBe(
            "https://quant.example/labs/bachelier-and-brownian-motion?v=1&s=12345678&steps=100&paths=20&t=70");
        session.ShareUrl("https://quant.example").ShouldBe(session.ShareUrl(BaseUri));
    }

    [Fact]
    public void ComputationError_SetsFailedAndKeepsLastSnapshot()
    {
        var computation = new WatchedComputation();
        var session = Lab08Session.Open(En, "steps=100&paths=20&t=50", computation);
        var last = session.Complete;
        computation.ThrowOnFill = true;

        session.ApplyParameter(Lab08.PathsId, 30);

        session.Complete.ShouldBeSameAs(last);
        session.Shown.ShouldBeSameAs(last);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab08Session.ComputationErrorReason);
        session.Playback.Progress.ShouldBe(50);
        session.IsPartial.ShouldBeTrue();
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void ItemsPerUnit_IsPaths()
    {
        var computation = new WatchedComputation();
        var session = Lab08Session.Open(En, "steps=100&paths=30&t=100", computation);
        session.ApplySeed(FakeNewSeed(3));

        // 100 steps x 30 paths = 3 000 items, below the hold cap: the plan's cap is the remaining items.
        session.Refresh(Policy(), 0).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((100, 3_000));

        session.ApplyParameter(Lab08.PathsId, 50);
        session.ApplySeed(FakeNewSeed(4));
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((100, 5_000));
    }

    [Fact]
    public void Caps_AreTheDecidedValuesAndHoldOneStepOfMaxPaths()
    {
        var maxPaths = (int)Lab08.Definition.Parameter(Lab08.PathsId).Max;

        maxPaths.ShouldBe(5_000);
        Lab08Session.PreviewItemsPerFrame.ShouldBe(10_000);
        Lab08Session.HoldItemsPerFrame.ShouldBe(50_000);
        Lab08Session.RefillItemsPerFrame.ShouldBe(Lab08Session.HoldItemsPerFrame);
        Lab08Session.HoldItemsPerFrame.ShouldBeGreaterThanOrEqualTo(maxPaths);
        Lab08Session.PreviewItemsPerFrame.ShouldBeGreaterThanOrEqualTo(maxPaths);
    }

    [Fact]
    public void ModelDrag_WhileFilling_GetsProvisionalFrames()
    {
        var computation = new WatchedComputation();
        var session = Lab08Session.Open(En, Small, computation);
        var policy = SmallPolicy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);

        // A seed change refills; a sigma drag starts before any step of the new seed is ready.
        session.ApplySeed(FakeNewSeed(5));
        session.ApplyParameter(Lab08.VolatilityId, 25, drag: true);
        var fill = session.Refresh(policy, 16);

        fill.View.ShouldBe(FillView.Provisional);
        session.IsProvisional.ShouldBeTrue();
        session.Prefix.ShouldBe(10);
        session.Shown!.Parameters.Volatility.ShouldBe(25);
        session.Shown.Snapshot.Progress.ShouldBe(100);

        // The fill stalls at the preview cap until the release (D5c): ready x M reached 500 items.
        var fills = computation.FillRequests.Count;
        session.Refresh(policy, 32).View.ShouldBe(FillView.Provisional);
        session.Refresh(policy, 40).View.ShouldBe(FillView.Provisional);
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems == 0);
        session.Prefix.ShouldBe(10);
        computation.Ready.ShouldBe(10);

        // The release refills with the refill cap, 2 000 items: 40 steps of 50 paths.
        session.DragEnd().ShouldBeTrue();
        session.Change.ShouldBe(FillChange.AfterMove);
        session.Refresh(policy, 48);
        computation.FillRequests[^1].MaxItems.ShouldBe(2_000);
        var timestampMs = 48.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
        session.IsProvisional.ShouldBeFalse();
        ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));
    }

    // The default computation, watched: every fill request, failures on demand, and an optional
    // limit on the steps one fill adds, so a small run takes several frames to fill.
    internal sealed class WatchedComputation : ILab08Computation
    {
        private readonly Lab08RunComputation _inner = new();

        public bool ThrowOnFill { get; set; }

        public int? MaxStepsPerFill { get; set; }

        public int Retargets { get; private set; }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab08Parameters parameters, Seed seed)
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

            var limited = MaxStepsPerFill is { } most ? Math.Min(target, _inner.Ready + most) : target;
            return _inner.Fill(limited, maxItems);
        }

        public Lab08Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab08Snapshot Provisional(int progress) => _inner.Provisional(progress);

        public double Brownian(int path, int step) => _inner.Brownian(path, step);

        public Estimate BrownianMeanAt(int step) => _inner.BrownianMeanAt(step);

        public Estimate BrownianVarianceAt(int step) => _inner.BrownianVarianceAt(step);
    }
}
