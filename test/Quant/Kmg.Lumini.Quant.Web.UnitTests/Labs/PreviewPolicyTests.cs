using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The play, hold and reset rules of the hero and the card previews (spec Q-007, Preview island
// and Behaviour; DEC-32, DEC-33), driven as the preview stage drives them: the policy first,
// then LAB01's per-frame step, by frame timestamp.
public class PreviewPolicyTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string HeroQuery = "v=1&s=3f9a01c2";
    private const double FrameMs = 16;

    private const StageEnvironment Visible = StageEnvironment.HalfVisible | StageEnvironment.CanHover;
    private const StageEnvironment VisibleReduced = Visible | StageEnvironment.ReducedMotion;
    private const StageEnvironment Hover = StageEnvironment.CanHover;

    // The preview stage: policy, slot, then the step with the policy's forced draw.
    private sealed class Stage
    {
        private readonly CardPreviewSlot? _slot;

        public Stage(PreviewMode mode, CardPreviewSlot? slot = null, int id = 1)
        {
            _slot = slot;
            Id = id;
            Session = Lab01Session.Open(En, HeroQuery);
            Step = new Lab01StageFrame(Session);
            Policy = new PreviewPolicy(mode, Session.Playback);
        }

        public int Id { get; }

        public Lab01Session Session { get; }

        public Lab01StageFrame Step { get; }

        public PreviewPolicy Policy { get; }

        public Playback Playback => Session.Playback;

        public List<(double At, Transition Transition, int Progress)> Draws { get; } = [];

        public double Now { get; private set; }

        public bool Frame(double timestampMs, StageEnvironment environment)
        {
            Now = timestampMs;
            var owns = _slot?.Owns(Id) ?? true;
            var decision = Policy.Frame(timestampMs, environment, owns);
            if (_slot is not null)
            {
                if (decision.NeedsSlot && !_slot.Owns(Id))
                {
                    _slot.Claim(Id);
                }
                else if (!decision.NeedsSlot)
                {
                    _slot.Release(Id);
                }
            }

            if (decision.Draw)
            {
                Step.RequestDraw();
            }

            var result = Step.Step(
                timestampMs,
                environment,
                (_, _, transition) => Draws.Add(
                    (timestampMs, decision.Draw ? decision.Transition : transition, Session.Playback.Progress)));
            return decision.KeepRunning || result.KeepRunning;
        }

        // Frames every 16 ms from the last timestamp until the stage idles or the limit passes.
        public bool RunUntilIdle(StageEnvironment environment, double forMs = 20_000)
        {
            var end = Now + forMs;
            while (Now < end)
            {
                if (!Frame(Now + FrameMs, environment))
                {
                    return true;
                }
            }

            return false;
        }

        public void RunFor(double forMs, StageEnvironment environment)
        {
            var end = Now + forMs;
            while (Now + FrameMs <= end)
            {
                Frame(Now + FrameMs, environment);
            }
        }
    }

    // A hero that has drawn its first frame and started its autoplay (cross-fade done).
    private static Stage PlayingHero()
    {
        var hero = new Stage(PreviewMode.Hero);
        hero.Frame(0, Visible);
        hero.Frame(FrameMs, Visible);
        hero.RunFor(PreviewPolicy.HoldMs + 100, Visible);
        hero.Playback.State.ShouldBe(PlaybackState.Playing);
        return hero;
    }

    [Fact]
    public void Hero_FirstFrame_DrawsCompletedWithoutTransition()
    {
        var hero = new Stage(PreviewMode.Hero);

        var keepRunning = hero.Frame(0, StageEnvironment.None);

        keepRunning.ShouldBeFalse();
        hero.Draws.ShouldBe([(0d, Transition.None, 5_000)]);
        hero.Playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void Hero_FirstHalfVisibleFrame_CrossFadesToZeroThenPlaysAfter250Ms()
    {
        var hero = new Stage(PreviewMode.Hero);
        hero.Frame(0, StageEnvironment.None);

        // Scrolled half into view: the next frame cross-fades to 0 and holds.
        hero.Frame(1_000, Visible).ShouldBeTrue();
        hero.Draws[^1].ShouldBe((1_000d, Transition.CrossFade, 0));
        hero.Policy.HeroControl.ShouldBe(HeroControl.Pause);

        hero.Frame(1_000 + PreviewPolicy.HoldMs - 1, Visible).ShouldBeTrue();
        hero.Playback.State.ShouldBe(PlaybackState.Ready);

        hero.Frame(1_000 + PreviewPolicy.HoldMs, Visible).ShouldBeTrue();
        hero.Playback.State.ShouldBe(PlaybackState.Playing);
        hero.Playback.Speed.ShouldBe(PreviewPolicy.HeroSpeed);
    }

    [Fact]
    public void Hero_FullMotionVisible_PlaysOnceAt2xAndHolds()
    {
        var hero = PlayingHero();
        var playingFrom = hero.Now;

        hero.RunUntilIdle(Visible).ShouldBeTrue();

        // 5 000 observations at 2x (500 per second): about 10 s.
        (hero.Now - playingFrom).ShouldBeInRange(9_700, 10_300);
        hero.Playback.State.ShouldBe(PlaybackState.Completed);
        hero.Policy.HeroControl.ShouldBe(HeroControl.Replay);

        hero.Frame(hero.Now + 5_000, Visible).ShouldBeFalse();
        hero.Playback.State.ShouldBe(PlaybackState.Completed);
        hero.Playback.Progress.ShouldBe(5_000);
    }

    [Fact]
    public void Hero_FramesResumeAfterGap_AdvanceAtMostOneFrame()
    {
        var hero = PlayingHero();
        var before = hero.Playback.Progress;

        // Off-screen or a hidden tab: no frames for 10 s, then one less-than-half-visible frame.
        hero.Frame(hero.Now + 10_000, StageEnvironment.CanHover).ShouldBeTrue();

        // At most one 50 ms frame at 500 per second.
        (hero.Playback.Progress - before).ShouldBeLessThanOrEqualTo(25);
        hero.Playback.State.ShouldBe(PlaybackState.Playing);
    }

    [Fact]
    public void Hero_ReducedMotion_ShowsCompletedStill()
    {
        var hero = new Stage(PreviewMode.Hero);

        hero.Frame(0, VisibleReduced);
        hero.RunUntilIdle(VisibleReduced).ShouldBeTrue();
        hero.RunFor(2_000, VisibleReduced);

        hero.Draws.ShouldBe([(0d, Transition.None, 5_000)]);
        hero.Playback.State.ShouldBe(PlaybackState.Completed);
        hero.Policy.HeroControl.ShouldBe(HeroControl.Play);
    }

    [Fact]
    public void Hero_ReducedMotionPlayed_RedrawsAtMostEvery500Ms()
    {
        var hero = new Stage(PreviewMode.Hero);
        hero.Frame(0, VisibleReduced);
        hero.RunUntilIdle(VisibleReduced);

        hero.Policy.Toggle();
        hero.Frame(hero.Now + FrameMs, VisibleReduced);
        hero.Draws[^1].Transition.ShouldBe(Transition.None);
        hero.Draws[^1].Progress.ShouldBe(0);
        var restartDraw = hero.Draws.Count - 1;

        hero.RunFor(3_000, VisibleReduced);

        hero.Playback.State.ShouldBe(PlaybackState.Playing);
        var playing = hero.Draws.Skip(restartDraw).ToList();
        playing.Count.ShouldBeGreaterThan(2);
        for (var i = 1; i < playing.Count; i++)
        {
            (playing[i].At - playing[i - 1].At).ShouldBeGreaterThanOrEqualTo(Playback.ReducedMotionIntervalMs);
            playing[i].Transition.ShouldBe(Transition.None);
        }
    }

    [Fact]
    public void Hero_SwitchToReducedWhilePlaying_ContinuesAtReducedCadence()
    {
        var hero = PlayingHero();
        var drawsBefore = hero.Draws.Count;
        var progressBefore = hero.Playback.Progress;

        hero.RunFor(3_000, VisibleReduced);

        hero.Playback.State.ShouldBe(PlaybackState.Playing);
        // 3 s at 500 per second, the speed kept.
        (hero.Playback.Progress - progressBefore).ShouldBeInRange(1_400, 1_500);
        var reduced = hero.Draws.Skip(drawsBefore).ToList();
        reduced.Count.ShouldBeInRange(5, 7);
        for (var i = 1; i < reduced.Count; i++)
        {
            (reduced[i].At - reduced[i - 1].At).ShouldBeGreaterThanOrEqualTo(Playback.ReducedMotionIntervalMs);
        }
    }

    [Fact]
    public void Hero_SwitchToFullWhenCompleted_DoesNotReplay()
    {
        // A still under reduced motion, then Full.
        var still = new Stage(PreviewMode.Hero);
        still.Frame(0, VisibleReduced);
        still.RunUntilIdle(VisibleReduced);

        still.Frame(still.Now + FrameMs, Visible).ShouldBeFalse();
        still.RunFor(1_000, Visible);
        still.Playback.State.ShouldBe(PlaybackState.Completed);
        still.Draws.Count.ShouldBe(1);

        // Played to the end, then Reduced and back to Full.
        var played = PlayingHero();
        played.RunUntilIdle(Visible);
        played.Frame(played.Now + FrameMs, VisibleReduced).ShouldBeFalse();
        played.Frame(played.Now + FrameMs, Visible).ShouldBeFalse();
        played.Playback.State.ShouldBe(PlaybackState.Completed);
        played.Playback.Progress.ShouldBe(5_000);
    }

    [Fact]
    public void Hero_Replay_RestartsFromZero()
    {
        var hero = PlayingHero();
        hero.RunUntilIdle(Visible);
        hero.Policy.HeroControl.ShouldBe(HeroControl.Replay);

        hero.Policy.Toggle();
        hero.Frame(hero.Now + FrameMs, Visible).ShouldBeTrue();

        hero.Draws[^1].Transition.ShouldBe(Transition.CrossFade);
        hero.Draws[^1].Progress.ShouldBe(0);
        hero.Policy.HeroControl.ShouldBe(HeroControl.Pause);

        hero.RunFor(PreviewPolicy.HoldMs + 100, Visible);
        hero.Playback.State.ShouldBe(PlaybackState.Playing);
        hero.Playback.Progress.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Hero_PausePressed_PausesAtOnceAndPlayResumes()
    {
        var hero = PlayingHero();

        hero.Policy.Toggle();
        hero.Playback.State.ShouldBe(PlaybackState.Paused);
        hero.Policy.HeroControl.ShouldBe(HeroControl.Play);
        var paused = hero.Playback.Progress;
        hero.Frame(hero.Now + FrameMs, Visible).ShouldBeFalse();

        hero.Policy.Toggle();
        hero.RunFor(500, Visible);
        hero.Playback.State.ShouldBe(PlaybackState.Playing);
        hero.Playback.Progress.ShouldBeGreaterThan(paused);
    }

    [Fact]
    public void HeroLink_Completed_CarriesTEqualsN()
    {
        var hero = new Stage(PreviewMode.Hero);
        hero.Frame(0, StageEnvironment.None);

        PreviewPolicy.HeroLinkQuery(hero.Session).ShouldBe(HeroQuery + "&t=5000");
    }

    [Fact]
    public void HeroLink_PausedPartWay_CarriesT()
    {
        var hero = PlayingHero();
        hero.RunFor(1_000, Visible);
        hero.Policy.Toggle();
        var progress = hero.Playback.Progress;
        progress.ShouldBeInRange(1, 4_999);

        PreviewPolicy.HeroLinkQuery(hero.Session).ShouldBe(HeroQuery + "&t=" + progress);
    }

    [Fact]
    public void HeroLink_PlayingOrAtZero_HasNoT()
    {
        var hero = new Stage(PreviewMode.Hero);
        hero.Frame(0, Visible);
        hero.Frame(FrameMs, Visible);

        // Holding at 0 after the cross-fade.
        hero.Playback.Progress.ShouldBe(0);
        PreviewPolicy.HeroLinkQuery(hero.Session).ShouldBe(HeroQuery);

        hero.RunFor(1_000, Visible);
        hero.Playback.State.ShouldBe(PlaybackState.Playing);
        hero.Playback.Progress.ShouldBeGreaterThan(0);
        PreviewPolicy.HeroLinkQuery(hero.Session).ShouldBe(HeroQuery);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Card_HoverOrFocus_PlaysOnceAt4xAndHolds(bool hover)
    {
        var card = new Stage(PreviewMode.Card);
        card.Frame(0, Hover).ShouldBeFalse();
        card.Draws.ShouldBe([(0d, Transition.None, 5_000)]);

        if (hover)
        {
            card.Policy.Hover(true);
        }
        else
        {
            card.Policy.Focus(true);
        }

        card.Frame(100, Hover).ShouldBeTrue();
        card.Draws[^1].ShouldBe((100d, Transition.None, 0));
        card.Playback.Speed.ShouldBe(PreviewPolicy.CardSpeed);

        card.RunUntilIdle(Hover).ShouldBeTrue();

        // 5 000 observations at 4x (1 000 per second): about 5 s.
        (card.Now - 100).ShouldBeInRange(4_800, 5_200);
        card.Playback.State.ShouldBe(PlaybackState.Completed);

        // Held while still engaged: later frames do not play again.
        card.Frame(card.Now + 1_000, Hover).ShouldBeFalse();
        card.RunFor(500, Hover);
        card.Playback.State.ShouldBe(PlaybackState.Completed);
        card.Playback.Progress.ShouldBe(5_000);
    }

    [Fact]
    public void Card_Leave_ReturnsToStill()
    {
        var card = new Stage(PreviewMode.Card);
        card.Frame(0, Hover);
        card.Policy.Hover(true);
        card.Frame(100, Hover);
        card.RunFor(1_000, Hover);
        card.Playback.State.ShouldBe(PlaybackState.Playing);

        card.Policy.Hover(false);

        card.Frame(card.Now + FrameMs, Hover).ShouldBeFalse();
        card.Draws[^1].Transition.ShouldBe(Transition.None);
        card.Draws[^1].Progress.ShouldBe(5_000);
        card.Playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void Card_Leave_WhileFocused_KeepsPlaying()
    {
        var card = new Stage(PreviewMode.Card);
        card.Frame(0, Hover);
        card.Policy.Focus(true);
        card.Policy.Hover(true);
        card.Frame(100, Hover);

        card.Policy.Hover(false);

        card.Frame(card.Now + FrameMs, Hover).ShouldBeTrue();
        card.Playback.State.ShouldBe(PlaybackState.Playing);
    }

    [Fact]
    public void Card_NoHoverCapability_NeverPlays()
    {
        var card = new Stage(PreviewMode.Card);
        card.Frame(0, StageEnvironment.HalfVisible);

        // A touch tap: pointer enter and focus, on a device without hover.
        card.Policy.Hover(true);
        card.Policy.Focus(true);

        card.Frame(100, StageEnvironment.HalfVisible).ShouldBeFalse();
        card.RunFor(1_000, StageEnvironment.HalfVisible);

        card.Playback.State.ShouldBe(PlaybackState.Completed);
        card.Draws.Count.ShouldBe(1);
    }

    [Fact]
    public void Card_ReducedMotion_NeverPlays()
    {
        const StageEnvironment reduced = Hover | StageEnvironment.ReducedMotion;
        var card = new Stage(PreviewMode.Card);
        card.Frame(0, reduced);

        card.Policy.Hover(true);

        card.Frame(100, reduced).ShouldBeFalse();
        card.RunFor(1_000, reduced);

        card.Playback.State.ShouldBe(PlaybackState.Completed);
        card.Draws.Count.ShouldBe(1);
    }

    [Fact]
    public void Card_SwitchToReducedWhilePlaying_ReturnsToStill()
    {
        var card = new Stage(PreviewMode.Card);
        card.Frame(0, Hover);
        card.Policy.Hover(true);
        card.Frame(100, Hover);
        card.RunFor(1_000, Hover);
        card.Playback.State.ShouldBe(PlaybackState.Playing);

        card.Frame(card.Now + FrameMs, Hover | StageEnvironment.ReducedMotion).ShouldBeFalse();

        card.Draws[^1].Transition.ShouldBe(Transition.None);
        card.Draws[^1].Progress.ShouldBe(5_000);
        card.Playback.State.ShouldBe(PlaybackState.Completed);

        // Back to Full while still hovered: no replay until a new entry.
        card.RunFor(500, Hover);
        card.Playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void Card_LosingTheSlot_ReturnsToStill()
    {
        var slot = new CardPreviewSlot();
        var first = new Stage(PreviewMode.Card, slot, id: 1);
        var second = new Stage(PreviewMode.Card, slot, id: 2);
        first.Frame(0, Hover);
        second.Frame(0, Hover);

        first.Policy.Hover(true);
        first.Frame(100, Hover);
        first.RunFor(500, Hover);
        slot.Owns(1).ShouldBeTrue();

        // Focus moves to the second card while the pointer still rests on the first.
        second.Policy.Focus(true);
        second.Frame(first.Now + FrameMs, Hover).ShouldBeTrue();
        slot.Owns(2).ShouldBeTrue();

        // The first, invalidated, draws its still and idles.
        first.Frame(first.Now + FrameMs, Hover).ShouldBeFalse();
        first.Draws[^1].Progress.ShouldBe(5_000);
        first.Playback.State.ShouldBe(PlaybackState.Completed);
        slot.Owns(2).ShouldBeTrue();
        second.Playback.State.ShouldBe(PlaybackState.Playing);
    }
}
