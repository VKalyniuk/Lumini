using System.Globalization;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB01's controls (spec Q-006, Parameters and controls): steps, ladders, keys, drags and the
// Uniform stop.
public class Lab01ControlsTests
{
    [Fact]
    public void ControlSpec_EveryLab01Parameter_HasOne()
    {
        foreach (var parameter in Lab01.Definition.Parameters)
        {
            var spec = Lab01Controls.Spec(parameter.Id);
            spec.Step.ShouldBeGreaterThan(0, parameter.Id);
            spec.PageStep.ShouldBeGreaterThanOrEqualTo(spec.Step, parameter.Id);
        }

        Lab01Controls.Spec(Lab01.MuId).ShouldBe(new ControlSpec(0.1, 1, 1, null));
        Lab01Controls.Spec(Lab01.SigmaId).ShouldBe(new ControlSpec(0.05, 0.5, 2, null));
        Lab01Controls.Spec(Lab01.ExponentialRateId).ShouldBe(new ControlSpec(0.05, 0.5, 2, null));
        Lab01Controls.Spec(Lab01.TrialsId).ShouldBe(new ControlSpec(1, 10, 0, null));
        Lab01Controls.Spec(Lab01.ProbabilityId).ShouldBe(new ControlSpec(0.01, 0.1, 2, null));
        Lab01Controls.Spec(Lab01.PoissonRateId).ShouldBe(new ControlSpec(0.1, 1, 1, null));
        Lab01Controls.Spec(Lab01.BinsId).ShouldBe(new ControlSpec(1, 10, 0, null));
        Lab01Controls.Spec(Lab01.SampleSizeId).Ladder.ShouldBe(Lab01Controls.SampleSizeLadder);
    }

    [Fact]
    public void SliderValue_AnyIndex_FormatsWithoutRoundingNoise()
    {
        foreach (var parameter in Lab01.Definition.Parameters)
        {
            var decimals = Lab01Controls.Spec(parameter.Id).Decimals;
            for (var i = 0; i < Lab01Controls.SliderPositions(parameter.Id); i++)
            {
                var value = Lab01Controls.SliderValue(parameter.Id, i);
                var text = value.ToString("R", CultureInfo.InvariantCulture);
                var point = text.IndexOf('.');
                var fraction = point < 0 ? 0 : text.Length - point - 1;
                fraction.ShouldBeLessThanOrEqualTo(decimals, $"{parameter.Id}[{i}] = {text}");
                value.ShouldBeInRange(parameter.Min, parameter.Max);
            }
        }

        Lab01Controls.SliderValue(Lab01.MuId, 103).ShouldBe(0.3);
        Lab01Controls.SliderValue(Lab01.SigmaId, 0).ShouldBe(0.05);
        Lab01Controls.SliderPositions(Lab01.MuId).ShouldBe(201);
    }

    [Fact]
    public void Ladder_EndsAtParameterMinAndMax()
    {
        var n = Lab01.Definition.Parameter(Lab01.SampleSizeId);
        var ladder = Lab01Controls.SampleSizeLadder;

        ladder.Count.ShouldBe(16);
        ladder[0].ShouldBe(n.Min);
        ladder[^1].ShouldBe(n.Max);
        ladder.ShouldBe(
            [1, 2, 5, 10, 20, 50, 100, 200, 500, 1_000, 2_000, 5_000, 10_000, 20_000, 50_000, 100_000]);
        Lab01Controls.SliderPositions(Lab01.SampleSizeId).ShouldBe(16);
    }

    [Fact]
    public void NextValue_OffGridValue_MovesToNextGridValueInDirection()
    {
        Lab01Controls.NextValue(Lab01.MuId, 0.37, "ArrowUp").ShouldBe(0.4);
        Lab01Controls.NextValue(Lab01.MuId, 0.37, "ArrowRight").ShouldBe(0.4);
        Lab01Controls.NextValue(Lab01.MuId, 0.37, "ArrowDown").ShouldBe(0.3);
        Lab01Controls.NextValue(Lab01.MuId, 0.37, "ArrowLeft").ShouldBe(0.3);
        Lab01Controls.NextValue(Lab01.MuId, -0.37, "ArrowUp").ShouldBe(-0.3);
        Lab01Controls.NextValue(Lab01.MuId, 0.37, "PageUp").ShouldBe(1.3);

        Lab01Controls.NextValue(Lab01.SampleSizeId, 3_000, "ArrowUp").ShouldBe(5_000);
        Lab01Controls.NextValue(Lab01.SampleSizeId, 3_000, "ArrowDown").ShouldBe(2_000);
    }

    [Fact]
    public void NextValue_OnGrid_MovesByStep()
    {
        Lab01Controls.NextValue(Lab01.MuId, 0.4, "ArrowUp").ShouldBe(0.5);
        Lab01Controls.NextValue(Lab01.MuId, 0.3, "ArrowUp").ShouldBe(0.4);
        Lab01Controls.NextValue(Lab01.MuId, 0.4, "PageDown").ShouldBe(-0.6);
        Lab01Controls.NextValue(Lab01.SigmaId, 1, "ArrowDown").ShouldBe(0.95);
        Lab01Controls.NextValue(Lab01.ProbabilityId, 0.29, "ArrowUp").ShouldBe(0.3);
        Lab01Controls.NextValue(Lab01.TrialsId, 20, "PageUp").ShouldBe(30);
        Lab01Controls.NextValue(Lab01.SampleSizeId, 5_000, "ArrowUp").ShouldBe(10_000);

        Lab01Controls.NextValue(Lab01.MuId, 10, "ArrowUp").ShouldBe(10);
        Lab01Controls.NextValue(Lab01.MuId, 9.5, "PageUp").ShouldBe(10);
        Lab01Controls.NextValue(Lab01.MuId, 0, "Tab").ShouldBeNull();
    }

    [Fact]
    public void NextValue_HomeEnd_GoToRangeEnds()
    {
        Lab01Controls.NextValue(Lab01.MuId, 0.37, "Home").ShouldBe(-10);
        Lab01Controls.NextValue(Lab01.MuId, 0.37, "End").ShouldBe(10);
        Lab01Controls.NextValue(Lab01.SigmaId, 1, "Home").ShouldBe(0.05);
        Lab01Controls.NextValue(Lab01.SampleSizeId, 3_000, "Home").ShouldBe(1);
        Lab01Controls.NextValue(Lab01.SampleSizeId, 3_000, "End").ShouldBe(100_000);
    }

    [Fact]
    public void NextValue_LadderPageKey_MovesThreeRungs()
    {
        Lab01Controls.NextValue(Lab01.SampleSizeId, 5_000, "PageUp").ShouldBe(50_000);
        Lab01Controls.NextValue(Lab01.SampleSizeId, 5_000, "PageDown").ShouldBe(500);
        Lab01Controls.NextValue(Lab01.SampleSizeId, 3_000, "PageUp").ShouldBe(20_000);
        Lab01Controls.NextValue(Lab01.SampleSizeId, 50_000, "PageUp").ShouldBe(100_000);
        Lab01Controls.NextValue(Lab01.SampleSizeId, 2, "PageDown").ShouldBe(1);
    }

    [Fact]
    public void DragValue_SnapsToStep()
    {
        Lab01Controls.DragValue(Lab01.MuId, 0.37).ShouldBe(0.4);
        Lab01Controls.DragValue(Lab01.MuId, 0.33).ShouldBe(0.3);
        Lab01Controls.DragValue(Lab01.SigmaId, 0.73).ShouldBe(0.75);
        Lab01Controls.DragValue(Lab01.ProbabilityId, 0.304).ShouldBe(0.3);
        Lab01Controls.DragValue(Lab01.BinsId, 40.6).ShouldBe(41);
        Lab01Controls.DragValue(Lab01.MuId, 12).ShouldBe(10);
    }

    [Fact]
    public void DragValue_LadderSnapsToRung()
    {
        Lab01Controls.DragValue(Lab01.SampleSizeId, 11).ShouldBe(5_000);
        Lab01Controls.DragValue(Lab01.SampleSizeId, 10.6).ShouldBe(5_000);
        Lab01Controls.DragValue(Lab01.SampleSizeId, 10.4).ShouldBe(2_000);
        Lab01Controls.DragValue(Lab01.SampleSizeId, 20).ShouldBe(100_000);
        Lab01Controls.DragValue(Lab01.SampleSizeId, -1).ShouldBe(1);
        Lab01Controls.PositionOf(Lab01.SampleSizeId, 5_000).ShouldBe(11);
        Lab01Controls.PositionOf(Lab01.SampleSizeId, 3_000).ShouldBe(10);
    }

    [Fact]
    public void UniformStop_KeyAtLimit_StopsAtClosestGridValueKeepingMinGap()
    {
        // b at 1 with a = 0.37: Home on b would cross a; it stops at 0.4, the closest grid value
        // with b - a >= 0.01.
        var home = Lab01Controls.NextValue(Lab01.BId, 1, "Home")!.Value;
        Lab01Controls.UniformStop(Lab01.BId, 1, home, other: 0.37).ShouldBe(new ControlStop(0.4, true));

        // a at 0.8 with b = 1: End on a stops at 0.9.
        var end = Lab01Controls.NextValue(Lab01.AId, 0.8, "End")!.Value;
        Lab01Controls.UniformStop(Lab01.AId, 0.8, end, other: 1).ShouldBe(new ControlStop(0.9, true));

        // Already at the limit: it stays, with the boundary cue.
        Lab01Controls.UniformStop(Lab01.BId, 0.1, 0, other: 0).ShouldBe(new ControlStop(0.1, true));

        // A move that keeps the gap is not stopped.
        Lab01Controls.UniformStop(Lab01.BId, 1, 0.9, other: 0).ShouldBe(new ControlStop(0.9, false));
        Lab01Controls.UniformStop(Lab01.MuId, 1, 5, other: 0).ShouldBe(new ControlStop(5, false));
    }

    [Fact]
    public void UniformStop_DragAtLimit_StopsKeepingMinGap()
    {
        var dragged = Lab01Controls.DragValue(Lab01.BId, 0.2);
        var stop = Lab01Controls.UniformStop(Lab01.BId, 1, dragged, other: 0.5);

        stop.ShouldBe(new ControlStop(0.6, true));
        (stop.Value - 0.5).ShouldBeGreaterThanOrEqualTo(Lab01.MinUniformWidth);

        var up = Lab01Controls.UniformStop(Lab01.AId, -1, Lab01Controls.DragValue(Lab01.AId, 3), other: 2);
        up.ShouldBe(new ControlStop(1.9, true));
    }

    [Fact]
    public void NextChoice_Arrows_MoveAndWrapAroundTheGroup()
    {
        Lab01Controls.NextChoice(0, 5, "ArrowRight").ShouldBe(1);
        Lab01Controls.NextChoice(0, 5, "ArrowDown").ShouldBe(1);
        Lab01Controls.NextChoice(2, 5, "ArrowLeft").ShouldBe(1);
        Lab01Controls.NextChoice(2, 5, "ArrowUp").ShouldBe(1);
        Lab01Controls.NextChoice(4, 5, "ArrowRight").ShouldBe(0);
        Lab01Controls.NextChoice(0, 5, "ArrowLeft").ShouldBe(4);
        Lab01Controls.NextChoice(1, 2, "ArrowRight").ShouldBe(0);
    }

    [Theory]
    [InlineData("Home")]
    [InlineData("End")]
    [InlineData("PageUp")]
    [InlineData(" ")]
    [InlineData("Tab")]
    public void NextChoice_OtherKeys_PassThrough(string key) =>
        Lab01Controls.NextChoice(1, 5, key).ShouldBeNull();

    [Fact]
    public void SplitRepeat_RepeatPrefix_ReturnsKeyAndTrue()
    {
        Lab01Controls.SplitRepeat("Repeat+ArrowUp").ShouldBe(("ArrowUp", true));
        Lab01Controls.SplitRepeat("Repeat+PageDown").ShouldBe(("PageDown", true));
    }

    [Fact]
    public void SplitRepeat_PlainKey_ReturnsKeyAndFalse()
    {
        Lab01Controls.SplitRepeat("ArrowUp").ShouldBe(("ArrowUp", false));
        Lab01Controls.SplitRepeat("Home").ShouldBe(("Home", false));
    }

    [Fact]
    public void SliderKey_RepeatOnChoice_IsDiscrete()
    {
        var (key, repeat) = Lab01Controls.SplitRepeat("Repeat+ArrowRight");

        Lab01Controls.KeyTakesDragPath(ParameterKind.Choice, repeat).ShouldBeFalse();
        Lab01Controls.NextChoice(0, 5, key).ShouldBe(1);
        Lab01Controls.KeyTakesDragPath(ParameterKind.Real, repeat).ShouldBeTrue();
        Lab01Controls.KeyTakesDragPath(ParameterKind.Real, repeat: false).ShouldBeFalse();
    }

    [Fact]
    public void SpeedLadder_IsTheNineStops()
    {
        Lab01Controls.SpeedLadder.ShouldBe([0.25, 0.5, 1, 2, 4, 8, 16, 32, 64]);
        Lab01Controls.SpeedLadder.ShouldBe(Playback.Speeds);
    }
}
