using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The readout roll (spec Q-006, Readouts; UX-12): 200 ms ease-out cubic on a discrete change.
public class ReadoutTweenTests
{
    [Fact]
    public void DiscreteChange_RollsOver200MsEaseOut()
    {
        var tween = new ReadoutTween(0);

        tween.Set(100, 1_000, ReadoutChange.Discrete, reducedMotion: false);

        tween.Target.ShouldBe(100);
        tween.ValueAt(1_000)!.Value.ShouldBe(0, 1e-9);
        // Half way in time is 87.5% of the way: 1 - (1 - 0.5)^3.
        tween.ValueAt(1_100)!.Value.ShouldBe(87.5, 1e-9);
        tween.IsRolling(1_100).ShouldBeTrue();
        tween.ValueAt(1_200).ShouldBe(100);
        tween.IsRolling(1_200).ShouldBeFalse();
        tween.ValueAt(5_000).ShouldBe(100);

        // A new change mid-roll starts from the value shown.
        tween.Set(0, 1_300, ReadoutChange.Discrete, reducedMotion: false);
        tween.Set(200, 1_400, ReadoutChange.Discrete, reducedMotion: false);
        tween.ValueAt(1_400)!.Value.ShouldBe(12.5, 1e-9);
    }

    [Fact]
    public void Drag_PlaybackOrReducedMotion_ShowsTargetAtOnce()
    {
        var tween = new ReadoutTween(0);

        tween.Set(10, 0, ReadoutChange.Drag, reducedMotion: false);
        tween.ValueAt(0).ShouldBe(10);
        tween.IsRolling(0).ShouldBeFalse();

        tween.Set(20, 10, ReadoutChange.Playback, reducedMotion: false);
        tween.ValueAt(10).ShouldBe(20);

        tween.Set(30, 20, ReadoutChange.Discrete, reducedMotion: true);
        tween.ValueAt(20).ShouldBe(30);
        tween.IsRolling(20).ShouldBeFalse();
    }

    [Fact]
    public void UndefinedToNumber_DoesNotRoll()
    {
        var tween = new ReadoutTween();
        tween.ValueAt(0).ShouldBeNull();

        tween.Set(5, 0, ReadoutChange.Discrete, reducedMotion: false);
        tween.ValueAt(0).ShouldBe(5);
        tween.IsRolling(0).ShouldBeFalse();

        tween.Set(null, 100, ReadoutChange.Discrete, reducedMotion: false);
        tween.ValueAt(100).ShouldBeNull();

        tween.Set(double.NaN, 200, ReadoutChange.Discrete, reducedMotion: false);
        tween.Target.ShouldBeNull();
        tween.Set(7, 300, ReadoutChange.Discrete, reducedMotion: false);
        tween.ValueAt(300).ShouldBe(7);
    }
}
