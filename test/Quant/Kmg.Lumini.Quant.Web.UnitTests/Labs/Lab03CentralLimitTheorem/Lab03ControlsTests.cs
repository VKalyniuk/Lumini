using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB03's controls (spec Q-014, Contracts and rule 4): the spec table, the n and reps ladders,
// the static range labels, the Show segmented control and the product stop.
public class Lab03ControlsTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    [Fact]
    public void ControlSpec_EveryLab03Parameter_HasOne()
    {
        foreach (var parameter in Lab03.Definition.Parameters)
        {
            var spec = Lab03Controls.Spec(parameter.Id);
            spec.Step.ShouldBeGreaterThan(0, parameter.Id);
            spec.PageStep.ShouldBeGreaterThanOrEqualTo(spec.Step, parameter.Id);
        }

        // The catalogue rows as LAB01's.
        foreach (var id in new[]
        {
            Lab03.MuId, Lab03.SigmaId, Lab03.AId, Lab03.BId, Lab03.ExponentialRateId,
            Lab03.TrialsId, Lab03.ProbabilityId, Lab03.PoissonRateId,
        })
        {
            Lab03Controls.Spec(id).ShouldBe(Lab01Controls.Spec(id), id);
            Lab03Controls.Kind(id).ShouldBe(Lab03ControlKind.Slider, id);
        }

        Lab03Controls.Kind(Lab03.DistributionId).ShouldBe(Lab03ControlKind.Segmented);
        Lab03Controls.Kind(Lab03.ObservationsId).ShouldBe(Lab03ControlKind.Slider);
        Lab03Controls.Kind(Lab03.ReplicatesId).ShouldBe(Lab03ControlKind.Slider);
        Should.Throw<ArgumentException>(() => Lab03Controls.Spec("seqs"));
    }

    [Fact]
    public void Ladder_ObservationsEndsAtOneAndFiveHundred()
    {
        var ladder = Lab03Controls.Spec(Lab03.ObservationsId).Ladder!;
        ladder[0].ShouldBe(1);
        ladder[^1].ShouldBe(500);
        ladder.ShouldBe(ladder.Order().ToArray());
        ladder.Distinct().Count().ShouldBe(ladder.Count);
        Lab03Controls.SliderPositions(Lab03.ObservationsId).ShouldBe(ladder.Count);
        Lab03Controls.SliderValue(Lab03.ObservationsId, 0).ShouldBe(1);
        Lab03Controls.SliderValue(Lab03.ObservationsId, ladder.Count - 1).ShouldBe(500);

        // A drag from 1 to 50 passes every integer (doc 04's signature interaction): positions 0..49.
        for (var n = 1; n <= 50; n++)
        {
            Lab03Controls.DragValue(Lab03.ObservationsId, n - 1).ShouldBe(n);
        }

        // An arrow moves one rung, a Page key five; End is the static maximum (the product stop is the session's).
        Lab03Controls.NextValue(Lab03.ObservationsId, 30, "ArrowUp").ShouldBe(31);
        Lab03Controls.NextValue(Lab03.ObservationsId, 30, "ArrowDown").ShouldBe(29);
        Lab03Controls.NextValue(Lab03.ObservationsId, 30, "PageUp").ShouldBe(35);
        Lab03Controls.NextValue(Lab03.ObservationsId, 50, "PageUp").ShouldBe(100);
        Lab03Controls.NextValue(Lab03.ObservationsId, 30, "End").ShouldBe(500);
        Lab03Controls.NextValue(Lab03.ObservationsId, 30, "Home").ShouldBe(1);
    }

    [Fact]
    public void Ladder_ReplicatesEndsAtOneAndTwentyThousand()
    {
        var ladder = Lab03Controls.Spec(Lab03.ReplicatesId).Ladder!;
        ladder[0].ShouldBe(1);
        ladder[^1].ShouldBe(20_000);
        ladder.ShouldBe(ladder.Order().ToArray());
        Lab03Controls.SliderPositions(Lab03.ReplicatesId).ShouldBe(ladder.Count);

        // The default R is a rung, and so is each R the product limit allows at an n rung.
        ladder.ShouldContain(Lab03.Definition.Parameter(Lab03.ReplicatesId).Default);
        Lab03Controls.SliderValue(Lab03.ReplicatesId, Lab03Controls.PositionOf(Lab03.ReplicatesId, 4_000)).ShouldBe(4_000);

        // At n = 500 a drag to 20 000 stops at the 4 000 rung with the boundary cue (R4).
        var values = Lab03.Definition.Defaults().With(Lab03.ObservationsId, 500).With(Lab03.ReplicatesId, 1_000);
        Lab03Controls.EffectiveMax(Lab03.ReplicatesId, values).ShouldBe(4_000);
        Lab03Controls.ProductStop(Lab03.ReplicatesId, 1_000, 20_000, values).ShouldBe(new ControlStop(4_000, true));
        Lab03Controls.ProductStop(Lab03.ReplicatesId, 1_000, 2_000, values).ShouldBe(new ControlStop(2_000, false));

        // n follows R the same way: at R = 20 000 its maximum is 100, a rung.
        var many = Lab03.Definition.Defaults().With(Lab03.ReplicatesId, 20_000);
        Lab03Controls.ProductStop(Lab03.ObservationsId, 50, 500, many).ShouldBe(new ControlStop(100, true));

        // A parameter outside the product limit is unchanged.
        Lab03Controls.ProductStop(Lab03.ExponentialRateId, 1, 5, many).ShouldBe(new ControlStop(5, false));
    }

    [Fact]
    public void RangeLabels_AreStatic()
    {
        Lab03Controls.RangeLabels(Lab03.ObservationsId).ShouldBe(("1", "500"));
        Lab03Controls.RangeLabels(Lab03.ReplicatesId).ShouldBe(("1", NumberFormat.Plain(20_000)));

        // Whatever the other size, the labels and the slider stay; only the stop moves.
        var values = Lab03.Definition.Defaults().With(Lab03.ReplicatesId, 20_000);
        Lab03Controls.EffectiveMax(Lab03.ObservationsId, values).ShouldBe(100);
        Lab03Controls.RangeLabels(Lab03.ObservationsId).ShouldBe(("1", "500"));
        Lab03Controls.SliderValue(Lab03.ObservationsId, Lab03Controls.SliderPositions(Lab03.ObservationsId) - 1).ShouldBe(500);
    }

    [Fact]
    public void ShowControl_IsSegmentedZAndRawMeans()
    {
        Lab03Controls.Kind(Lab03.ShowId).ShouldBe(Lab03ControlKind.Segmented);
        Lab03Controls.Spec(Lab03.ShowId).ShouldBe(new ControlSpec(1, 1, 0, null));
        var parameter = Lab03.Definition.Parameter(Lab03.ShowId);
        parameter.Choices.Count.ShouldBe(2);
        Lab03Controls.NextChoice((int)Lab03Show.Z, parameter.Choices.Count, "ArrowRight").ShouldBe((int)Lab03Show.Mean);
        Lab03Controls.NextChoice((int)Lab03Show.Mean, parameter.Choices.Count, "ArrowRight").ShouldBe((int)Lab03Show.Z);
        En.Lab03.ShowName(Lab03Show.Z).ShouldBe("Z");
        En.Lab03.ShowName(Lab03Show.Mean).ShouldBe("Raw means");
    }
}
