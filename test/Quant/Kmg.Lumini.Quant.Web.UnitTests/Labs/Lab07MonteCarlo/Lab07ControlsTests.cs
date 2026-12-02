using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB07's controls (spec Q-024, *Plain C# types* and rule 4; DEC-167): the spec table, the N and R
// 1-2-5 ladders, the estimator's segmented control, the static range labels and the product stop
// (R5).
public class Lab07ControlsTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    [Fact]
    public void ControlSpec_EveryLab07Parameter_HasOne()
    {
        foreach (var parameter in Lab07.Definition.Parameters)
        {
            var spec = Lab07Controls.Spec(parameter.Id);
            spec.Step.ShouldBeGreaterThan(0, parameter.Id);
            spec.PageStep.ShouldBeGreaterThanOrEqualTo(spec.Step, parameter.Id);
        }

        Lab07Controls.Spec(Lab07.PointsId).ShouldBe(new ControlSpec(1, 3, 0, Lab07Controls.PointsLadder));
        Lab07Controls.Spec(Lab07.EstimatorId).ShouldBe(new ControlSpec(1, 1, 0, null));
        Lab07Controls.Spec(Lab07.ReplicatesId).ShouldBe(new ControlSpec(1, 3, 0, Lab07Controls.ReplicatesLadder));
        Lab07Controls.Kind(Lab07.PointsId).ShouldBe(Lab07ControlKind.Slider);
        Lab07Controls.Kind(Lab07.ReplicatesId).ShouldBe(Lab07ControlKind.Slider);
        Should.Throw<ArgumentException>(() => Lab07Controls.Spec("paths"));
    }

    [Fact]
    public void Ladder_PointsHoldsCuratedAndProbeValues()
    {
        var ladder = Lab07Controls.Spec(Lab07.PointsId).Ladder!;
        ladder.Count.ShouldBe(19);
        ladder[0].ShouldBe(1);
        ladder[^1].ShouldBe(1_000_000);
        ladder.ShouldBe(ladder.Order().ToArray());
        ladder.Distinct().Count().ShouldBe(ladder.Count);
        Lab07Controls.SliderPositions(Lab07.PointsId).ShouldBe(ladder.Count);

        // The curated sizes and the N* probes (n 100, 200, 500, 1 000 at R 1 000, and the levels
        // 100 000 .. 1 000 000 at R 1).
        foreach (var n in new double[] { 100, 200, 500, 1_000, 2_000, 5_000, 20_000, 100_000, 200_000, 500_000, 1_000_000 })
        {
            ladder.ShouldContain(n);
        }

        foreach (var item in Lab07.Definition.TryThis)
        {
            ladder.ShouldContain(item.Values[Lab07.PointsId], item.Id);
        }

        foreach (var preset in Lab07.Definition.Presets.Where(p => p.Values.ContainsKey(Lab07.PointsId)))
        {
            ladder.ShouldContain(preset.Values[Lab07.PointsId], preset.Id);
        }

        ladder.ShouldContain(Lab07.Definition.Parameter(Lab07.PointsId).Default);

        // An arrow moves one rung, a Page key three (a decade); End is the static maximum.
        Lab07Controls.NextValue(Lab07.PointsId, 20_000, "ArrowUp").ShouldBe(50_000);
        Lab07Controls.NextValue(Lab07.PointsId, 20_000, "ArrowDown").ShouldBe(10_000);
        Lab07Controls.NextValue(Lab07.PointsId, 20_000, "PageUp").ShouldBe(200_000);
        Lab07Controls.NextValue(Lab07.PointsId, 20_000, "End").ShouldBe(1_000_000);
        Lab07Controls.NextValue(Lab07.PointsId, 20_000, "Home").ShouldBe(1);
    }

    [Fact]
    public void Ladder_ReplicatesHoldsCuratedValues()
    {
        var ladder = Lab07Controls.Spec(Lab07.ReplicatesId).Ladder!;
        ladder.ShouldBe([1, 2, 5, 10, 20, 50, 100, 200, 500, 1_000]);
        Lab07Controls.SliderPositions(Lab07.ReplicatesId).ShouldBe(ladder.Count);

        foreach (var r in new double[] { 1, 2, 5, 10, 20, 50, 100, 200, 1_000 })
        {
            ladder.ShouldContain(r);
        }

        foreach (var item in Lab07.Definition.TryThis)
        {
            ladder.ShouldContain(item.Values[Lab07.ReplicatesId], item.Id);
        }

        foreach (var preset in Lab07.Definition.Presets.Where(p => p.Values.ContainsKey(Lab07.ReplicatesId)))
        {
            ladder.ShouldContain(preset.Values[Lab07.ReplicatesId], preset.Id);
        }

        ladder.ShouldContain(Lab07.Definition.Parameter(Lab07.ReplicatesId).Default);
        Lab07Controls.NextValue(Lab07.ReplicatesId, 5, "ArrowUp").ShouldBe(10);
        Lab07Controls.NextValue(Lab07.ReplicatesId, 5, "PageUp").ShouldBe(50);
        Lab07Controls.NextValue(Lab07.ReplicatesId, 5, "End").ShouldBe(1_000);
    }

    [Fact]
    public void Estimator_IsTwoWaySegmented()
    {
        Lab07Controls.Kind(Lab07.EstimatorId).ShouldBe(Lab07ControlKind.Segmented);
        var parameter = Lab07.Definition.Parameter(Lab07.EstimatorId);
        parameter.Choices.Count.ShouldBe(2);
        Lab07Controls.NextChoice((int)Lab07Estimator.HitOrMiss, parameter.Choices.Count, "ArrowRight")
            .ShouldBe((int)Lab07Estimator.MeanValue);
        Lab07Controls.NextChoice((int)Lab07Estimator.MeanValue, parameter.Choices.Count, "ArrowRight")
            .ShouldBe((int)Lab07Estimator.HitOrMiss);
        En.Lab07.EstimatorName(Lab07Estimator.HitOrMiss).ShouldBe("Hit or miss");
        En.Lab07.EstimatorName(Lab07Estimator.MeanValue).ShouldBe("Mean value");
        En.Lab07.ParameterLabelParts(Lab07.EstimatorId).ShouldBe(("Estimator", null));
    }

    [Fact]
    public void ProductStop_StopsAtEffectiveMax()
    {
        // At R = 1 000 N may be at most 5 000, a rung: a drag to 1 000 000 stops there with the cue (R5).
        var r1000 = Lab07.Definition.Defaults().With(Lab07.ReplicatesId, 1_000);
        Lab07Controls.EffectiveMax(Lab07.PointsId, r1000).ShouldBe(5_000);
        Lab07Controls.ProductStop(Lab07.PointsId, 1_000, 1_000_000, r1000).ShouldBe(new ControlStop(5_000, true));
        Lab07Controls.ProductStop(Lab07.PointsId, 1_000, 2_000, r1000).ShouldBe(new ControlStop(2_000, false));

        // At R = 200 N may be at most 25 000: the stop lands on the rung below, 20 000.
        var r200 = Lab07.Definition.Defaults().With(Lab07.ReplicatesId, 200);
        Lab07Controls.EffectiveMax(Lab07.PointsId, r200).ShouldBe(25_000);
        Lab07Controls.ProductStop(Lab07.PointsId, 1_000, 1_000_000, r200).ShouldBe(new ControlStop(20_000, true));

        // At the default R = 5 the whole N range fits: 1 000 000 x 5 is the limit itself.
        var defaults = Lab07.Definition.Defaults();
        Lab07Controls.EffectiveMax(Lab07.PointsId, defaults).ShouldBe(1_000_000);
        Lab07Controls.ProductStop(Lab07.PointsId, 20_000, 1_000_000, defaults).ShouldBe(new ControlStop(1_000_000, false));

        // R follows N the same way: at N = 1 000 000 its maximum is 5, a rung.
        var n1m = Lab07.Definition.Defaults().With(Lab07.PointsId, 1_000_000);
        Lab07Controls.EffectiveMax(Lab07.ReplicatesId, n1m).ShouldBe(5);
        Lab07Controls.ProductStop(Lab07.ReplicatesId, 1, 1_000, n1m).ShouldBe(new ControlStop(5, true));

        // The estimator, outside the product limit, is unchanged.
        Lab07Controls.ProductStop(Lab07.EstimatorId, 0, 1, n1m).ShouldBe(new ControlStop(1, false));
    }

    [Fact]
    public void RangeLabels_AreStatic()
    {
        Lab07Controls.RangeLabels(Lab07.PointsId).ShouldBe(("1", NumberFormat.Plain(1_000_000)));
        Lab07Controls.RangeLabels(Lab07.ReplicatesId).ShouldBe(("1", NumberFormat.Plain(1_000)));

        // Whatever the other size, the labels and the slider stay; only the stop moves.
        var values = Lab07.Definition.Defaults().With(Lab07.ReplicatesId, 1_000);
        Lab07Controls.EffectiveMax(Lab07.PointsId, values).ShouldBe(5_000);
        Lab07Controls.RangeLabels(Lab07.PointsId).ShouldBe(("1", NumberFormat.Plain(1_000_000)));
        Lab07Controls.SliderValue(Lab07.PointsId, Lab07Controls.SliderPositions(Lab07.PointsId) - 1).ShouldBe(1_000_000);
    }
}
