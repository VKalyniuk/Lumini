using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// Playback (spec Q-006, Playback): states, speeds and the frame-timestamp advance.
public class PlaybackTests
{
    private const double OneX = 250;

    private static Playback Playing(int max = 5_000, double speed = 1)
    {
        var playback = new Playback(max) { Speed = speed };
        playback.Play().ShouldBeTrue();
        playback.Advance(0, OneX, max).ShouldBe(0);
        return playback;
    }

    [Fact]
    public void New_IsReadyAtZero()
    {
        var playback = new Playback(5_000);

        playback.State.ShouldBe(PlaybackState.Ready);
        playback.Progress.ShouldBe(0);
        playback.Max.ShouldBe(5_000);
        playback.Speed.ShouldBe(1);
    }

    [Fact]
    public void Play_FromReady_IsPlaying()
    {
        var playback = new Playback(5_000);

        playback.Play().ShouldBeTrue();

        playback.State.ShouldBe(PlaybackState.Playing);
        playback.Play().ShouldBeFalse();
    }

    [Fact]
    public void Advance_AtOneX_Adds250PerSecond()
    {
        var playback = Playing();

        var added = 0;
        for (var frame = 1; frame <= 60; frame++)
        {
            added += playback.Advance(frame * 1000.0 / 60, OneX, 5_000);
        }

        added.ShouldBe(250);
        playback.Progress.ShouldBe(250);
    }

    [Fact]
    public void Advance_FractionalUnits_CarryAcrossFrames()
    {
        var playback = Playing(speed: 0.25);

        // 62.5 units a second: 0.625 per 10 ms frame.
        playback.Advance(10, OneX, 5_000).ShouldBe(0);
        playback.Advance(20, OneX, 5_000).ShouldBe(1);
        playback.Advance(30, OneX, 5_000).ShouldBe(0);
        playback.Advance(40, OneX, 5_000).ShouldBe(1);
        playback.Progress.ShouldBe(2);
    }

    [Fact]
    public void Advance_AtHighSpeed_BatchesUnitsWithoutLoss()
    {
        var playback = Playing(max: 100_000, speed: 64);

        for (var frame = 1; frame <= 144; frame++)
        {
            playback.Advance(frame * 1000.0 / 144, OneX, 100_000);
        }

        playback.Progress.ShouldBe(16_000);
    }

    [Fact]
    public void Advance_LongGap_IsCapped()
    {
        var playback = Playing();

        var added = playback.Advance(60_000, OneX, 5_000);

        // At most one frame's worth: 50 ms at 250 a second.
        added.ShouldBe((int)(OneX * Playback.MaxFrameMs / 1000));
        playback.State.ShouldBe(PlaybackState.Playing);
    }

    [Fact]
    public void Advance_ReachingMax_IsCompleted()
    {
        var playback = Playing(max: 10, speed: 64);

        var added = playback.Advance(50, OneX, 10);

        added.ShouldBe(10);
        playback.Progress.ShouldBe(10);
        playback.State.ShouldBe(PlaybackState.Completed);
        playback.Advance(100, OneX, 10).ShouldBe(0);
        playback.Play().ShouldBeFalse();
    }

    [Fact]
    public void Pause_ThenAdvance_DoesNotMove()
    {
        var playback = Playing();
        playback.Advance(40, OneX, 5_000);
        var at = playback.Progress;

        playback.Pause().ShouldBeTrue();

        playback.Advance(80, OneX, 5_000).ShouldBe(0);
        playback.Progress.ShouldBe(at);
        playback.State.ShouldBe(PlaybackState.Paused);

        // Resuming counts time from the next frame, not from the pause.
        playback.Play().ShouldBeTrue();
        playback.Advance(10_000, OneX, 5_000).ShouldBe(0);
        playback.Advance(10_040, OneX, 5_000).ShouldBe(10);
    }

    [Fact]
    public void Step_AddsOneUnit()
    {
        var playback = new Playback(2);

        playback.Step().ShouldBeTrue();
        playback.Progress.ShouldBe(1);
        playback.State.ShouldBe(PlaybackState.Paused);

        playback.Step().ShouldBeTrue();
        playback.State.ShouldBe(PlaybackState.Completed);
        playback.Step().ShouldBeFalse();
        playback.Progress.ShouldBe(2);
    }

    [Fact]
    public void Restart_IsReadyAtZero()
    {
        var playback = Playing(speed: 8);
        playback.Advance(40, OneX, 5_000);

        playback.Restart();

        playback.State.ShouldBe(PlaybackState.Ready);
        playback.Progress.ShouldBe(0);
        playback.Speed.ShouldBe(8);
    }

    [Fact]
    public void RunToEnd_IsCompletedAtMax()
    {
        var playback = new Playback(5_000);

        playback.RunToEnd();

        playback.Progress.ShouldBe(5_000);
        playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void Seek_AnyProgress_SetsIt()
    {
        var playback = new Playback(5_000);

        playback.Seek(1_234);
        playback.Progress.ShouldBe(1_234);
        playback.State.ShouldBe(PlaybackState.Paused);

        playback.Seek(5_000);
        playback.State.ShouldBe(PlaybackState.Completed);

        playback.Seek(0);
        playback.State.ShouldBe(PlaybackState.Ready);

        playback.Seek(99_999);
        playback.Progress.ShouldBe(5_000);

        var playing = Playing();
        playing.Seek(100);
        playing.Progress.ShouldBe(100);
        playing.State.ShouldBe(PlaybackState.Playing);
    }

    [Fact]
    public void ClampTo_SmallerMax_ClampsAndCompletesIfAtEnd()
    {
        var playback = new Playback(5_000);
        playback.Seek(3_000);

        playback.ClampTo(10_000);
        playback.Progress.ShouldBe(3_000);
        playback.State.ShouldBe(PlaybackState.Paused);

        playback.ClampTo(1_000);
        playback.Progress.ShouldBe(1_000);
        playback.Max.ShouldBe(1_000);
        playback.State.ShouldBe(PlaybackState.Completed);

        playback.ClampTo(2_000);
        playback.Progress.ShouldBe(1_000);
        playback.State.ShouldBe(PlaybackState.Paused);
    }

    [Fact]
    public void Fail_KeepsProgressAndIsFailed()
    {
        var playback = Playing();
        playback.Advance(40, OneX, 5_000);
        var at = playback.Progress;

        playback.Fail("compute-error");

        playback.State.ShouldBe(PlaybackState.Failed);
        playback.FailureReason.ShouldBe("compute-error");
        playback.Progress.ShouldBe(at);
        playback.Advance(80, OneX, 5_000).ShouldBe(0);
        playback.Play().ShouldBeFalse();
    }

    [Fact]
    public void Pin_SetsMaxAndProgressAndCompletes()
    {
        var playback = new Playback(10) { Speed = 4 };
        playback.Seek(3);

        playback.Pin(50);

        playback.Max.ShouldBe(50);
        playback.Progress.ShouldBe(50);
        playback.State.ShouldBe(PlaybackState.Completed);
        playback.Speed.ShouldBe(4);
    }

    [Fact]
    public void Pin_Failed_ClearsFailed()
    {
        var playback = new Playback(50);
        playback.Pin(50);
        playback.Fail("compute-error");

        playback.Pin(50);

        playback.State.ShouldBe(PlaybackState.Completed);
        playback.FailureReason.ShouldBeNull();
        playback.Progress.ShouldBe(50);
    }

    [Fact]
    public void Pin_ResetsTiming()
    {
        // 0.25x: 62.5 units a second, so a 40 ms frame leaves a carry of 2.5 units.
        var playback = Playing(speed: 0.25);
        playback.Advance(40, OneX, 5_000).ShouldBe(2);

        playback.Pin(5_000);

        // From the pin a new play starts with no timestamp and no carry: its first frame only
        // records the timestamp, and 40 ms then add exactly 2 units again.
        playback.ClampTo(10_000);
        playback.Play().ShouldBeTrue();
        playback.Advance(1_000, OneX, 10_000).ShouldBe(0);
        playback.Advance(1_040, OneX, 10_000).ShouldBe(2);
    }

    [Fact]
    public void Pin_Negative_Throws() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new Playback(10).Pin(-1));

    [Fact]
    public void Speed_OutsideTheNineStops_Throws() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new Playback(10) { Speed = 3 });

    [Fact]
    public void IsDue_ThrottlesByInterval()
    {
        Playback.IsDue(null, 0, Playback.ReadoutIntervalMs).ShouldBeTrue();
        Playback.IsDue(0, 99, Playback.ReadoutIntervalMs).ShouldBeFalse();
        Playback.IsDue(0, 100, Playback.ReadoutIntervalMs).ShouldBeTrue();
        Playback.IsDue(0, 499, Playback.ReducedMotionIntervalMs).ShouldBeFalse();
        Playback.IsDue(0, 500, Playback.ReducedMotionIntervalMs).ShouldBeTrue();
    }
}
