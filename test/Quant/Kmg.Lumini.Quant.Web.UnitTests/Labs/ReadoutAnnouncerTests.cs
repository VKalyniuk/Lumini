using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The readouts' live region (spec Q-006, Readouts; A11Y-06): final values, at most once a second.
public class ReadoutAnnouncerTests
{
    [Fact]
    public void Playing_AnnouncesAtMostOncePerSecond()
    {
        var announcer = new ReadoutAnnouncer();
        announcer.Report("Observations 0 / 5 000");
        announcer.Poll(0).ShouldBeNull();

        var announced = new List<double>();
        for (var t = 16; t <= 3_000; t += 16)
        {
            announcer.Report($"Observations {t / 4} / 5 000");
            if (announcer.Poll(t) is not null)
            {
                announced.Add(t);
            }
        }

        announced.Count.ShouldBe(3);
        for (var i = 1; i < announced.Count; i++)
        {
            (announced[i] - announced[i - 1]).ShouldBeGreaterThanOrEqualTo(ReadoutAnnouncer.MinIntervalMs);
        }
    }

    [Fact]
    public void Announces_FinalValuesOnly()
    {
        // The caller reports the tween's target, never a rolling intermediate.
        var tween = new ReadoutTween(1.0);
        var announcer = new ReadoutAnnouncer();
        announcer.Report($"Sample mean {tween.Target}");

        tween.Set(2.0, 0, ReadoutChange.Discrete, reducedMotion: false);
        announcer.Report($"Sample mean {tween.Target}");
        tween.ValueAt(100).ShouldNotBe(2.0);

        announcer.Poll(100).ShouldBe("Sample mean 2");

        // Within the second, reports pile up and only the newest is announced.
        announcer.Report("Sample mean 3");
        announcer.Report("Sample mean 4");
        announcer.Poll(600).ShouldBeNull();
        announcer.Poll(1_100).ShouldBe("Sample mean 4");

        // The same text is not announced twice.
        announcer.Report("Sample mean 4");
        announcer.Poll(5_000).ShouldBeNull();
    }

    [Fact]
    public void IsPending_UntilTheReportIsAnnounced()
    {
        var announcer = new ReadoutAnnouncer();
        announcer.Report("Observations 0 / 5 000");
        announcer.IsPending.ShouldBeFalse("the baseline is not announced");

        announcer.Report("Observations 1 / 5 000");
        announcer.Poll(0).ShouldNotBeNull();
        announcer.IsPending.ShouldBeFalse();

        announcer.Report("Observations 2 / 5 000");
        announcer.IsPending.ShouldBeTrue();
        announcer.Poll(500).ShouldBeNull();
        announcer.IsPending.ShouldBeTrue("a report inside the second waits for its turn");

        announcer.Poll(1_000).ShouldBe("Observations 2 / 5 000");
        announcer.IsPending.ShouldBeFalse();
    }

    [Fact]
    public void Announcer_WhileProvisional_AnnouncesNothing()
    {
        // Spec Q-009, rule 20: the live region carries final values only.
        var announcer = new ReadoutAnnouncer();
        announcer.Report("Observations 1 000 / 5 000", provisional: true);
        announcer.Report("Observations 0 / 5 000");
        announcer.IsPending.ShouldBeFalse("a provisional report is not the baseline");

        // A final report waiting for its turn is dropped once the view turns provisional.
        announcer.Report("Observations 2 500 / 5 000");
        announcer.IsPending.ShouldBeTrue();
        for (var t = 0; t <= 5_000; t += 16)
        {
            announcer.Report($"Observations {t} / 5 000", provisional: true);
            announcer.IsPending.ShouldBeFalse();
            announcer.Poll(t).ShouldBeNull();
        }

        // The first complete result is announced as usual.
        announcer.Report("Observations 5 000 / 5 000");
        announcer.Poll(5_016).ShouldBe("Observations 5 000 / 5 000");
    }

    // Spec Q-025, F02 (DEC-181): a Try this's one-shot note goes before the readouts' report.
    [Fact]
    public void Poll_NoteWithPendingReport_ReturnsNoteThenReportAfterInterval()
    {
        var announcer = new ReadoutAnnouncer();
        announcer.Report("Sample mean 1");
        announcer.Report("Sample mean 2");
        announcer.Note("Set up: Small samples are noisy.");

        announcer.Poll(0).ShouldBe("Set up: Small samples are noisy.");
        announcer.Poll(500).ShouldBeNull();
        announcer.Poll(1_000).ShouldBe("Sample mean 2");
    }

    [Fact]
    public void Poll_NoteAnnounced_NotReturnedAgain()
    {
        var announcer = new ReadoutAnnouncer();
        announcer.Note("Set up: Small samples are noisy.");

        announcer.Poll(0).ShouldBe("Set up: Small samples are noisy.");
        announcer.Poll(5_000).ShouldBeNull();
        announcer.IsPending.ShouldBeFalse();
    }

    [Fact]
    public void Report_ProvisionalAfterNote_KeepsNote()
    {
        var announcer = new ReadoutAnnouncer();
        announcer.Report("Sample mean 1");
        announcer.Note("Set up: Small samples are noisy.");

        announcer.Report("Sample mean 2", provisional: true);

        announcer.Poll(0).ShouldBe("Set up: Small samples are noisy.");
    }

    [Fact]
    public void IsPending_NoteWaiting_True()
    {
        var announcer = new ReadoutAnnouncer();
        announcer.Report("Sample mean 1");
        announcer.Note("Set up: Small samples are noisy.");

        announcer.IsPending.ShouldBeTrue();
    }

    [Fact]
    public void Report_SameTextAfterNote_NotAnnounced()
    {
        // The note leaves the last announced readouts as they were.
        var announcer = new ReadoutAnnouncer();
        announcer.Report("Sample mean 1");
        announcer.Report("Sample mean 2");
        announcer.Poll(0).ShouldBe("Sample mean 2");
        announcer.Note("Set up: Small samples are noisy.");
        announcer.Poll(1_000).ShouldBe("Set up: Small samples are noisy.");

        announcer.Report("Sample mean 2");

        announcer.Poll(5_000).ShouldBeNull();
    }
}
