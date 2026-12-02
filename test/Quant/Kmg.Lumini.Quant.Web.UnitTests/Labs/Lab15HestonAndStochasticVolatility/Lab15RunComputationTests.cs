using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB15's default computation (spec Q-069, *The per-lab contract*; rule 1; spec Q-070, *Caps*): the
// session's caps are path-steps. On Smile a frame's fill gets them divided by the Smile item weight
// and stops between steps at the ceiling in phi-equivalents, inside an item if need be (spec Q-071
// rule 7), the drag ceiling while moving and the release ceiling otherwise (DEC-591); the complete
// fill (maxItems int.MaxValue, LabSession's) is passed unchanged with none. On Paths the run gets
// the path-steps. A ceiling of one stops a frame after its first step.
public class Lab15RunComputationTests
{
    private const int Weight = Lab15Session.SmileItemWeight;

    private static Lab15Parameters Defaults => Lab15Parameters.From(Lab15.Definition.Defaults());

    [Fact]
    public void Fill_FrameBudget_StopsMidItemAndResumes()
    {
        // A budget of one phi-equivalent: a frame's fill is one step, inside the first item.
        var computation = new Lab15RunComputation(1, 1);
        computation.Retarget(Defaults, Seed.Default);

        computation.Fill(Lab15Run.SmileMax, Lab15Run.SmileMax * Weight).ShouldBe(0);
        computation.Ready.ShouldBe(0);

        // The next frames resume the item until it finishes; none restarts it.
        var frames = 1;
        while (computation.Ready == 0)
        {
            computation.Fill(Lab15Run.SmileMax, Lab15Run.SmileMax * Weight);
            frames++;
        }

        computation.Ready.ShouldBe(1);
        frames.ShouldBeGreaterThan(1);

        // The complete fill finishes the rest with the values of a new run.
        computation.Fill(Lab15Run.SmileMax, int.MaxValue).ShouldBe(Lab15Run.SmileMax);
        var expected = new Lab15Run(Defaults, Seed.Default).Snapshot(Lab15Run.SmileMax);
        var actual = computation.Snapshot(Lab15Run.SmileMax);
        actual.Smile!.Volatility(2, 24).Value.ShouldBe(expected.Smile!.Volatility(2, 24).Value);
        actual.Surface!.Volatility(19, 28).Value.ShouldBe(expected.Surface!.Volatility(19, 28).Value);

        Should.Throw<ArgumentOutOfRangeException>(() => new Lab15RunComputation(dragCharacteristicFunctionsPerFrame: 0));
        Should.Throw<ArgumentOutOfRangeException>(() => new Lab15RunComputation(releaseCharacteristicFunctionsPerFrame: 0));
    }

    [Fact]
    public void Fill_WhileMoving_StopsAtDragCeiling()
    {
        // Spec Q-071 rule 7 (DEC-591): a drag ceiling of one stops a moving frame's fill after its
        // first step, inside the first item; the release ceiling, unlimited here, does not apply.
        var computation = new Lab15RunComputation(1, int.MaxValue - 1) { IsMoving = true };
        computation.Retarget(Defaults, Seed.Default);

        computation.Fill(Lab15Run.SmileMax, Lab15Run.SmileMax * Weight).ShouldBe(0);
        computation.Ready.ShouldBe(0);

        // The defaults are the session's measured ceilings (rule 15).
        Lab15RunComputation.DefaultDragCharacteristicFunctionsPerFrame.ShouldBe(500);
        Lab15RunComputation.DefaultReleaseCharacteristicFunctionsPerFrame.ShouldBe(4_000);
    }

    [Fact]
    public void Fill_AfterRelease_StopsAtReleaseCeiling()
    {
        // The drag ceiling is unlimited and the release ceiling one: while moving, a frame fills the
        // 40 maturity items; once the move is over, a frame stops after its first step.
        var computation = new Lab15RunComputation(int.MaxValue - 1, 1) { IsMoving = true };
        computation.Retarget(Defaults, Seed.Default);
        computation.Fill(Lab15Run.SmileMax, Lab15Run.SmileMaturityItemCount * Weight).ShouldBe(Lab15Run.SmileMaturityItemCount);

        computation.Retarget(Defaults with { VolOfVol = 0.5 }, Seed.Default);
        computation.IsMoving = false;

        computation.Fill(Lab15Run.SmileMax, Lab15Run.SmileMax * Weight).ShouldBe(0);
        computation.Ready.ShouldBe(0);
    }

    [Fact]
    public void Fill_OnPaths_IgnoresCeilings()
    {
        // Both ceilings of one bind nothing on Paths, moving or not: the cap is in path-steps.
        var parameters = Defaults with { Tab = Lab15Tab.Paths, Paths = 100, StepsPerYear = 52 };
        var computation = new Lab15RunComputation(1, 1) { IsMoving = true };
        computation.Retarget(parameters, Seed.Default);

        computation.Fill(parameters.Paths, 3 * 52).ShouldBe(3);
        computation.IsMoving = false;
        computation.Fill(parameters.Paths, 3 * 52).ShouldBe(6);
    }

    [Fact]
    public void Fill_OnSmile_DividesMaxItemsBySmileItemWeight()
    {
        var computation = new Lab15RunComputation(int.MaxValue - 1, int.MaxValue - 1);
        computation.Retarget(Defaults, Seed.Default);

        // Whole items only: 3 weights and a part of one fill 3 items, less than a weight none.
        computation.Fill(Lab15Run.SmileMax, (3 * Weight) + Weight - 1).ShouldBe(3);
        computation.Fill(Lab15Run.SmileMax, Weight - 1).ShouldBe(3);
        computation.Fill(Lab15Run.SmileMax, 2 * Weight).ShouldBe(5);
    }

    [Fact]
    public void Fill_OnSmile_CompleteFill_PassesIntMaxValueWithoutCeiling()
    {
        var computation = new Lab15RunComputation(1, 1);
        computation.Retarget(Defaults, Seed.Default);

        computation.Fill(Lab15Run.SmileMax, int.MaxValue).ShouldBe(Lab15Run.SmileMax);
        computation.Ready.ShouldBe(computation.Max);
        computation.Snapshot(Lab15Run.SmileMax).Surface.ShouldNotBeNull();
    }

    [Fact]
    public void Fill_OnPaths_PassesMaxItems()
    {
        // 52 steps a path: the cap is in path-steps, whole paths only, and no ceiling binds.
        var parameters = Defaults with { Tab = Lab15Tab.Paths, Paths = 100, StepsPerYear = 52 };
        var computation = new Lab15RunComputation(1, 1);
        computation.Retarget(parameters, Seed.Default);

        computation.Fill(parameters.Paths, 3 * 52).ShouldBe(3);
        computation.Fill(parameters.Paths, (2 * 52) + 51).ShouldBe(5);
        computation.Fill(parameters.Paths, int.MaxValue).ShouldBe(parameters.Paths);
        computation.Ready.ShouldBe(computation.Max);
    }

    // Spec Q-070, *The per-lab contract* (tech-lead): the drawn paths are read through the seam,
    // delegating to the run's Paths run.
    [Fact]
    public void PathAccessors_OnPaths_ReadTheRunsDrawnPaths()
    {
        var parameters = Defaults with { Tab = Lab15Tab.Paths, Paths = 100, StepsPerYear = 52, VolOfVol = 1, MeanReversion = 1 };
        var seed = new Seed(7);
        var computation = new Lab15RunComputation();
        computation.Retarget(parameters, seed);
        computation.Fill(parameters.Paths, int.MaxValue).ShouldBe(parameters.Paths);
        var expected = new Lab15PathsRun(parameters, seed);

        foreach (var path in new[] { 0, 1, Lab15.DrawnPathCount - 1 })
        {
            foreach (var step in new[] { 0, 1, expected.StepCount })
            {
                computation.Spot(path, step).ShouldBe(expected.Spot(path, step));
                computation.Variance(path, step).ShouldBe(expected.Variance(path, step));
            }

            computation.ReachedZero(path).ShouldBe(expected.ReachedZero(path));
        }

        Enumerable.Range(0, Lab15.DrawnPathCount).Select(computation.ReachedZero)
            .ShouldBe(Enumerable.Range(0, Lab15.DrawnPathCount).Select(expected.ReachedZero));

        // A path outside the drawn ones is the run's error.
        Should.Throw<ArgumentOutOfRangeException>(() => computation.Spot(Lab15.DrawnPathCount, 0));
    }

    [Fact]
    public void Spot_BeforePathsTabActive_Throws()
    {
        var computation = new Lab15RunComputation();
        Should.Throw<InvalidOperationException>(() => computation.Spot(0, 0));

        // On Smile the Paths run does not exist yet.
        computation.Retarget(Defaults, Seed.Default);
        Should.Throw<InvalidOperationException>(() => computation.Spot(0, 0));
        Should.Throw<InvalidOperationException>(() => computation.Variance(0, 0));
        Should.Throw<InvalidOperationException>(() => computation.ReachedZero(0));
    }
}
