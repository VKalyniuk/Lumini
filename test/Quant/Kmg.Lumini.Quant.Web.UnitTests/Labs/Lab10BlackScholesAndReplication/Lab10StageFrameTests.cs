using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB10's per-frame step (spec Q-035, task 5): the kind per tab (layout v11, kinds 10 and 11), the
// tab switch's cross-fade to the target kind, the first complete frame above the level (DEC-54)
// and the measure leads of the summary and the announcement (rule 9, DEC-315); spec Q-036, task 5:
// kind 12 on Hedging planned at M x HedgeItemWeight items per step, the prefix axes' morph (rule
// 6(2)), the rebalancing switch's one morph (rule 1) and the hold cap against the largest M. Sizes stay small (N <= 200, M <= 10, T <= 0.25);
// the above-level state is reached through an injected level.
public class Lab10StageFrameTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // A small complete Monte Carlo run.
    private const string SmallMonteCarlo = "tab=monte-carlo&paths=200&t=200";

    private sealed class Recorder
    {
        public List<(double[] Geometry, int[] Layout, Transition Transition)> Draws { get; } = [];

        // The views are valid only during the call (spec Q-009, rule 24): keep copies.
        public void Draw(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout, Transition transition) =>
            Draws.Add((geometry.ToArray(), layout.ToArray(), transition));
    }

    private static (Lab10StageFrame Frame, Recorder Recorder) Started(string? query)
    {
        var frame = new Lab10StageFrame(Lab10Session.Open(En, query));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);
        return (frame, recorder);
    }

    // Frames 16 ms apart until the frame shows the final result (at most limit frames); returns it.
    private static LabStageFrameResult StepUntilFinal(Lab10StageFrame frame, Recorder recorder, ref double timestampMs, int limit = 200)
    {
        for (var i = 0; i < limit; i++)
        {
            timestampMs += 16;
            var result = frame.Step(timestampMs, StageEnvironment.None, recorder.Draw);
            if (result.View == FillView.Final)
            {
                return result;
            }
        }

        throw new ShouldAssertException($"No final frame within {limit} frames.");
    }

    private static int FlagsOf((double[] Geometry, int[] Layout, Transition Transition) draw, int index) => draw.Layout[index];

    [Fact]
    public void Step_PriceTab_PacksKindTen()
    {
        var (frame, recorder) = Started(null);

        var draw = recorder.Draws.ShouldHaveSingleItem();
        draw.Layout[StageLayout.VersionIndex].ShouldBe(StageLayout.Version);
        draw.Layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindOptionValue);
        draw.Layout[StageLayout.OptionValueCurvePointCountIndex].ShouldBe(Lab10PriceChartModel.CurvePointCount);
        (FlagsOf(draw, StageLayout.OptionValueFlagsIndex) & StageLayout.OptionValueFlagNoData).ShouldBe(0);
        draw.Transition.ShouldBe(Transition.None);
        frame.Model.ShouldNotBeNull().Tab.ShouldBe(Lab10Tab.Price);

        // The Price tab is one item: every frame is final, and the next draws nothing.
        var next = frame.Step(16, StageEnvironment.None, recorder.Draw);
        next.View.ShouldBe(FillView.Final);
        next.Drew.ShouldBeFalse();
        next.KeepRunning.ShouldBeFalse();
    }

    [Fact]
    public void Step_MonteCarloTab_PacksKindEleven()
    {
        var (frame, recorder) = Started(SmallMonteCarlo);

        var draw = recorder.Draws.ShouldHaveSingleItem();
        draw.Layout[StageLayout.VersionIndex].ShouldBe(StageLayout.Version);
        draw.Layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindMonteCarloPricing);
        draw.Layout[StageLayout.PrefixIndex].ShouldBe(200);
        draw.Layout[StageLayout.MonteCarloPricingPathsIndex].ShouldBe(200);
        draw.Layout[StageLayout.MonteCarloPricingTracePointCountIndex].ShouldBeGreaterThan(0);
        (FlagsOf(draw, StageLayout.MonteCarloPricingFlagsIndex) & StageLayout.MonteCarloPricingFlagNoData).ShouldBe(0);
        frame.Model.ShouldNotBeNull().Tab.ShouldBe(Lab10Tab.MonteCarlo);
        frame.Session.Ready.ShouldBe(200);
    }

    [Fact]
    public void Step_TabSwitch_PacksTargetKindWithCrossFade()
    {
        var (frame, recorder) = Started("paths=200");
        recorder.Draws[^1].Layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindOptionValue);
        recorder.Draws.Clear();

        frame.Session.ApplyParameter(Lab10.TabId, (int)Lab10Tab.MonteCarlo).Transition.ShouldBe(Transition.CrossFade);
        var timestampMs = 0.0;
        var final = StepUntilFinal(frame, recorder, ref timestampMs);

        // The incoming tab opens at 0 and ready (rule 4): the convergence chart with its band and
        // price line, no trace and no bars, drawn once with the cross-fade.
        final.Drew.ShouldBeTrue();
        var toMonteCarlo = recorder.Draws.ShouldHaveSingleItem();
        toMonteCarlo.Transition.ShouldBe(Transition.CrossFade);
        toMonteCarlo.Layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindMonteCarloPricing);
        toMonteCarlo.Layout[StageLayout.PrefixIndex].ShouldBe(0);
        (FlagsOf(toMonteCarlo, StageLayout.MonteCarloPricingFlagsIndex) & StageLayout.MonteCarloPricingFlagPathsZero)
            .ShouldBe(StageLayout.MonteCarloPricingFlagPathsZero);

        recorder.Draws.Clear();
        frame.Session.ApplyParameter(Lab10.TabId, (int)Lab10Tab.Price).Transition.ShouldBe(Transition.CrossFade);
        StepUntilFinal(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();

        var toPrice = recorder.Draws.ShouldHaveSingleItem();
        toPrice.Transition.ShouldBe(Transition.CrossFade);
        toPrice.Layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindOptionValue);
    }

    [Fact]
    public void Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph()
    {
        // The injected level puts N = 201 above it; 50 paths a fill take several frames.
        var session = Lab10Session.Open(En, "tab=monte-carlo&paths=201&t=201",
            new Lab10SessionTests.WatchedComputation { MaxPathsPerFill = 50 },
            workWarningLevel: 200);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.ApplyParameter(Lab10.VolatilityId, 0.3).Transition.ShouldBe(Transition.Morph);
        var frame = new Lab10StageFrame(session);
        var recorder = new Recorder();

        // Before any result: the DEC-54 model without the caption, NoData set, no trace, drawn once.
        var first = frame.Step(0, StageEnvironment.None, recorder.Draw);
        first.Drew.ShouldBeTrue();
        first.KeepRunning.ShouldBeTrue();
        session.HasResult.ShouldBeFalse();
        var notComputed = recorder.Draws.ShouldHaveSingleItem();
        notComputed.Transition.ShouldBe(Transition.None);
        notComputed.Layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindMonteCarloPricing);
        var flags = FlagsOf(notComputed, StageLayout.MonteCarloPricingFlagsIndex);
        (flags & StageLayout.MonteCarloPricingFlagNoData).ShouldBe(StageLayout.MonteCarloPricingFlagNoData);
        (flags & StageLayout.MonteCarloPricingFlagHasCaption).ShouldBe(0);
        notComputed.Layout[StageLayout.MonteCarloPricingTracePointCountIndex].ShouldBe(0);

        var timestampMs = 0.0;
        var final = StepUntilFinal(frame, recorder, ref timestampMs);

        final.Drew.ShouldBeTrue();
        final.ShownChanged.ShouldBeTrue();
        session.HasResult.ShouldBeTrue();
        var last = recorder.Draws[^1];
        last.Transition.ShouldBe(Transition.None);
        last.Layout[StageLayout.PrefixIndex].ShouldBe(201);
        last.Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
        (FlagsOf(last, StageLayout.MonteCarloPricingFlagsIndex)
            & (StageLayout.MonteCarloPricingFlagNoData | StageLayout.MonteCarloPricingFlagHasCaption)).ShouldBe(0);
    }

    [Fact]
    public void Step_HedgingTab_PacksKindTwelveWithPathsAsItemsPerUnit()
    {
        // Above an injected hedge level (10 x 63 > 100), so the frames fill: each fill asks for
        // M x HedgeItemWeight items per step it still needs (R2).
        var computation = new Lab10SessionTests.WatchedComputation();
        var session = Lab10Session.Open(
            En, "tab=hedging&hpaths=10&maturity=0.25&t=63", computation, hedgeWorkWarningLevel: 100);
        var frame = new Lab10StageFrame(session);
        var recorder = new Recorder();
        var timestampMs = 0.0;

        StepUntilFinal(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();

        var request = computation.FillRequests.ShouldHaveSingleItem();
        request.Target.ShouldBe(63);
        request.MaxItems.ShouldBe(63 * 10 * Lab10Session.HedgeItemWeight);
        var draw = recorder.Draws[^1];
        draw.Layout[StageLayout.VersionIndex].ShouldBe(StageLayout.Version);
        draw.Layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindHedge);
        draw.Layout[StageLayout.HedgeStepsIndex].ShouldBe(63);
        draw.Layout[StageLayout.HedgePathsIndex].ShouldBe(10);
        draw.Layout[StageLayout.PrefixIndex].ShouldBe(63);
        (FlagsOf(draw, StageLayout.HedgeFlagsIndex) & (StageLayout.HedgeFlagNoData | StageLayout.HedgeFlagDisabled)).ShouldBe(0);
        frame.Model.ShouldNotBeNull().Tab.ShouldBe(Lab10Tab.Hedging);
    }

    [Fact]
    public void Frame_ReadyGrowsWhilePaused_RedrawsOnceWithMorph()
    {
        // Paused at step 1 above an injected level, filling 4 steps a frame towards n = 63: the
        // first complete frame draws without a morph (DEC-54); then, while the shown result stays,
        // a frame whose Ready widened the price or value y draws once with a morph (rule 6(2)), a
        // frame whose axes did not move draws nothing, and once filled nothing more is drawn.
        var computation = new Lab10SessionTests.WatchedComputation { MaxPathsPerFill = 4 };
        var session = Lab10Session.Open(
            En, "tab=hedging&hpaths=10&maturity=0.25&sigma=0.8&t=1", computation, hedgeWorkWarningLevel: 100);
        var frame = new Lab10StageFrame(session);
        var recorder = new Recorder();
        var timestampMs = 0.0;
        StepUntilFinal(frame, recorder, ref timestampMs);
        recorder.Draws[^1].Transition.ShouldBe(Transition.None);
        var shown = session.Shown;
        recorder.Draws.Clear();

        var morphs = 0;
        while (session.Ready < 63)
        {
            var before = recorder.Draws.Count;
            timestampMs += 16;
            var step = frame.Step(timestampMs, StageEnvironment.None, recorder.Draw);
            step.View.ShouldBe(FillView.Final);
            session.Shown.ShouldBeSameAs(shown);
            (recorder.Draws.Count - before).ShouldBeLessThanOrEqualTo(1);
            if (recorder.Draws.Count > before)
            {
                var draw = recorder.Draws[^1];
                draw.Transition.ShouldBe(Transition.Morph);
                draw.Layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindHedge);
                draw.Layout[StageLayout.PrefixIndex].ShouldBe(1);
                morphs++;
            }
        }

        morphs.ShouldBeGreaterThan(0);
        recorder.Draws.Count.ShouldBe(morphs);

        // Filled: Ready no longer changes, so nothing is redrawn.
        timestampMs += 16;
        var idle = frame.Step(timestampMs, StageEnvironment.None, recorder.Draw);
        idle.Drew.ShouldBeFalse();
        idle.KeepRunning.ShouldBeFalse();
    }

    [Fact]
    public void Step_RebalancingSwitch_DrawsOneMorphAndFillsNothing()
    {
        // Spec Q-036, rule 1 and review round 1, P2: over a complete run a rebalancing switch fills
        // nothing and draws once, with a morph; no prefix morph follows it and the frames stop.
        var computation = new Lab10SessionTests.WatchedComputation();
        var session = Lab10Session.Open(En, "tab=hedging&hpaths=10&maturity=0.25&t=63", computation);
        var frame = new Lab10StageFrame(session);
        var recorder = new Recorder();
        var timestampMs = 0.0;
        StepUntilFinal(frame, recorder, ref timestampMs);
        session.Ready.ShouldBe(63);
        var filled = computation.ItemsFilled;
        recorder.Draws.Clear();

        session.ApplyParameter(Lab10.RebalancingId, (int)Lab10Rebalancing.Daily).Transition.ShouldBe(Transition.Morph);
        LabStageFrameResult last = default;
        for (var i = 0; i < 10; i++)
        {
            timestampMs += 16;
            last = frame.Step(timestampMs, StageEnvironment.None, recorder.Draw);
        }

        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.Morph);
        recorder.Draws[0].Layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindHedge);
        computation.ItemsFilled.ShouldBe(filled);
        last.KeepRunning.ShouldBeFalse();
    }

    [Fact]
    public void Policy_HoldCapAtLeastLargestHedgePaths()
    {
        // A hold or refill frame must fill at least one Hedging step of the largest M, else Fill
        // makes no progress (rule 2).
        var largest = (int)Lab10Controls.HedgePathsLadder.Max();
        largest.ShouldBe(2_000);
        Lab10.Definition.Parameter(Lab10.HedgePathsId).Max.ShouldBe(largest);
        Lab10Session.HoldItemsPerFrame.ShouldBeGreaterThanOrEqualTo(largest * Lab10Session.HedgeItemWeight);
        Lab10Session.RefillItemsPerFrame.ShouldBeGreaterThanOrEqualTo(largest * Lab10Session.HedgeItemWeight);
    }

    [Fact]
    public void Summary_LeadsWithMeasureAndAnnouncesOnlyOnChange()
    {
        // The summary always leads with the measure: under Q on Price, the measure's on Monte Carlo
        // (with or without a snapshot).
        var price = Lab10Session.Open(En, null);
        Lab10StageFrame.Summary(price.Shown!.Snapshot, price.Parameters, En.Lab10).ShouldStartWith(En.Lab.UnderQ);
        var underQ = Lab10Session.Open(En, "tab=monte-carlo&paths=200&t=200");
        Lab10StageFrame.Summary(underQ.Shown!.Snapshot, underQ.Parameters, En.Lab10).ShouldStartWith(En.Lab.UnderQ);
        var underP = Lab10Session.Open(En, "tab=monte-carlo&paths=200&measure=p&t=200");
        Lab10StageFrame.Summary(underP.Shown!.Snapshot, underP.Parameters, En.Lab10).ShouldStartWith(En.Lab.UnderP);
        Lab10StageFrame.Summary(null, underP.Parameters, En.Lab10).ShouldBe(En.Lab10.MonteCarloAboveLevelSummary(underP.Parameters));

        // The announcement: the first is not led, the same measure is not led, a change is - also a
        // switch from Monte Carlo under P to Price.
        var frame = new Lab10StageFrame(underQ);
        var q = underQ.Shown.Snapshot;
        var p = underP.Shown.Snapshot;
        frame.Announcement(q, underQ.Parameters, En.Lab10).ShouldBe(
            En.Lab10.MonteCarloAnnouncement(q.MonteCarlo!, Lab10Measure.Q, 200, lead: false));
        frame.Announcement(q, underQ.Parameters, En.Lab10).ShouldNotStartWith(En.Lab.UnderQ);
        frame.Announcement(p, underP.Parameters, En.Lab10).ShouldBe(
            En.Lab10.MonteCarloAnnouncement(p.MonteCarlo!, Lab10Measure.P, 200, lead: true));
        frame.Announcement(p, underP.Parameters, En.Lab10).ShouldNotStartWith(En.Lab.UnderP);
        frame.Announcement(price.Shown.Snapshot, price.Parameters, En.Lab10).ShouldBe(
            En.Lab10.PriceAnnouncement(price.Shown.Snapshot.Pricing, lead: true));
        frame.Announcement(price.Shown.Snapshot, price.Parameters, En.Lab10).ShouldNotStartWith(En.Lab.UnderQ);
    }
}
