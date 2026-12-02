using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// When the address bar is written (spec Q-006, Link; ENG-40): by frame timestamp.
public class UrlSyncPolicyTests
{
    [Fact]
    public void SettledChange_WritesOnce()
    {
        var policy = new UrlSyncPolicy();
        policy.ShouldWrite(0).ShouldBeFalse();

        policy.Report(UrlChange.Settled, 100);

        policy.ShouldWrite(100).ShouldBeTrue();
        policy.ShouldWrite(116).ShouldBeFalse();
        policy.ShouldWrite(5_000).ShouldBeFalse();
    }

    [Fact]
    public void Drag_WritesOnlyAfter300MsWithoutChange()
    {
        var policy = new UrlSyncPolicy();

        // Updates every 100 ms for a second: never 300 ms apart, so no write.
        for (var t = 0; t <= 1_000; t += 100)
        {
            policy.Report(UrlChange.Dragging, t);
            policy.ShouldWrite(t + 50).ShouldBeFalse();
        }

        policy.ShouldWrite(1_299).ShouldBeFalse();
        policy.ShouldWrite(1_300).ShouldBeTrue();
        policy.ShouldWrite(1_400).ShouldBeFalse();
    }

    [Fact]
    public void DragEnd_WritesImmediately()
    {
        var policy = new UrlSyncPolicy();
        policy.Report(UrlChange.Dragging, 0);
        policy.Report(UrlChange.Dragging, 50);

        policy.Report(UrlChange.DragEnded, 60);

        policy.ShouldWrite(60).ShouldBeTrue();
        policy.ShouldWrite(400).ShouldBeFalse();
    }

    [Fact]
    public void Playing_WritesOnlyOnPauseCompletionOrParameterChange()
    {
        var policy = new UrlSyncPolicy();

        for (var t = 0; t < 2_000; t += 16)
        {
            policy.Report(UrlChange.PlaybackProgress, t);
            policy.ShouldWrite(t).ShouldBeFalse();
        }

        policy.Report(UrlChange.Settled, 2_000);
        policy.ShouldWrite(2_000).ShouldBeTrue();
        policy.Report(UrlChange.PlaybackProgress, 2_016);
        policy.ShouldWrite(2_016).ShouldBeFalse();

        policy.Report(UrlChange.Paused, 2_500);
        policy.ShouldWrite(2_500).ShouldBeTrue();

        policy.Report(UrlChange.PlaybackProgress, 3_000);
        policy.ShouldWrite(3_000).ShouldBeFalse();
        policy.Report(UrlChange.Completed, 3_016);
        policy.ShouldWrite(3_016).ShouldBeTrue();
        policy.IsPending.ShouldBeFalse();
    }
}
