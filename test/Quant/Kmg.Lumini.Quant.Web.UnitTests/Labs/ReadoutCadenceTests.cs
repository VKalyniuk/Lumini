using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// When the readouts refresh and announce (spec Q-009, rule 15): by frame timestamp.
public class ReadoutCadenceTests
{
    private static ReadoutFrame Moving(double t, bool provisional = true, bool reducedMotion = false) =>
        new(t, Drew: true, Provisional: provisional, ContinuousMove: true, Playing: false, ReducedMotion: reducedMotion);

    private static ReadoutFrame Settled(double t, bool drew = false, bool provisional = false, bool playing = false, bool reducedMotion = false) =>
        new(t, Drew: drew, Provisional: provisional, ContinuousMove: false, Playing: playing, ReducedMotion: reducedMotion);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ContinuousMove_RefreshesAtMostEvery100Ms(bool reducedMotion)
    {
        var cadence = new ReadoutCadence();
        var refreshedAt = new List<double>();

        // A drag drawing every 16 ms for half a second.
        for (var t = 0; t <= 500; t += 16)
        {
            var decision = cadence.Decide(Moving(t, reducedMotion: reducedMotion));
            decision.Announce.ShouldBeFalse();
            if (decision.Refresh)
            {
                refreshedAt.Add(t);
            }
        }

        refreshedAt.ShouldBe([0, 112, 224, 336, 448]);
    }

    [Fact]
    public void Release_BeforeComplete_KeepsProvisionalAndAnnouncesNothing()
    {
        var cadence = new ReadoutCadence();
        cadence.Decide(Moving(0)).Refresh.ShouldBeTrue();

        // Released; the frames keep filling, still provisional, long past any cadence.
        for (var t = 16; t <= 400; t += 16)
        {
            cadence.Decide(Settled(t, drew: t % 32 == 0, provisional: true)).ShouldBe(default);
            cadence.IsPending.ShouldBeTrue();
        }
    }

    [Fact]
    public void Release_FirstCompleteFrame_RefreshesAtOnceNotDelayedByCadence()
    {
        var cadence = new ReadoutCadence();
        cadence.Decide(Moving(0)).Refresh.ShouldBeTrue();
        cadence.Decide(Moving(16)).Refresh.ShouldBeFalse();

        // Released while playing: the first complete frame, 32 ms after the last refresh, is not
        // held to the 100 ms cadence; it refreshes and announces at once, once.
        cadence.Decide(Settled(32, drew: true, provisional: true, playing: true)).ShouldBe(default);
        cadence.Decide(Settled(48, drew: true, playing: true)).ShouldBe(new ReadoutDecision(Refresh: true, Announce: true));
        cadence.IsPending.ShouldBeFalse();
        cadence.Decide(Settled(64, playing: true)).ShouldBe(default);
    }

    [Fact]
    public void Release_MoveAlreadyShowedFinalValues_RefreshesAndAnnouncesOnce()
    {
        var cadence = new ReadoutCadence();

        // A bins drag: every frame complete, the last one refreshed.
        cadence.Decide(Moving(0, provisional: false)).Refresh.ShouldBeTrue();

        cadence.Decide(Settled(16)).ShouldBe(new ReadoutDecision(Refresh: true, Announce: true));
        cadence.Decide(Settled(32)).ShouldBe(default);
    }

    [Fact]
    public void Playing_RefreshesAtMostEvery100MsAndAnnounces()
    {
        var cadence = new ReadoutCadence();
        var refreshedAt = new List<double>();

        for (var t = 0; t <= 300; t += 16)
        {
            var decision = cadence.Decide(Settled(t, drew: true, playing: true));
            decision.Announce.ShouldBe(decision.Refresh);
            if (decision.Refresh)
            {
                refreshedAt.Add(t);
            }
        }

        refreshedAt.ShouldBe([0, 112, 224]);
    }

    [Fact]
    public void PlayingReducedMotion_FollowsEveryStageRedraw()
    {
        var cadence = new ReadoutCadence();

        cadence.Decide(Settled(0, drew: true, playing: true, reducedMotion: true)).Refresh.ShouldBeTrue();
        cadence.Decide(Settled(16, playing: true, reducedMotion: true)).Refresh.ShouldBeFalse();
        cadence.Decide(Settled(500, drew: true, playing: true, reducedMotion: true)).Refresh.ShouldBeTrue();
        cadence.Decide(Settled(510, drew: true, playing: true, reducedMotion: true)).Refresh.ShouldBeTrue();
    }

    [Fact]
    public void NotPlaying_RefreshesAtOnceOnEveryDraw()
    {
        var cadence = new ReadoutCadence();

        cadence.Decide(Settled(0, drew: true)).ShouldBe(new ReadoutDecision(Refresh: true, Announce: true));
        cadence.Decide(Settled(16, drew: true)).ShouldBe(new ReadoutDecision(Refresh: true, Announce: true));
        cadence.Decide(Settled(32)).ShouldBe(default);
    }

    [Fact]
    public void Invalidate_WithoutDraw_RefreshesNextFrame()
    {
        var cadence = new ReadoutCadence();

        cadence.Invalidate();

        cadence.IsPending.ShouldBeTrue();
        cadence.Decide(Settled(0)).Refresh.ShouldBeTrue();
    }
}
