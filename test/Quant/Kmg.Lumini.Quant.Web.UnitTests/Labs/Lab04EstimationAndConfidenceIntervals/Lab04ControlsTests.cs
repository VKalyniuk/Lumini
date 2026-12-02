using System.Globalization;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB04's controls (spec Q-017, Contracts and rule 4; DEC-88): the spec table, the n, conf and
// reps ladders, the static range labels and the Method segmented control.
public class Lab04ControlsTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    [Fact]
    public void ControlSpec_EveryLab04Parameter_HasOne()
    {
        foreach (var parameter in Lab04.Definition.Parameters)
        {
            var spec = Lab04Controls.Spec(parameter.Id);
            spec.Step.ShouldBeGreaterThan(0, parameter.Id);
            spec.PageStep.ShouldBeGreaterThanOrEqualTo(spec.Step, parameter.Id);
        }

        Lab04Controls.Spec(Lab04.MuId).ShouldBe(new ControlSpec(0.1, 1, 1, null));
        Lab04Controls.Spec(Lab04.SigmaId).ShouldBe(new ControlSpec(0.05, 0.5, 2, null));
        Lab04Controls.Spec(Lab04.ObservationsId).ShouldBe(new ControlSpec(1, 5, 0, Lab04Controls.ObservationsLadder));
        Lab04Controls.Spec(Lab04.ConfidenceId).ShouldBe(new ControlSpec(1, 5, 3, Lab04Controls.ConfidenceLadder));
        Lab04Controls.Spec(Lab04.ReplicatesId).ShouldBe(new ControlSpec(1, 3, 0, Lab04Controls.ReplicatesLadder));

        foreach (var id in new[] { Lab04.MuId, Lab04.SigmaId, Lab04.ObservationsId, Lab04.ConfidenceId, Lab04.ReplicatesId })
        {
            Lab04Controls.Kind(id).ShouldBe(Lab04ControlKind.Slider, id);
        }

        Should.Throw<ArgumentException>(() => Lab04Controls.Spec("show"));
    }

    [Fact]
    public void Ladder_ObservationsEndsAtTwoAndTwoHundred()
    {
        var ladder = Lab04Controls.Spec(Lab04.ObservationsId).Ladder!;
        ladder[0].ShouldBe(2);
        ladder[^1].ShouldBe(200);
        ladder.Count.ShouldBe(41);
        ladder.ShouldBe(ladder.Order().ToArray());
        ladder.Distinct().Count().ShouldBe(ladder.Count);
        Lab04Controls.SliderPositions(Lab04.ObservationsId).ShouldBe(ladder.Count);

        // Every integer 2..30 is a rung, so a drag passes each one.
        for (var n = 2; n <= 30; n++)
        {
            Lab04Controls.DragValue(Lab04.ObservationsId, n - 2).ShouldBe(n);
        }

        Lab04Controls.NextValue(Lab04.ObservationsId, 30, "ArrowUp").ShouldBe(35);
        Lab04Controls.NextValue(Lab04.ObservationsId, 10, "PageUp").ShouldBe(15);
        Lab04Controls.NextValue(Lab04.ObservationsId, 10, "End").ShouldBe(200);
        Lab04Controls.NextValue(Lab04.ObservationsId, 10, "Home").ShouldBe(2);
    }

    [Fact]
    public void Ladder_ObservationsHoldsCuratedAndProbeValues()
    {
        var ladder = Lab04Controls.Spec(Lab04.ObservationsId).Ladder!;

        // The default, the curated items' sizes (3, 100, 2) and the N* probes' sizes (50, 100, 200).
        foreach (var n in new double[] { 2, 3, 10, 50, 100, 200 })
        {
            ladder.ShouldContain(n);
        }

        ladder.ShouldContain(Lab04.Definition.Parameter(Lab04.ObservationsId).Default);
    }

    [Fact]
    public void Ladder_ReplicatesEndsAtOneAndTwoThousand()
    {
        var ladder = Lab04Controls.Spec(Lab04.ReplicatesId).Ladder!;
        ladder[0].ShouldBe(1);
        ladder[^1].ShouldBe(2_000);
        ladder.ShouldBe([1, 2, 5, 10, 20, 50, 100, 200, 500, 1_000, 2_000]);
        Lab04Controls.SliderPositions(Lab04.ReplicatesId).ShouldBe(ladder.Count);
        ladder.ShouldContain(Lab04.Definition.Parameter(Lab04.ReplicatesId).Default);
        Lab04Controls.NextValue(Lab04.ReplicatesId, 1, "PageUp").ShouldBe(10);
    }

    [Fact]
    public void Ladder_ConfidenceHitsEndsAndPresetValues()
    {
        var ladder = Lab04Controls.Spec(Lab04.ConfidenceId).Ladder!;
        ladder.Count.ShouldBe(68);
        ladder[0].ShouldBe(0.5);
        ladder[^1].ShouldBe(0.999);
        ladder.ShouldBe(ladder.Order().ToArray());
        ladder.Distinct().Count().ShouldBe(ladder.Count);

        // The rungs are exactly the literals: a drag to 0.95 gives 0.95, never 0.9500000000000001.
        foreach (var value in new[] { 0.5, 0.9, 0.95, 0.99, 0.999 })
        {
            ladder.ShouldContain(value);
            Lab04Controls.DragValue(Lab04.ConfidenceId, Lab04Controls.PositionOf(Lab04.ConfidenceId, value)).ShouldBe(value);
        }

        foreach (var preset in Lab04.Definition.Presets)
        {
            ladder.ShouldContain(preset.Values[Lab04.ConfidenceId], preset.Id);
        }

        // More travel near 0.99: 0.90 -> 0.905 and 0.99 -> 0.991 are one rung each.
        Lab04Controls.NextValue(Lab04.ConfidenceId, 0.9, "ArrowUp").ShouldBe(0.905);
        Lab04Controls.NextValue(Lab04.ConfidenceId, 0.99, "ArrowUp").ShouldBe(0.991);
        Lab04Controls.NextValue(Lab04.ConfidenceId, 0.95, "End").ShouldBe(0.999);
    }

    [Fact]
    public void Ladder_ConfidenceRungsHaveAtMostThreeDecimals()
    {
        foreach (var rung in Lab04Controls.ConfidenceLadder)
        {
            var text = rung.ToString("R", CultureInfo.InvariantCulture);
            var decimals = text.Contains('.', StringComparison.Ordinal) ? text.Length - text.IndexOf('.', StringComparison.Ordinal) - 1 : 0;
            decimals.ShouldBeLessThanOrEqualTo(3, text);
        }
    }

    [Fact]
    public void RangeLabels_AreStatic()
    {
        Lab04Controls.RangeLabels(Lab04.MuId).ShouldBe((NumberFormat.Plain(-10), "10"));
        Lab04Controls.RangeLabels(Lab04.SigmaId).ShouldBe(("0.1", "5"));
        Lab04Controls.RangeLabels(Lab04.ObservationsId).ShouldBe(("2", "200"));
        Lab04Controls.RangeLabels(Lab04.ConfidenceId).ShouldBe(("0.5", "0.999"));
        Lab04Controls.RangeLabels(Lab04.ReplicatesId).ShouldBe(("1", NumberFormat.Plain(2_000)));
    }

    [Fact]
    public void MethodControl_IsSegmentedStudentTAndNaiveZ()
    {
        Lab04Controls.Kind(Lab04.MethodId).ShouldBe(Lab04ControlKind.Segmented);
        Lab04Controls.Spec(Lab04.MethodId).ShouldBe(new ControlSpec(1, 1, 0, null));
        var parameter = Lab04.Definition.Parameter(Lab04.MethodId);
        parameter.Choices.Count.ShouldBe(2);
        Lab04Controls.NextChoice((int)Lab04Method.StudentT, parameter.Choices.Count, "ArrowRight").ShouldBe((int)Lab04Method.NaiveZ);
        Lab04Controls.NextChoice((int)Lab04Method.NaiveZ, parameter.Choices.Count, "ArrowRight").ShouldBe((int)Lab04Method.StudentT);
        En.Lab04.MethodName(Lab04Method.StudentT).ShouldBe("Student t");
        En.Lab04.MethodName(Lab04Method.NaiveZ).ShouldBe("Naive z");
    }
}
