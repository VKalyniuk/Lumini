using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The lab-generic control moves (spec Q-011, Lab-generic types): over a ControlSpec and a range,
// with no lab's table behind them.
public class LabControlsTests
{
    // A plain grid: step 0.1, page 1, one decimal, range -10..10.
    private static readonly ControlSpec Grid = new(0.1, 1, 1, null);
    private const double GridMin = -10;
    private const double GridMax = 10;

    // A 1-2-5 ladder: step one rung, page three rungs.
    private static readonly IReadOnlyList<double> Rungs = [1, 2, 5, 10, 20, 50, 100];
    private static readonly ControlSpec Ladder = new(1, 3, 0, Rungs);
    private const double LadderMin = 1;
    private const double LadderMax = 100;

    [Fact]
    public void NextValue_OffGridValue_MovesToNextGridValueInDirection()
    {
        LabControls.NextValue(Grid, GridMin, GridMax, 0.37, "ArrowUp").ShouldBe(0.4);
        LabControls.NextValue(Grid, GridMin, GridMax, 0.37, "ArrowDown").ShouldBe(0.3);
        LabControls.NextValue(Grid, GridMin, GridMax, 0.37, "PageUp").ShouldBe(1.3);
        LabControls.NextValue(Ladder, LadderMin, LadderMax, 3, "ArrowUp").ShouldBe(5);
        LabControls.NextValue(Ladder, LadderMin, LadderMax, 3, "ArrowDown").ShouldBe(2);
        LabControls.NextValue(Ladder, LadderMin, LadderMax, 3, "PageUp").ShouldBe(20);
    }

    [Fact]
    public void NextValue_OnGrid_MovesByStep()
    {
        LabControls.NextValue(Grid, GridMin, GridMax, 0.3, "ArrowRight").ShouldBe(0.4);
        LabControls.NextValue(Grid, GridMin, GridMax, 0.3, "ArrowLeft").ShouldBe(0.2);
        LabControls.NextValue(Grid, GridMin, GridMax, 0.3, "PageDown").ShouldBe(-0.7);
        LabControls.NextValue(Grid, GridMin, GridMax, 9.95, "PageUp").ShouldBe(GridMax);
        LabControls.NextValue(Ladder, LadderMin, LadderMax, 5, "ArrowUp").ShouldBe(10);
        LabControls.NextValue(Ladder, LadderMin, LadderMax, 100, "ArrowUp").ShouldBe(100);
        LabControls.NextValue(Grid, GridMin, GridMax, 0.3, "Tab").ShouldBeNull();
    }

    [Fact]
    public void NextValue_HomeEnd_GoToRangeEnds()
    {
        LabControls.NextValue(Grid, GridMin, GridMax, 0.3, "Home").ShouldBe(GridMin);
        LabControls.NextValue(Grid, GridMin, GridMax, 0.3, "End").ShouldBe(GridMax);
        LabControls.NextValue(Ladder, LadderMin, LadderMax, 20, "Home").ShouldBe(LadderMin);
        LabControls.NextValue(Ladder, LadderMin, LadderMax, 20, "End").ShouldBe(LadderMax);
    }

    [Fact]
    public void DragValue_SnapsToStep()
    {
        LabControls.DragValue(Grid, GridMin, GridMax, 0.34).ShouldBe(0.3);
        LabControls.DragValue(Grid, GridMin, GridMax, 0.36).ShouldBe(0.4);
        LabControls.DragValue(Grid, GridMin, GridMax, 12.3).ShouldBe(GridMax);
    }

    [Fact]
    public void DragValue_LadderSnapsToRung()
    {
        LabControls.DragValue(Ladder, LadderMin, LadderMax, 2.4).ShouldBe(5);
        LabControls.DragValue(Ladder, LadderMin, LadderMax, 2.5).ShouldBe(10);
        LabControls.DragValue(Ladder, LadderMin, LadderMax, -1).ShouldBe(1);
        LabControls.DragValue(Ladder, LadderMin, LadderMax, 99).ShouldBe(100);
    }

    [Fact]
    public void NextChoice_Arrows_MoveAndWrapAroundTheGroup()
    {
        LabControls.NextChoice(0, 3, "ArrowRight").ShouldBe(1);
        LabControls.NextChoice(1, 3, "ArrowDown").ShouldBe(2);
        LabControls.NextChoice(2, 3, "ArrowRight").ShouldBe(0);
        LabControls.NextChoice(0, 3, "ArrowLeft").ShouldBe(2);
        LabControls.NextChoice(1, 3, "ArrowUp").ShouldBe(0);
        LabControls.NextChoice(1, 3, "Home").ShouldBeNull();
    }

    [Fact]
    public void SplitRepeat_RepeatPrefix_ReturnsKeyAndTrue()
    {
        LabControls.SplitRepeat("Repeat+ArrowUp").ShouldBe(("ArrowUp", true));
        LabControls.SplitRepeat("ArrowUp").ShouldBe(("ArrowUp", false));
    }

    [Fact]
    public void KeyTakesDragPath_RepeatOnSlider_IsContinuous()
    {
        LabControls.KeyTakesDragPath(ParameterKind.Real, true).ShouldBeTrue();
        LabControls.KeyTakesDragPath(ParameterKind.Integer, true).ShouldBeTrue();
        LabControls.KeyTakesDragPath(ParameterKind.Real, false).ShouldBeFalse();
        LabControls.KeyTakesDragPath(ParameterKind.Choice, true).ShouldBeFalse();
    }

    [Fact]
    public void UniformStop_ProposedPastOther_StopsAtMinimumGap()
    {
        var constraint = new Constraint("a", "b", 0.1);

        // The lower end moving up past b = 2 stops at the largest grid value a with 2 - a >= 0.1.
        LabControls.UniformStop(Grid, constraint, true, 1, 3, 2).ShouldBe(new ControlStop(1.9, true));

        // The upper end moving down past a = 2 stops at the smallest grid value b with b - 2 >= 0.1.
        LabControls.UniformStop(Grid, constraint, false, 3, 1, 2).ShouldBe(new ControlStop(2.1, true));

        // A move that keeps the gap is unchanged.
        LabControls.UniformStop(Grid, constraint, true, 1, 1.5, 2).ShouldBe(new ControlStop(1.5, false));
    }

    // An integer 1-2-5 ladder 1..500, as LAB03's n: step one rung, page three rungs.
    private static readonly ControlSpec ProductLadder = new(1, 3, 0, [1, 2, 5, 10, 20, 50, 100, 200, 500]);
    private const double ProductLadderMin = 1;
    private const double ProductLadderMax = 500;

    [Fact]
    public void ProductStop_ProposedAboveEffectiveMax_StopsAtItWithBoundaryCue()
    {
        // The effective maximum on a rung: the move stops there with the cue.
        LabControls.ProductStop(ProductLadder, 50, 500, 200).ShouldBe(new ControlStop(200, true));

        // On the grid: 3.7 is a grid value, so a move from 1 to 5 stops at it.
        LabControls.ProductStop(Grid, 1, 5, 3.7).ShouldBe(new ControlStop(3.7, true));
    }

    [Fact]
    public void ProductStop_ProposedWithin_IsUnchanged()
    {
        LabControls.ProductStop(ProductLadder, 50, 100, 200).ShouldBe(new ControlStop(100, false));
        LabControls.ProductStop(ProductLadder, 50, 200, 200).ShouldBe(new ControlStop(200, false));
        LabControls.ProductStop(Grid, 1, 2.5, 3.7).ShouldBe(new ControlStop(2.5, false));
    }

    [Fact]
    public void ProductStop_LadderWithMaxBetweenRungs_StopsAtLowerRung()
    {
        // 333 lies between rungs 200 and 500: the stop is the rung below it.
        LabControls.ProductStop(ProductLadder, 50, 500, 333).ShouldBe(new ControlStop(200, true));

        // Off the grid: an effective maximum of 3.75 stops at the grid value 3.7.
        LabControls.ProductStop(Grid, 1, 5, 3.75).ShouldBe(new ControlStop(3.7, true));
    }

    [Fact]
    public void ProductStop_EndKey_StopsAtEffectiveMax()
    {
        // End proposes the static maximum; the product stop brings it back to the effective one.
        var proposed = LabControls.NextValue(ProductLadder, ProductLadderMin, ProductLadderMax, 20, "End");
        proposed.ShouldBe(ProductLadderMax);
        LabControls.ProductStop(ProductLadder, 20, proposed!.Value, 100).ShouldBe(new ControlStop(100, true));

        var gridProposed = LabControls.NextValue(Grid, GridMin, GridMax, 0.3, "End");
        LabControls.ProductStop(Grid, 0.3, gridProposed!.Value, 4).ShouldBe(new ControlStop(4, true));
    }

    [Fact]
    public void ProductStop_NoRungBetween_StaysAtCurrent()
    {
        // At 200 with an effective maximum of 333: no rung between 200 and 500 keeps the cap.
        LabControls.ProductStop(ProductLadder, 200, 500, 333).ShouldBe(new ControlStop(200, true));

        // Already past a lowered effective maximum, a move further up stays where it is.
        LabControls.ProductStop(ProductLadder, 200, 500, 150).ShouldBe(new ControlStop(200, true));
        LabControls.ProductStop(Grid, 3.7, 3.8, 3.75).ShouldBe(new ControlStop(3.7, true));
    }

    [Fact]
    public void SliderPositions_Ladder_IsRungCount()
    {
        LabControls.SliderPositions(Ladder, LadderMin, LadderMax).ShouldBe(Rungs.Count);
        LabControls.SliderPositions(Grid, GridMin, GridMax).ShouldBe(201);
    }

    [Fact]
    public void SliderValue_PositionOf_RoundTrip()
    {
        foreach (var (spec, min, max) in new[] { (Grid, GridMin, GridMax), (Ladder, LadderMin, LadderMax) })
        {
            for (var i = 0; i < LabControls.SliderPositions(spec, min, max); i++)
            {
                var value = LabControls.SliderValue(spec, min, max, i);
                LabControls.PositionOf(spec, min, max, value).ShouldBe(i);
            }
        }

        LabControls.SliderValue(Grid, GridMin, GridMax, 103).ShouldBe(0.3);
    }
}
