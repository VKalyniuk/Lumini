using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB14's controls (spec Q-066, *Page and island* and the copy's *Panel*): the spec table, the
// sliders' steps and pages, the points ladder, the three checkboxes, the extra point's sliders shown
// only with the extra point on, the point labels and the static range labels.
public class Lab14ControlsTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string Nbsp = " ";

    [Fact]
    public void ControlSpec_EveryLab14Parameter_HasOne()
    {
        foreach (var parameter in Lab14.Definition.Parameters)
        {
            var spec = Lab14Controls.Spec(parameter.Id);
            spec.Step.ShouldBeGreaterThan(0, parameter.Id);
            spec.PageStep.ShouldBeGreaterThanOrEqualTo(spec.Step, parameter.Id);
        }

        // The copy's *Panel*: step / page / decimals.
        Lab14Controls.Spec(Lab14.InterceptId).ShouldBe(new ControlSpec(0.1, 1, 1, null));
        Lab14Controls.Spec(Lab14.SlopeId).ShouldBe(new ControlSpec(0.05, 0.25, 2, null));
        Lab14Controls.Spec(Lab14.NoiseId).ShouldBe(new ControlSpec(0.05, 0.25, 2, null));
        Lab14Controls.Spec(Lab14.HeteroskedasticityId).ShouldBe(new ControlSpec(0.05, 0.25, 2, null));
        Lab14Controls.Spec(Lab14.PointsId).ShouldBe(new ControlSpec(1, 3, 0, Lab14Controls.PointsLadder));
        Lab14Controls.Spec(Lab14.TrialInterceptId).ShouldBe(new ControlSpec(0.05, 0.5, 2, null));
        Lab14Controls.Spec(Lab14.TrialSlopeId).ShouldBe(new ControlSpec(0.01, 0.1, 2, null));
        Lab14Controls.Spec(Lab14.ExtraXId).ShouldBe(new ControlSpec(0.1, 1, 1, null));
        Lab14Controls.Spec(Lab14.ExtraYId).ShouldBe(new ControlSpec(0.1, 1, 1, null));
        foreach (var id in new[] { Lab14.ExtraId, Lab14.SquaresId, Lab14.ReverseId })
        {
            Lab14Controls.Spec(id).ShouldBe(new ControlSpec(1, 1, 0, null), id);
        }

        Should.Throw<ArgumentException>(() => Lab14Controls.Spec("p"));

        // In definition order: the extra point and the two views checkboxes, every number a slider.
        Lab14.Definition.Parameters.Select(p => Lab14Controls.Kind(p.Id)).ShouldBe(
        [
            Lab14ControlKind.Slider, Lab14ControlKind.Slider, Lab14ControlKind.Slider, Lab14ControlKind.Slider,
            Lab14ControlKind.Slider, Lab14ControlKind.Slider, Lab14ControlKind.Slider, Lab14ControlKind.Checkbox,
            Lab14ControlKind.Slider, Lab14ControlKind.Slider, Lab14ControlKind.Checkbox, Lab14ControlKind.Checkbox,
        ]);

        // A checkbox is checked at choice index 1, "on".
        foreach (var id in new[] { Lab14.ExtraId, Lab14.SquaresId, Lab14.ReverseId })
        {
            Lab14.Definition.Parameter(id).Choices[Lab14.On].ShouldBe("on", id);
        }

        // The panel's labels, in definition order, and its groups (the copy's *Panel*).
        Lab14.Definition.Parameters.Select(p => En.Lab14.ParameterLabel(p.Id)).ShouldBe(
        [
            "True intercept b₀", "True slope b₁", "Noise s", "Heteroskedasticity h", "Points n", "Intercept c₀",
            "Slope c₁", "Extra point", "x of the point", "y of the point", "Residual squares",
            "Reverse regression (x on y)",
        ]);
        new[] { En.Lab14.DataGroup, En.Lab14.TrialLineGroup, En.Lab14.ExtraPointGroup, En.Lab14.ShowGroup }
            .ShouldBe(["Data", "Your line", "Extra point", "Show"]);
        En.Lab14.FitOls.ShouldBe("Fit OLS");
        En.Lab14.FitOlsTooltip.ShouldBe("Set your line to the least-squares line.");
        En.Lab14.FitOlsClampNote.ShouldBe(
            "The least-squares line lies outside the slider range; your line stops at its edge.");
    }

    [Fact]
    public void Sliders_HaveTheDecidedStepsAndPages()
    {
        // b0: -5..5 by 0.1, page 1.
        Lab14Controls.SliderPositions(Lab14.InterceptId).ShouldBe(101);
        Lab14Controls.NextValue(Lab14.InterceptId, 1, "ArrowUp").ShouldBe(1.1);
        Lab14Controls.NextValue(Lab14.InterceptId, 1, "PageUp").ShouldBe(2);
        Lab14Controls.NextValue(Lab14.InterceptId, 1, "Home").ShouldBe(-5);
        Lab14Controls.NextValue(Lab14.InterceptId, 1, "End").ShouldBe(5);

        // b1: -3..3, s: 0..3 and h: 0..2, each by 0.05, page 0.25.
        Lab14Controls.SliderPositions(Lab14.SlopeId).ShouldBe(121);
        Lab14Controls.SliderPositions(Lab14.NoiseId).ShouldBe(61);
        Lab14Controls.SliderPositions(Lab14.HeteroskedasticityId).ShouldBe(41);
        foreach (var id in new[] { Lab14.SlopeId, Lab14.NoiseId, Lab14.HeteroskedasticityId })
        {
            Lab14Controls.NextValue(id, 1, "ArrowUp").ShouldBe(1.05, id);
            Lab14Controls.NextValue(id, 1, "PageUp").ShouldBe(1.25, id);
            Lab14Controls.NextValue(id, 1, "PageDown").ShouldBe(0.75, id);
        }

        // c0: -10..10 by 0.05, page 0.5; c1: -5..5 by 0.01, page 0.1.
        Lab14Controls.SliderPositions(Lab14.TrialInterceptId).ShouldBe(401);
        Lab14Controls.NextValue(Lab14.TrialInterceptId, 0, "ArrowUp").ShouldBe(0.05);
        Lab14Controls.NextValue(Lab14.TrialInterceptId, 0, "PageDown").ShouldBe(-0.5);
        Lab14Controls.DragValue(Lab14.TrialInterceptId, 1.02).ShouldBe(1);
        Lab14Controls.DragValue(Lab14.TrialInterceptId, 1.03).ShouldBe(1.05);
        Lab14Controls.SliderPositions(Lab14.TrialSlopeId).ShouldBe(1001);
        Lab14Controls.NextValue(Lab14.TrialSlopeId, 0.8, "ArrowUp").ShouldBe(0.81);
        Lab14Controls.NextValue(Lab14.TrialSlopeId, 0.8, "PageUp").ShouldBe(0.9);
        Lab14Controls.NextValue(Lab14.TrialSlopeId, 0.8, "End").ShouldBe(5);

        // x_o: -6..6 and y_o: -15..15, by 0.1, page 1.
        Lab14Controls.SliderPositions(Lab14.ExtraXId).ShouldBe(121);
        Lab14Controls.SliderPositions(Lab14.ExtraYId).ShouldBe(301);
        Lab14Controls.NextValue(Lab14.ExtraXId, 5, "ArrowDown").ShouldBe(4.9);
        Lab14Controls.NextValue(Lab14.ExtraYId, -5, "PageUp").ShouldBe(-4);

        // The label splits before its symbol; x_o, y_o and the switches have no symbol part.
        En.Lab14.ParameterLabelParts(Lab14.InterceptId).ShouldBe(("True intercept", "b₀"));
        En.Lab14.ParameterLabelParts(Lab14.NoiseId).ShouldBe(("Noise", "s"));
        En.Lab14.ParameterLabelParts(Lab14.TrialSlopeId).ShouldBe(("Slope", "c₁"));
        En.Lab14.ParameterLabelParts(Lab14.ExtraXId).ShouldBe(("x of the point", null));
        En.Lab14.ParameterLabelParts(Lab14.ExtraYId).ShouldBe(("y of the point", null));
        En.Lab14.ParameterLabelParts(Lab14.ExtraId).ShouldBe(("Extra point", null));
        En.Lab14.ParameterLabelParts(Lab14.SquaresId).ShouldBe(("Residual squares", null));
        En.Lab14.ParameterLabelParts(Lab14.ReverseId).ShouldBe(("Reverse regression (x on y)", null));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab14.ParameterSymbol(Lab14.ExtraId));
    }

    [Fact]
    public void Ladder_PointsHoldsDefaultAndCuratedValues()
    {
        var ladder = Lab14Controls.Spec(Lab14.PointsId).Ladder!;
        ladder.ShouldBe([3, 5, 10, 20, 30, 50, 100, 200, 500, 1_000]);
        ladder[0].ShouldBe(Lab14.Definition.Parameter(Lab14.PointsId).Min);
        ladder[^1].ShouldBe(Lab14.Definition.Parameter(Lab14.PointsId).Max);
        Lab14Controls.SliderPositions(Lab14.PointsId).ShouldBe(ladder.Count);

        // The default 50 and every n a Try this names (try-few's 5, try-no-slope's 30) are rungs.
        ladder.ShouldContain(Lab14.Definition.Parameter(Lab14.PointsId).Default);
        foreach (var item in Lab14.Definition.TryThis)
        {
            ladder.ShouldContain(item.Values[Lab14.PointsId], item.Id);
        }

        ladder.ShouldContain(5);
        ladder.ShouldContain(30);

        // An arrow moves one rung, a Page key three; Home and End are the static ends.
        Lab14Controls.NextValue(Lab14.PointsId, 50, "ArrowUp").ShouldBe(100);
        Lab14Controls.NextValue(Lab14.PointsId, 50, "ArrowDown").ShouldBe(30);
        Lab14Controls.NextValue(Lab14.PointsId, 50, "PageUp").ShouldBe(500);
        Lab14Controls.NextValue(Lab14.PointsId, 50, "PageDown").ShouldBe(10);
        Lab14Controls.NextValue(Lab14.PointsId, 50, "Home").ShouldBe(3);
        Lab14Controls.NextValue(Lab14.PointsId, 50, "End").ShouldBe(1_000);
    }

    [Fact]
    public void Labels_SayPoints()
    {
        En.Lab14.ParameterLabelParts(Lab14.PointsId).ShouldBe(("Points", "n"));
        En.Lab14.ParameterSymbol(Lab14.PointsId).ShouldBe("n");
        En.Lab14.WorkWarning(1_000).ShouldBe("n = 1" + Nbsp + "000 points");
        En.Lab14.PointsProgress(25, 50).ShouldBe("25 / 50 points");
        En.Lab14.PointsTooltip.ShouldBe(
            "Points drawn so far and the sample size n. With the extra point on, every readout uses it too.");
        En.Lab14.ScatterOutside(3, 50).ShouldBe("3 of 50 points beyond the chart's edges");
        En.Lab14.NeedsOnePoint.ShouldBe("Needs at least 1 point.");
        En.Lab14.NeedsTwoPoints.ShouldBe("Needs at least 2 points.");
        En.Lab14.NeedsThreePoints.ShouldBe("Needs at least 3 points.");
    }

    [Fact]
    public void RangeLabels_AreStatic()
    {
        Lab14Controls.RangeLabels(Lab14.InterceptId).ShouldBe(("−5", "5"));
        Lab14Controls.RangeLabels(Lab14.SlopeId).ShouldBe(("−3", "3"));
        Lab14Controls.RangeLabels(Lab14.NoiseId).ShouldBe(("0", "3"));
        Lab14Controls.RangeLabels(Lab14.HeteroskedasticityId).ShouldBe(("0", "2"));
        Lab14Controls.RangeLabels(Lab14.PointsId).ShouldBe(("3", NumberFormat.Plain(1_000)));
        Lab14Controls.RangeLabels(Lab14.PointsId).Max.ShouldBe("1" + NumberFormat.GroupSeparator + "000");
        Lab14Controls.RangeLabels(Lab14.TrialInterceptId).ShouldBe(("−10", "10"));
        Lab14Controls.RangeLabels(Lab14.TrialSlopeId).ShouldBe(("−5", "5"));
        Lab14Controls.RangeLabels(Lab14.ExtraXId).ShouldBe(("−6", "6"));
        Lab14Controls.RangeLabels(Lab14.ExtraYId).ShouldBe(("−15", "15"));

        // LAB14 has no product limit: every slider reaches its static maximum.
        Lab14Controls.SliderValue(Lab14.PointsId, Lab14Controls.SliderPositions(Lab14.PointsId) - 1).ShouldBe(1_000);
        Lab14Controls.SliderValue(Lab14.TrialSlopeId, Lab14Controls.SliderPositions(Lab14.TrialSlopeId) - 1).ShouldBe(5);
        var max = Lab14.Definition.Defaults().With(Lab14.PointsId, 1_000).With(Lab14.ExtraId, Lab14.On);
        Lab14.Definition.EffectiveMax(Lab14.PointsId, max).ShouldBe(1_000);

        // Refusals state the static range; the extra point's symbol is its whole label.
        Lab14Controls.Spec(Lab14.ExtraXId).RangeMessage(En.Lab, En.Lab14.ParameterSymbol(Lab14.ExtraXId), -6, 6)
            .ShouldBe("x of the point must be between −6 and 6.");
        Lab14Controls.Spec(Lab14.TrialSlopeId).RangeMessage(En.Lab, En.Lab14.ParameterSymbol(Lab14.TrialSlopeId), -5, 5)
            .ShouldBe("c₁ must be between −5 and 5.");
    }

    [Fact]
    public void Controls_ExtraSliders_ShowOnlyWhenExtraIsOn()
    {
        var off = Lab14.Definition.Defaults();
        var on = off.With(Lab14.ExtraId, Lab14.On);

        // x_o and y_o only while the extra point is on.
        foreach (var id in new[] { Lab14.ExtraXId, Lab14.ExtraYId })
        {
            Lab14Controls.IsShown(id, off).ShouldBeFalse(id);
            Lab14Controls.IsShown(id, on).ShouldBeTrue(id);
        }

        // Every other control is shown either way, the extra point's switch included.
        foreach (var id in Lab14.Definition.Parameters.Select(p => p.Id).Where(id => id is not (Lab14.ExtraXId or Lab14.ExtraYId)))
        {
            Lab14Controls.IsShown(id, off).ShouldBeTrue(id);
            Lab14Controls.IsShown(id, on).ShouldBeTrue(id);
        }

        Should.Throw<ArgumentException>(() => Lab14Controls.IsShown("p", off));
        Should.Throw<ArgumentNullException>(() => Lab14Controls.IsShown(Lab14.ExtraXId, null!));
    }
}
