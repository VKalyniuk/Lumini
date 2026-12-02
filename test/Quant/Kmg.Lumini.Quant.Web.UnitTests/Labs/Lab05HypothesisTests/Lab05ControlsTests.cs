using System.Globalization;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB05's controls (spec Q-020, Contracts and rule 4; DEC-119): the spec table, the n, alpha and
// reps ladders, the family slider, the mu grids, the static range labels and the product stop (R5).
public class Lab05ControlsTests
{
    [Fact]
    public void ControlSpec_EveryLab05Parameter_HasOne()
    {
        foreach (var parameter in Lab05.Definition.Parameters)
        {
            var spec = Lab05Controls.Spec(parameter.Id);
            spec.Step.ShouldBeGreaterThan(0, parameter.Id);
            spec.PageStep.ShouldBeGreaterThanOrEqualTo(spec.Step, parameter.Id);
        }

        Lab05Controls.Spec(Lab05.Mu0Id).ShouldBe(new ControlSpec(0.05, 0.5, 2, null));
        Lab05Controls.Spec(Lab05.MuId).ShouldBe(new ControlSpec(0.05, 0.5, 2, null));
        Lab05Controls.Spec(Lab05.SigmaId).ShouldBe(new ControlSpec(0.05, 0.5, 2, null));
        Lab05Controls.Spec(Lab05.ObservationsId).ShouldBe(new ControlSpec(1, 5, 0, Lab05Controls.ObservationsLadder));
        Lab05Controls.Spec(Lab05.AlphaId).ShouldBe(new ControlSpec(1, 5, 3, Lab05Controls.AlphaLadder));
        Lab05Controls.Spec(Lab05.ReplicatesId).ShouldBe(new ControlSpec(1, 3, 0, Lab05Controls.ReplicatesLadder));
        Lab05Controls.Spec(Lab05.FamilySizeId).ShouldBe(new ControlSpec(1, 10, 0, null));
        Should.Throw<ArgumentException>(() => Lab05Controls.Spec("conf"));
    }

    [Fact]
    public void Ladder_ObservationsIsLab03Ladder()
    {
        var ladder = Lab05Controls.Spec(Lab05.ObservationsId).Ladder!;
        ladder.ShouldBe(Lab03Controls.ObservationsLadder);
        ladder[0].ShouldBe(1);
        ladder[^1].ShouldBe(500);
        ladder.Count.ShouldBe(62);
        Lab05Controls.SliderPositions(Lab05.ObservationsId).ShouldBe(ladder.Count);

        // Every integer 1..50 is a rung; an arrow moves one rung, a Page key five; End is the static maximum.
        for (var n = 1; n <= 50; n++)
        {
            Lab05Controls.DragValue(Lab05.ObservationsId, n - 1).ShouldBe(n);
        }

        Lab05Controls.NextValue(Lab05.ObservationsId, 25, "ArrowUp").ShouldBe(26);
        Lab05Controls.NextValue(Lab05.ObservationsId, 25, "PageUp").ShouldBe(30);
        Lab05Controls.NextValue(Lab05.ObservationsId, 25, "End").ShouldBe(500);
        Lab05Controls.NextValue(Lab05.ObservationsId, 25, "Home").ShouldBe(1);
    }

    [Fact]
    public void Ladder_ObservationsHoldsProbeAndStopValues()
    {
        var ladder = Lab05Controls.Spec(Lab05.ObservationsId).Ladder!;

        // The N* probes' and fallback's sizes (10, 20, 50, 100, 200), the default 25, and the
        // product limit's maximum at R = 4 000 (500) - each a rung.
        foreach (var n in new double[] { 10, 20, 25, 50, 100, 200, 500 })
        {
            ladder.ShouldContain(n);
        }

        ladder.ShouldContain(Lab05.Definition.Parameter(Lab05.ObservationsId).Default);
    }

    [Fact]
    public void Ladder_AlphaHitsEndsAndDecidedSteps()
    {
        var ladder = Lab05Controls.Spec(Lab05.AlphaId).Ladder!;
        ladder.Count.ShouldBe(44);
        ladder[0].ShouldBe(0.001);
        ladder[^1].ShouldBe(0.5);
        ladder.ShouldBe(ladder.Order().ToArray());
        ladder.Distinct().Count().ShouldBe(ladder.Count);
        Lab05Controls.SliderPositions(Lab05.AlphaId).ShouldBe(ladder.Count);

        // The rungs are exactly the literals: a drag to 0.05 gives 0.05, never 0.05000000000000001.
        foreach (var value in new[] { 0.001, 0.005, 0.01, 0.05, 0.1, 0.2, 0.25, 0.5 })
        {
            ladder.ShouldContain(value);
            Lab05Controls.DragValue(Lab05.AlphaId, Lab05Controls.PositionOf(Lab05.AlphaId, value)).ShouldBe(value);
        }

        ladder.ShouldContain(Lab05.Definition.Parameter(Lab05.AlphaId).Default);

        // The decided steps: 0.001 up to 0.009, 0.005 up to 0.100, 0.01 up to 0.20, 0.05 up to 0.50.
        Lab05Controls.NextValue(Lab05.AlphaId, 0.001, "ArrowUp").ShouldBe(0.002);
        Lab05Controls.NextValue(Lab05.AlphaId, 0.009, "ArrowUp").ShouldBe(0.01);
        Lab05Controls.NextValue(Lab05.AlphaId, 0.01, "ArrowUp").ShouldBe(0.015);
        Lab05Controls.NextValue(Lab05.AlphaId, 0.05, "ArrowDown").ShouldBe(0.045);
        Lab05Controls.NextValue(Lab05.AlphaId, 0.1, "ArrowUp").ShouldBe(0.11);
        Lab05Controls.NextValue(Lab05.AlphaId, 0.2, "ArrowUp").ShouldBe(0.25);
        Lab05Controls.NextValue(Lab05.AlphaId, 0.45, "ArrowUp").ShouldBe(0.5);
        Lab05Controls.NextValue(Lab05.AlphaId, 0.05, "PageUp").ShouldBe(0.075);
        Lab05Controls.NextValue(Lab05.AlphaId, 0.05, "End").ShouldBe(0.5);
        Lab05Controls.NextValue(Lab05.AlphaId, 0.05, "Home").ShouldBe(0.001);
    }

    [Fact]
    public void Ladder_AlphaRungsHaveAtMostThreeDecimals()
    {
        foreach (var rung in Lab05Controls.AlphaLadder)
        {
            var text = rung.ToString("R", CultureInfo.InvariantCulture);
            var decimals = text.Contains('.', StringComparison.Ordinal) ? text.Length - text.IndexOf('.', StringComparison.Ordinal) - 1 : 0;
            decimals.ShouldBeLessThanOrEqualTo(3, text);
        }
    }

    [Fact]
    public void Ladder_ReplicatesHoldsStopValues()
    {
        var ladder = Lab05Controls.Spec(Lab05.ReplicatesId).Ladder!;
        ladder.ShouldBe([1, 2, 5, 10, 20, 50, 100, 200, 500, 1_000, 2_000, 4_000, 5_000, 10_000]);
        Lab05Controls.SliderPositions(Lab05.ReplicatesId).ShouldBe(ladder.Count);

        // The default, the product limit's maximum at n = 500, 400 and 200, and the static maximum.
        foreach (var r in new double[] { 1_000, 4_000, 5_000, 10_000 })
        {
            ladder.ShouldContain(r);
        }

        ladder.ShouldContain(Lab05.Definition.Parameter(Lab05.ReplicatesId).Default);
        Lab05Controls.NextValue(Lab05.ReplicatesId, 1, "PageUp").ShouldBe(10);
        Lab05Controls.NextValue(Lab05.ReplicatesId, 1_000, "End").ShouldBe(10_000);
    }

    [Fact]
    public void FamilySlider_StepOnePageTen()
    {
        Lab05Controls.SliderPositions(Lab05.FamilySizeId).ShouldBe(100);
        Lab05Controls.SliderValue(Lab05.FamilySizeId, 0).ShouldBe(1);
        Lab05Controls.SliderValue(Lab05.FamilySizeId, 99).ShouldBe(100);
        Lab05Controls.NextValue(Lab05.FamilySizeId, 20, "ArrowUp").ShouldBe(21);
        Lab05Controls.NextValue(Lab05.FamilySizeId, 20, "ArrowDown").ShouldBe(19);
        Lab05Controls.NextValue(Lab05.FamilySizeId, 20, "PageUp").ShouldBe(30);
        Lab05Controls.NextValue(Lab05.FamilySizeId, 20, "PageDown").ShouldBe(10);
        Lab05Controls.NextValue(Lab05.FamilySizeId, 95, "PageUp").ShouldBe(100);
        Lab05Controls.DragValue(Lab05.FamilySizeId, 19.6).ShouldBe(20);
    }

    [Fact]
    public void MuAndMu0_StepFiveHundredths()
    {
        foreach (var id in new[] { Lab05.Mu0Id, Lab05.MuId })
        {
            // -5..5 by 0.05: 201 positions, each a two-decimal value.
            Lab05Controls.SliderPositions(id).ShouldBe(201, id);
            Lab05Controls.SliderValue(id, 0).ShouldBe(-5, id);
            Lab05Controls.SliderValue(id, 200).ShouldBe(5, id);
            Lab05Controls.SliderValue(id, 104).ShouldBe(0.2, id);
            Lab05Controls.NextValue(id, 0, "ArrowUp").ShouldBe(0.05, id);
            Lab05Controls.NextValue(id, 0.2, "ArrowDown").ShouldBe(0.15, id);
            Lab05Controls.NextValue(id, 0, "PageUp").ShouldBe(0.5, id);
        }

        Lab05Controls.NextValue(Lab05.SigmaId, 1, "ArrowUp").ShouldBe(1.05);
        Lab05Controls.NextValue(Lab05.SigmaId, 1, "PageUp").ShouldBe(1.5);
    }

    [Fact]
    public void ProductStop_StopsAtEffectiveMax()
    {
        // At n = 500 R may be at most 4 000: a drag to 10 000 stops at that rung with the boundary cue (R5).
        var wide = Lab05.Definition.Defaults().With(Lab05.ObservationsId, 500);
        Lab05Controls.EffectiveMax(Lab05.ReplicatesId, wide).ShouldBe(4_000);
        Lab05Controls.ProductStop(Lab05.ReplicatesId, 1_000, 10_000, wide).ShouldBe(new ControlStop(4_000, true));
        Lab05Controls.ProductStop(Lab05.ReplicatesId, 1_000, 2_000, wide).ShouldBe(new ControlStop(2_000, false));

        // n follows R the same way: at R = 10 000 its maximum is 200, a rung.
        var many = Lab05.Definition.Defaults().With(Lab05.ReplicatesId, 10_000);
        Lab05Controls.EffectiveMax(Lab05.ObservationsId, many).ShouldBe(200);
        Lab05Controls.ProductStop(Lab05.ObservationsId, 25, 500, many).ShouldBe(new ControlStop(200, true));

        // A parameter outside the product limit is unchanged.
        Lab05Controls.ProductStop(Lab05.FamilySizeId, 20, 100, many).ShouldBe(new ControlStop(100, false));
        Lab05Controls.ProductStop(Lab05.AlphaId, 0.05, 0.5, many).ShouldBe(new ControlStop(0.5, false));
    }

    [Fact]
    public void RangeLabels_AreStatic()
    {
        Lab05Controls.RangeLabels(Lab05.Mu0Id).ShouldBe((NumberFormat.Plain(-5), "5"));
        Lab05Controls.RangeLabels(Lab05.MuId).ShouldBe((NumberFormat.Plain(-5), "5"));
        Lab05Controls.RangeLabels(Lab05.SigmaId).ShouldBe(("0.1", "5"));
        Lab05Controls.RangeLabels(Lab05.ObservationsId).ShouldBe(("1", "500"));
        Lab05Controls.RangeLabels(Lab05.AlphaId).ShouldBe(("0.001", "0.5"));
        Lab05Controls.RangeLabels(Lab05.ReplicatesId).ShouldBe(("1", NumberFormat.Plain(10_000)));
        Lab05Controls.RangeLabels(Lab05.FamilySizeId).ShouldBe(("1", "100"));

        // Whatever the other size, the labels and the slider stay; only the stop moves.
        var values = Lab05.Definition.Defaults().With(Lab05.ReplicatesId, 10_000);
        Lab05Controls.EffectiveMax(Lab05.ObservationsId, values).ShouldBe(200);
        Lab05Controls.RangeLabels(Lab05.ObservationsId).ShouldBe(("1", "500"));
        Lab05Controls.SliderValue(Lab05.ObservationsId, Lab05Controls.SliderPositions(Lab05.ObservationsId) - 1).ShouldBe(500);
    }
}
