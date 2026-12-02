using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB02's controls (spec Q-011, Parameters and controls; DEC-50): the spec table, the
// observations ladder, the sequences slider and the band checkbox.
public class Lab02ControlsTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    [Fact]
    public void ControlSpec_EveryLab02Parameter_HasOne()
    {
        foreach (var parameter in Lab02.Definition.Parameters)
        {
            var spec = Lab02Controls.Spec(parameter.Id);
            spec.Step.ShouldBeGreaterThan(0, parameter.Id);
            spec.PageStep.ShouldBeGreaterThanOrEqualTo(spec.Step, parameter.Id);
        }

        // The catalogue rows as LAB01's.
        foreach (var id in new[]
        {
            Lab02.MuId, Lab02.SigmaId, Lab02.AId, Lab02.BId, Lab02.ExponentialRateId,
            Lab02.TrialsId, Lab02.ProbabilityId, Lab02.PoissonRateId,
        })
        {
            Lab02Controls.Spec(id).ShouldBe(Lab01Controls.Spec(id), id);
        }

        Lab02Controls.Spec(Lab02.CauchyLocationId).ShouldBe(new ControlSpec(0.1, 1, 1, null));
        Lab02Controls.Spec(Lab02.CauchyScaleId).ShouldBe(new ControlSpec(0.05, 0.5, 2, null));
        Lab02Controls.Spec(Lab02.SequencesId).ShouldBe(new ControlSpec(1, 5, 0, null));
        Lab02Controls.Spec(Lab02.ObservationsId).Ladder.ShouldBe(Lab01Controls.SampleSizeLadder);
        Lab02Controls.Kind(Lab02.XAxisId).ShouldBe(Lab02ControlKind.Segmented);
        Lab02Controls.Kind(Lab02.DistributionId).ShouldBe(Lab02ControlKind.Segmented);
        Lab02Controls.Kind(Lab02.SequencesId).ShouldBe(Lab02ControlKind.Slider);
    }

    [Fact]
    public void Ladder_ObservationsEndsAtOneAndHundredThousand()
    {
        var ladder = Lab02Controls.Spec(Lab02.ObservationsId).Ladder!;
        ladder[0].ShouldBe(1);
        ladder[^1].ShouldBe(100_000);
        Lab02Controls.SliderPositions(Lab02.ObservationsId).ShouldBe(16);
        Lab02Controls.SliderValue(Lab02.ObservationsId, 0).ShouldBe(1);
        Lab02Controls.SliderValue(Lab02.ObservationsId, 15).ShouldBe(100_000);
    }

    [Fact]
    public void Sequences_ArrowKey_MovesByOne()
    {
        Lab02Controls.NextValue(Lab02.SequencesId, 5, "ArrowUp").ShouldBe(6);
        Lab02Controls.NextValue(Lab02.SequencesId, 5, "ArrowRight").ShouldBe(6);
        Lab02Controls.NextValue(Lab02.SequencesId, 5, "ArrowDown").ShouldBe(4);
        Lab02Controls.NextValue(Lab02.SequencesId, 5, "ArrowLeft").ShouldBe(4);
        Lab02Controls.NextValue(Lab02.SequencesId, 1, "ArrowDown").ShouldBe(1);
        Lab02Controls.NextValue(Lab02.SequencesId, 50, "ArrowUp").ShouldBe(50);
    }

    [Fact]
    public void Sequences_PageKey_MovesByFive()
    {
        Lab02Controls.NextValue(Lab02.SequencesId, 5, "PageUp").ShouldBe(10);
        Lab02Controls.NextValue(Lab02.SequencesId, 10, "PageDown").ShouldBe(5);
        Lab02Controls.NextValue(Lab02.SequencesId, 48, "PageUp").ShouldBe(50);
        Lab02Controls.NextValue(Lab02.SequencesId, 3, "PageDown").ShouldBe(1);
    }

    [Fact]
    public void Sequences_HomeEnd_GoToOneAndFifty()
    {
        Lab02Controls.NextValue(Lab02.SequencesId, 17, "Home").ShouldBe(1);
        Lab02Controls.NextValue(Lab02.SequencesId, 17, "End").ShouldBe(50);
    }

    [Fact]
    public void Sequences_RangeLabels_AreOneAndFifty()
    {
        Lab02Controls.RangeLabels(Lab02.SequencesId).ShouldBe(("1", "50"));
    }

    [Fact]
    public void BandControl_IsCheckbox()
    {
        Lab02Controls.Kind(Lab02.BandId).ShouldBe(Lab02ControlKind.Checkbox);
        Lab02Controls.Band((int)Lab02Distribution.Normal, En.Lab02).ShouldBe((true, (string?)null));
    }

    [Fact]
    public void BandControl_UnderCauchy_IsNotSelectableWithReason()
    {
        var (selectable, reason) = Lab02Controls.Band((int)Lab02Distribution.Cauchy, En.Lab02);

        selectable.ShouldBeFalse();
        reason.ShouldBe(En.Lab02.BandUnavailable);
    }
}
