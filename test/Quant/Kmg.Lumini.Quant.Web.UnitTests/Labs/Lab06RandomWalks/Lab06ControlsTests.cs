using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB06's controls (spec Q-022, *The panel* and rule 4; DEC-144): the spec table, the p grid, the
// K and M ladders, the static range labels and the product stop (R4).
public class Lab06ControlsTests
{
    [Fact]
    public void ControlSpec_EveryLab06Parameter_HasOne()
    {
        foreach (var parameter in Lab06.Definition.Parameters)
        {
            var spec = Lab06Controls.Spec(parameter.Id);
            spec.Step.ShouldBeGreaterThan(0, parameter.Id);
            spec.PageStep.ShouldBeGreaterThanOrEqualTo(spec.Step, parameter.Id);
        }

        Lab06Controls.Spec(Lab06.UpProbabilityId).ShouldBe(new ControlSpec(0.01, 0.1, 2, null));
        Lab06Controls.Spec(Lab06.StepsId).ShouldBe(new ControlSpec(1, 5, 0, Lab06Controls.StepsLadder));
        Lab06Controls.Spec(Lab06.PathsId).ShouldBe(new ControlSpec(1, 5, 0, Lab06Controls.PathsLadder));
        Should.Throw<ArgumentException>(() => Lab06Controls.Spec("reps"));
    }

    [Fact]
    public void Slider_PStepOneHundredthPageOneTenth()
    {
        // 0..1 by 0.01: 101 positions, each a two-decimal value.
        Lab06Controls.SliderPositions(Lab06.UpProbabilityId).ShouldBe(101);
        Lab06Controls.SliderValue(Lab06.UpProbabilityId, 0).ShouldBe(0);
        Lab06Controls.SliderValue(Lab06.UpProbabilityId, 55).ShouldBe(0.55);
        Lab06Controls.SliderValue(Lab06.UpProbabilityId, 100).ShouldBe(1);
        Lab06Controls.NextValue(Lab06.UpProbabilityId, 0.5, "ArrowUp").ShouldBe(0.51);
        Lab06Controls.NextValue(Lab06.UpProbabilityId, 0.5, "ArrowDown").ShouldBe(0.49);
        Lab06Controls.NextValue(Lab06.UpProbabilityId, 0.5, "PageUp").ShouldBe(0.6);
        Lab06Controls.NextValue(Lab06.UpProbabilityId, 0.5, "PageDown").ShouldBe(0.4);
        Lab06Controls.NextValue(Lab06.UpProbabilityId, 0.95, "PageUp").ShouldBe(1);
        Lab06Controls.NextValue(Lab06.UpProbabilityId, 0.5, "End").ShouldBe(1);
        Lab06Controls.NextValue(Lab06.UpProbabilityId, 0.5, "Home").ShouldBe(0);
        Lab06Controls.DragValue(Lab06.UpProbabilityId, 0.546).ShouldBe(0.55);
    }

    [Fact]
    public void Ladder_StepsHoldsCuratedProbeAndStopValues()
    {
        var ladder = Lab06Controls.Spec(Lab06.StepsId).Ladder!;
        ladder.Count.ShouldBe(53);
        ladder[0].ShouldBe(1);
        ladder[^1].ShouldBe(10_000);
        ladder.ShouldBe(ladder.Order().ToArray());
        ladder.Distinct().Count().ShouldBe(ladder.Count);
        Lab06Controls.SliderPositions(Lab06.StepsId).ShouldBe(ladder.Count);

        // Every integer 1..20 is a rung.
        for (var k = 1; k <= 20; k++)
        {
            Lab06Controls.DragValue(Lab06.StepsId, k - 1).ShouldBe(k);
        }

        // The curated sizes, the N* probes (200, 500, 1 000, 2 000, 4 000), the K stops at M 500,
        // 1 000, 2 500 and 5 000 (10 000, 5 000, 2 000, 1 000) and the stop at M 600 (8 000).
        foreach (var k in new double[] { 200, 500, 1_000, 2_000, 4_000, 5_000, 8_000, 10_000 })
        {
            ladder.ShouldContain(k);
        }

        foreach (var item in Lab06.Definition.TryThis)
        {
            ladder.ShouldContain(item.Values[Lab06.StepsId], item.Id);
        }

        ladder.ShouldContain(Lab06.Definition.Parameter(Lab06.StepsId).Default);

        // An arrow moves one rung, a Page key five; End is the static maximum.
        Lab06Controls.NextValue(Lab06.StepsId, 500, "ArrowUp").ShouldBe(600);
        Lab06Controls.NextValue(Lab06.StepsId, 500, "PageUp").ShouldBe(1_000);
        Lab06Controls.NextValue(Lab06.StepsId, 20, "ArrowUp").ShouldBe(25);
        Lab06Controls.NextValue(Lab06.StepsId, 500, "End").ShouldBe(10_000);
        Lab06Controls.NextValue(Lab06.StepsId, 500, "Home").ShouldBe(1);
    }

    [Fact]
    public void Ladder_PathsHoldsCuratedAndStopValues()
    {
        var ladder = Lab06Controls.Spec(Lab06.PathsId).Ladder!;
        ladder.Count.ShouldBe(37);
        ladder[0].ShouldBe(1);
        ladder[^1].ShouldBe(5_000);
        ladder.ShouldBe(ladder.Order().ToArray());
        ladder.Distinct().Count().ShouldBe(ladder.Count);
        ladder.ShouldNotContain(900);
        Lab06Controls.SliderPositions(Lab06.PathsId).ShouldBe(ladder.Count);

        // Every integer 1..10 is a rung.
        for (var m = 1; m <= 10; m++)
        {
            Lab06Controls.DragValue(Lab06.PathsId, m - 1).ShouldBe(m);
        }

        // The curated sizes (DEC-151) and the M stops at K 10 000, 5 000, 2 000 and 1 000 (500, 1 000, 2 500, 5 000).
        foreach (var m in new double[] { 1, 20, 50, 100, 200, 500, 1_000, 2_500, 5_000 })
        {
            ladder.ShouldContain(m);
        }

        foreach (var item in Lab06.Definition.TryThis)
        {
            ladder.ShouldContain(item.Values[Lab06.PathsId], item.Id);
        }

        ladder.ShouldContain(Lab06.Definition.Parameter(Lab06.PathsId).Default);
        Lab06Controls.NextValue(Lab06.PathsId, 10, "ArrowUp").ShouldBe(20);
        Lab06Controls.NextValue(Lab06.PathsId, 800, "ArrowUp").ShouldBe(1_000);
        Lab06Controls.NextValue(Lab06.PathsId, 500, "PageUp").ShouldBe(1_200);
        Lab06Controls.NextValue(Lab06.PathsId, 500, "End").ShouldBe(5_000);
    }

    [Fact]
    public void ProductStop_StopsAtEffectiveMax()
    {
        // At M = 600 K may be at most 8 333: a drag to 10 000 stops on the rung 8 000 with the boundary cue (R4).
        var m600 = Lab06.Definition.Defaults().With(Lab06.PathsId, 600);
        Lab06Controls.EffectiveMax(Lab06.StepsId, m600).ShouldBe(8_333);
        Lab06Controls.ProductStop(Lab06.StepsId, 500, 10_000, m600).ShouldBe(new ControlStop(8_000, true));
        Lab06Controls.ProductStop(Lab06.StepsId, 500, 2_000, m600).ShouldBe(new ControlStop(2_000, false));

        // At the default M = 500 the whole K range fits: 10 000 x 500 is the limit itself.
        var defaults = Lab06.Definition.Defaults();
        Lab06Controls.EffectiveMax(Lab06.StepsId, defaults).ShouldBe(10_000);
        Lab06Controls.ProductStop(Lab06.StepsId, 500, 10_000, defaults).ShouldBe(new ControlStop(10_000, false));

        // M follows K the same way: at K = 10 000 its maximum is 500, a rung.
        var long10k = Lab06.Definition.Defaults().With(Lab06.StepsId, 10_000);
        Lab06Controls.EffectiveMax(Lab06.PathsId, long10k).ShouldBe(500);
        Lab06Controls.ProductStop(Lab06.PathsId, 100, 5_000, long10k).ShouldBe(new ControlStop(500, true));

        // p, outside the product limit, is unchanged.
        Lab06Controls.ProductStop(Lab06.UpProbabilityId, 0.5, 1, long10k).ShouldBe(new ControlStop(1, false));
    }

    [Fact]
    public void RangeLabels_AreStatic()
    {
        Lab06Controls.RangeLabels(Lab06.UpProbabilityId).ShouldBe(("0", "1"));
        Lab06Controls.RangeLabels(Lab06.StepsId).ShouldBe(("1", NumberFormat.Plain(10_000)));
        Lab06Controls.RangeLabels(Lab06.PathsId).ShouldBe(("1", NumberFormat.Plain(5_000)));

        // Whatever the other size, the labels and the slider stay; only the stop moves.
        var values = Lab06.Definition.Defaults().With(Lab06.PathsId, 5_000);
        Lab06Controls.EffectiveMax(Lab06.StepsId, values).ShouldBe(1_000);
        Lab06Controls.RangeLabels(Lab06.StepsId).ShouldBe(("1", NumberFormat.Plain(10_000)));
        Lab06Controls.SliderValue(Lab06.StepsId, Lab06Controls.SliderPositions(Lab06.StepsId) - 1).ShouldBe(10_000);
    }
}
