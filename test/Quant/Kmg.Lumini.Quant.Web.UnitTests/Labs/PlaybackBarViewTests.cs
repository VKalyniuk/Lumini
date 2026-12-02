using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The playback bar's shown view (spec Q-012, Playback bar renders on change; rule 3).
public class PlaybackBarViewTests
{
    private static readonly Seed SeedA = new(0x3f9a01c2);

    private static Playback Paused(int max = 5_000, int progress = 100, double speed = 1)
    {
        var playback = new Playback(max) { Speed = speed };
        playback.Seek(progress);
        return playback;
    }

    [Fact]
    public void Of_SameShownValues_AreEqual()
    {
        var first = PlaybackBarView.Of(Paused(), SeedA);
        var second = PlaybackBarView.Of(Paused(), new Seed(0x3f9a01c2));

        second.ShouldBe(first);
        (second == first).ShouldBeTrue();
        first.ShouldBe(new PlaybackBarView(PlaybackState.Paused, 100, 5_000, 1, SeedA));
    }

    [Fact]
    public void Of_StateProgressMaxSpeedOrSeedChanged_Differs()
    {
        var playback = Paused();
        var shown = PlaybackBarView.Of(playback, SeedA);

        playback.Play().ShouldBeTrue();
        PlaybackBarView.Of(playback, SeedA).ShouldNotBe(shown);

        PlaybackBarView.Of(Paused(progress: 101), SeedA).ShouldNotBe(shown);
        PlaybackBarView.Of(Paused(max: 6_000), SeedA).ShouldNotBe(shown);
        PlaybackBarView.Of(Paused(speed: 2), SeedA).ShouldNotBe(shown);
        PlaybackBarView.Of(Paused(), new Seed(1)).ShouldNotBe(shown);
    }
}
