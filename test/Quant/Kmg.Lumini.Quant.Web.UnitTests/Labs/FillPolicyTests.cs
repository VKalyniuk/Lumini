using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// Per-frame fill caps and the final, provisional, hold and updating views (spec Q-009, rules 7, 9, 10).
// Plan takes the ready count before the fill; View takes the ready count the run reports after it.
public class FillPolicyTests
{
    private const int PreviewCap = 10_000;
    private const int HoldCap = 2_000;
    private const int RefillCap = 6_000;
    private const int Max = 100_000;

    private static FillPolicy NewPolicy() => new(PreviewCap, HoldCap, RefillCap);

    [Fact]
    public void Frame_Provisional_FillsAtMostPreviewItemsPerFrame()
    {
        var policy = NewPolicy();
        policy.View(readyAfterFill: 2_000, Max, progress: Max, FillChange.Discrete, 0);

        var plan = policy.Plan(ready: 2_000, Max, progress: Max, FillChange.Continuous);

        plan.ShouldBe(new FillPlan(Max, PreviewCap));
        policy.HoldStartMs.ShouldBe(0); // Plan changes no state: only View ends the hold
    }

    [Fact]
    public void Frame_Hold_FillsAtMostHoldItemsPerFrame()
    {
        var policy = NewPolicy();

        policy.Plan(ready: 0, Max, progress: Max, FillChange.Discrete).ShouldBe(new FillPlan(Max, HoldCap));
        policy.Plan(ready: 2_000, Max, progress: Max, FillChange.Held).ShouldBe(new FillPlan(Max, HoldCap));
    }

    [Fact]
    public void Frame_FillsUpToProgressBeforeMax()
    {
        var policy = NewPolicy();

        // Behind the progress: the target is the progress, and the frame stops there.
        policy.Plan(ready: 2_500, Max, progress: 3_000, FillChange.Discrete).ShouldBe(new FillPlan(3_000, 500));

        // At the progress: on towards the maximum, with the hold cap, even during a continuous move.
        policy.Plan(ready: 3_000, Max, progress: 3_000, FillChange.Continuous).ShouldBe(new FillPlan(Max, HoldCap));

        // Complete: nothing left to fill.
        policy.Plan(ready: Max, Max, progress: 3_000, FillChange.Discrete).ShouldBe(new FillPlan(Max, 0));
    }

    [Fact]
    public void Plan_ContinuousPrefixDrawn_FillsNothing()
    {
        // Task 15a: one preview cap is drawn for the current inputs; the next input would discard more.
        var policy = NewPolicy();

        policy.Plan(ready: PreviewCap, Max, progress: Max, FillChange.Continuous).ShouldBe(new FillPlan(Max, 0));
        policy.Plan(ready: PreviewCap + 1, Max, progress: 50_000, FillChange.Continuous).ShouldBe(new FillPlan(50_000, 0));
    }

    [Fact]
    public void Plan_ContinuousBelowPreviewCap_FillsPreviewCap()
    {
        var policy = NewPolicy();

        policy.Plan(ready: 0, Max, progress: Max, FillChange.Continuous).ShouldBe(new FillPlan(Max, PreviewCap));
        policy.Plan(ready: PreviewCap - 1, Max, progress: Max, FillChange.Continuous).ShouldBe(new FillPlan(Max, PreviewCap));
    }

    [Fact]
    public void Plan_HeldAfterRelease_FillsHoldCap()
    {
        // The release ends the move: the fill goes on at the hold cap from the drawn prefix.
        var policy = NewPolicy();

        policy.Plan(ready: PreviewCap, Max, progress: Max, FillChange.Discrete).ShouldBe(new FillPlan(Max, HoldCap));
        policy.Plan(ready: PreviewCap, Max, progress: Max, FillChange.Held).ShouldBe(new FillPlan(Max, HoldCap));
    }

    [Fact]
    public void Frame_DefaultSize_IsNeverProvisional()
    {
        // LAB01's default n = 5 000: a continuous move fills completely in one frame.
        var policy = NewPolicy();

        var plan = policy.Plan(ready: 0, max: 5_000, progress: 5_000, FillChange.Continuous);
        var readyAfterFill = plan.ItemCap;

        plan.ShouldBe(new FillPlan(5_000, 5_000));
        policy.View(readyAfterFill, max: 5_000, progress: 5_000, FillChange.Continuous, 0).ShouldBe(FillView.Final);
    }

    [Fact]
    public void Frame_ContinuousMoveIncomplete_IsProvisional()
    {
        var policy = NewPolicy();

        policy.View(readyAfterFill: 10_000, Max, progress: 20_000, FillChange.Continuous, 0).ShouldBe(FillView.Provisional);
        policy.HoldStartMs.ShouldBeNull();
    }

    [Fact]
    public void Frame_DiscreteChangeIncomplete_HoldsLastComplete()
    {
        var policy = NewPolicy();

        policy.View(readyAfterFill: 2_000, Max, progress: 20_000, FillChange.Discrete, 0).ShouldBe(FillView.Hold);
        policy.HoldStartMs.ShouldBe(0);
    }

    [Fact]
    public void Frame_PlaybackStepScrub_NeverProvisional()
    {
        var policy = NewPolicy();

        // Playback, Step, Restart, Run to end and the scrubber all report a held change.
        policy.Plan(ready: 0, Max, progress: Max, FillChange.Held).ItemCap.ShouldBe(HoldCap);
        policy.View(readyAfterFill: 2_000, Max, progress: Max, FillChange.Held, 0).ShouldBe(FillView.Hold);
        policy.View(readyAfterFill: 4_000, Max, progress: 50_000, FillChange.Held, 16).ShouldBe(FillView.Hold);
    }

    [Fact]
    public void Frame_Complete_IsFinal()
    {
        var policy = NewPolicy();

        policy.View(readyAfterFill: Max, Max, progress: Max, FillChange.Discrete, 0).ShouldBe(FillView.Final);
        policy.View(readyAfterFill: Max, Max, progress: 40_000, FillChange.Continuous, 16).ShouldBe(FillView.Final);
        policy.View(readyAfterFill: 40_000, Max, progress: 40_000, FillChange.Held, 33).ShouldBe(FillView.Final);
        policy.HoldStartMs.ShouldBeNull();
    }

    [Fact]
    public void Frame_HoldPastOneSecond_IsUpdating()
    {
        var policy = NewPolicy();
        policy.View(readyAfterFill: 2_000, Max, progress: Max, FillChange.Discrete, 500).ShouldBe(FillView.Hold);

        policy.View(readyAfterFill: 4_000, Max, progress: Max, FillChange.Discrete, 1_499).ShouldBe(FillView.Hold);
        policy.View(readyAfterFill: 6_000, Max, progress: Max, FillChange.Discrete, 1_500).ShouldBe(FillView.Updating);
        policy.View(readyAfterFill: 8_000, Max, progress: Max, FillChange.Discrete, 1_516).ShouldBe(FillView.Updating);
    }

    [Fact]
    public void Frame_HoldUnderOneSecond_ShowsNoTag()
    {
        var policy = NewPolicy();

        for (int t = 0, ready = HoldCap; t < 1_000; t += 100, ready += HoldCap)
        {
            policy.View(ready, Max, progress: Max, FillChange.Discrete, t).ShouldBe(FillView.Hold);
        }
    }

    [Fact]
    public void Frame_NewerChangeDuringHold_KeepsHoldStart()
    {
        var policy = NewPolicy();
        policy.View(readyAfterFill: 2_000, Max, progress: Max, FillChange.Discrete, 0);

        // A newer change at 600 ms resets the run; the hold keeps its start.
        policy.View(readyAfterFill: 2_000, Max, progress: Max, FillChange.Discrete, 600).ShouldBe(FillView.Hold);

        policy.HoldStartMs.ShouldBe(0);
        policy.View(readyAfterFill: 4_000, Max, progress: Max, FillChange.Discrete, 1_000).ShouldBe(FillView.Updating);
    }

    [Fact]
    public void Frame_DragDuringHold_EndsHoldAndIsProvisional()
    {
        var policy = NewPolicy();
        policy.View(readyAfterFill: 2_000, Max, progress: Max, FillChange.Discrete, 0);
        policy.View(readyAfterFill: 4_000, Max, progress: Max, FillChange.Discrete, 1_200).ShouldBe(FillView.Updating);

        policy.View(readyAfterFill: 10_000, Max, progress: Max, FillChange.Continuous, 1_216).ShouldBe(FillView.Provisional);

        policy.HoldStartMs.ShouldBeNull();
    }

    [Fact]
    public void Frame_AfterHoldEnds_NextHoldStartsAfresh()
    {
        var policy = NewPolicy();
        policy.View(readyAfterFill: 2_000, Max, progress: Max, FillChange.Discrete, 0);
        policy.View(readyAfterFill: 4_000, Max, progress: Max, FillChange.Discrete, 1_500).ShouldBe(FillView.Updating);
        policy.View(readyAfterFill: Max, Max, progress: Max, FillChange.Discrete, 5_000).ShouldBe(FillView.Final);

        // A new change at 6 s: a new hold, timed from its own first stale frame.
        policy.View(readyAfterFill: 2_000, Max, progress: Max, FillChange.Discrete, 6_000).ShouldBe(FillView.Hold);
        policy.HoldStartMs.ShouldBe(6_000);
        policy.View(readyAfterFill: 4_000, Max, progress: Max, FillChange.Discrete, 6_999).ShouldBe(FillView.Hold);
        policy.View(readyAfterFill: 6_000, Max, progress: Max, FillChange.Discrete, 7_000).ShouldBe(FillView.Updating);
    }

    [Fact]
    public void Frame_TransitionStarts_ClearsUpdating()
    {
        var policy = NewPolicy();
        policy.View(readyAfterFill: 2_000, max: 20_000, progress: 20_000, FillChange.Discrete, 0);
        policy.View(readyAfterFill: 18_000, max: 20_000, progress: 20_000, FillChange.Discrete, 1_100).ShouldBe(FillView.Updating);

        // The frame whose fill completes the result is final: the transition starts, the tag goes.
        policy.View(readyAfterFill: 20_000, max: 20_000, progress: 20_000, FillChange.Discrete, 1_116).ShouldBe(FillView.Final);

        policy.HoldStartMs.ShouldBeNull();
    }

    // Task 15b: the refill cap after a continuous move that began on a complete result.
    [Fact]
    public void Plan_AfterMove_FillsAtMostRefillItemsPerFrame()
    {
        var policy = NewPolicy();

        policy.Plan(ready: 0, Max, progress: Max, FillChange.AfterMove).ShouldBe(new FillPlan(Max, RefillCap));
        policy.Plan(ready: 40_000, Max, progress: 40_000, FillChange.AfterMove).ShouldBe(new FillPlan(Max, RefillCap));
        policy.Plan(ready: Max - 1_000, Max, progress: Max, FillChange.AfterMove).ShouldBe(new FillPlan(Max, 1_000));
    }

    [Fact]
    public void Plan_AfterMoveBehindProgress_FillsRefillCapNotPreviewCap()
    {
        // The release left the drawn prefix behind the progress: not provisional any more, so the
        // preview cap (and its stop once one prefix is drawn) no longer applies.
        var policy = NewPolicy();

        policy.Plan(ready: PreviewCap, Max, progress: Max, FillChange.AfterMove).ShouldBe(new FillPlan(Max, RefillCap));
        policy.Plan(ready: 2_000, Max, progress: 50_000, FillChange.AfterMove).ShouldBe(new FillPlan(50_000, RefillCap));
    }

    [Fact]
    public void Plan_Discrete_FillsHoldCapNotRefillCap()
    {
        var policy = NewPolicy();

        policy.Plan(ready: PreviewCap, Max, progress: Max, FillChange.Discrete).ShouldBe(new FillPlan(Max, HoldCap));
        policy.Plan(ready: Max, Max, progress: 30_000, FillChange.Discrete).ShouldBe(new FillPlan(Max, 0));
        policy.Plan(ready: 30_000, Max, progress: 30_000, FillChange.Discrete).ShouldBe(new FillPlan(Max, HoldCap));
    }

    [Fact]
    public void View_AfterMoveIncomplete_HoldsLastComplete()
    {
        var policy = NewPolicy();

        policy.View(readyAfterFill: 6_000, Max, progress: Max, FillChange.AfterMove, 0).ShouldBe(FillView.Hold);
        policy.HoldStartMs.ShouldBe(0);
        policy.View(readyAfterFill: 12_000, Max, progress: Max, FillChange.AfterMove, 1_000).ShouldBe(FillView.Updating);
        policy.View(readyAfterFill: Max, Max, progress: Max, FillChange.AfterMove, 1_016).ShouldBe(FillView.Final);
        policy.HoldStartMs.ShouldBeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Ctor_RefillCapNotPositive_Throws(int refillCap)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => new FillPolicy(PreviewCap, HoldCap, refillCap));
    }

    // Items per progress unit (spec Q-011, task 1): LAB02 fills M items per unit of n.
    private const int ItemsPerUnit = 50;

    [Fact]
    public void Plan_ItemsPerUnit_PreviewStopsAtCapInItems()
    {
        var policy = NewPolicy();

        // 199 units hold 9,950 items: below one preview cap, so the frame fills the preview cap.
        policy.Plan(ready: 199, Max, progress: Max, FillChange.Continuous, ItemsPerUnit).ShouldBe(new FillPlan(Max, PreviewCap));

        // 200 units hold 10,000 items: one preview cap is drawn, so the frame fills nothing.
        policy.Plan(ready: 200, Max, progress: Max, FillChange.Continuous, ItemsPerUnit).ShouldBe(new FillPlan(Max, 0));
    }

    [Fact]
    public void Plan_ItemsPerUnit_ItemCapClampsToRemainingItems()
    {
        var policy = NewPolicy();

        // 10 units left before the progress hold 500 items, under the hold cap.
        policy.Plan(ready: 2_990, Max, progress: 3_000, FillChange.Discrete, ItemsPerUnit).ShouldBe(new FillPlan(3_000, 500));

        // 100 units left hold 5,000 items, over the hold cap.
        policy.Plan(ready: 2_900, Max, progress: 3_000, FillChange.Discrete, ItemsPerUnit).ShouldBe(new FillPlan(3_000, HoldCap));

        // The remaining items overflow an int; the cap still applies.
        policy.Plan(ready: 0, int.MaxValue, progress: int.MaxValue, FillChange.Discrete, ItemsPerUnit).ShouldBe(new FillPlan(int.MaxValue, HoldCap));
    }

    [Fact]
    public void Plan_ItemsPerUnitOne_IsUnchanged()
    {
        var policy = NewPolicy();
        (int Ready, int Progress, FillChange Change)[] cases =
        [
            (2_000, Max, FillChange.Continuous),
            (PreviewCap, Max, FillChange.Continuous),
            (2_500, 3_000, FillChange.Discrete),
            (3_000, 3_000, FillChange.Continuous),
            (Max, 3_000, FillChange.Discrete),
            (0, Max, FillChange.AfterMove),
            (0, Max, FillChange.Held),
        ];

        foreach (var (ready, progress, change) in cases)
        {
            policy.Plan(ready, Max, progress, change, itemsPerUnit: 1).ShouldBe(policy.Plan(ready, Max, progress, change));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Plan_ItemsPerUnitNotPositive_Throws(int itemsPerUnit)
    {
        var policy = NewPolicy();

        Should.Throw<ArgumentOutOfRangeException>(() => policy.Plan(ready: 0, Max, progress: Max, FillChange.Discrete, itemsPerUnit));
    }
}
