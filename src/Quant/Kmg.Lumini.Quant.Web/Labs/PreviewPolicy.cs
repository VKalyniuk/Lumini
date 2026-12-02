using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// How a lab preview is shown (spec Q-007, Preview island). The island parameter is
/// JSON-serialised as its number, so the values never change.
/// </summary>
public enum PreviewMode
{
    /// <summary>0: the home page's live hero (DEC-32).</summary>
    Hero = 0,

    /// <summary>1: a catalogue card's compact preview (DEC-33).</summary>
    Card = 1,
}

/// <summary>What the hero's one button does now, and so its label (DEC-32).</summary>
public enum HeroControl
{
    /// <summary>"Pause animation": playing, or holding before it plays.</summary>
    Pause,

    /// <summary>"Play animation": at rest short of the end, or a still that has not played.</summary>
    Play,

    /// <summary>"Replay animation": completed after playing.</summary>
    Replay,
}

/// <summary>
/// What one <see cref="PreviewPolicy.Frame"/> decided.
/// </summary>
/// <param name="Draw">
/// True when this frame must draw even if nothing else changed: the stage calls
/// <see cref="Lab01StageFrame.RequestDraw"/> before its step and draws with
/// <paramref name="Transition"/> instead of the step's own transition.
/// </param>
/// <param name="Transition">The transition of a forced draw; always <see cref="Labs.Transition.None"/> under reduced motion.</param>
/// <param name="KeepRunning">True while the policy needs the next frame for itself (holding, playing, about to start).</param>
/// <param name="NeedsSlot">
/// A card only: true while it plays. The stage claims <see cref="CardPreviewSlot"/> when it does
/// not own it (and invalidates the previous owner), and releases it when this is false.
/// </param>
public readonly record struct PreviewFrame(bool Draw, Transition Transition, bool KeepRunning, bool NeedsSlot);

/// <summary>
/// The play, hold and reset rules of a preview (spec Q-007, Preview island and Behaviour;
/// DEC-32, DEC-33): from the mode, the frame's <see cref="StageEnvironment"/> (reduced motion,
/// the hover capability, half visibility), the card's hover and focus intent, the slot and the
/// <see cref="Playback"/>'s state. Plain C#, timestamps in (the frame timestamp in
/// milliseconds), decisions out; the policy moves the playback (seek, play, pause, run to end,
/// speed) and the stage's step advances and draws it.
/// </summary>
/// <remarks>
/// <para>Per frame the preview stage calls <see cref="Frame"/> first, then its
/// <see cref="Lab01StageFrame"/>: a <see cref="PreviewFrame.Draw"/> requests a draw with
/// <see cref="PreviewFrame.Transition"/>, and the stage keeps running while either asks for it.
/// The step keeps its own rules, so under reduced motion a playing preview redraws at the DEC-30
/// cadence, and <see cref="Playback.MaxFrameMs"/> keeps a stage that got no frames (off-screen,
/// a hidden tab) from jumping on its return.</para>
/// <para><b>Hero</b>: the first frame draws the Completed state with no transition. The first
/// frame after it that is half visible decides the one autoplay: without reduced motion it seeks
/// to 0, cross-fades, holds <see cref="HoldMs"/> and plays once at <see cref="HeroSpeed"/>, then
/// holds Completed; under reduced motion there is no autoplay and the still stays, with "Play
/// animation". A started hero keeps playing when less than half visible; a motion switch never
/// pauses, resumes or replays it. <see cref="Toggle"/> is the Pause/Play/Replay button.</para>
/// <para><b>Card</b>: the still is the Completed state. Entering (pointer over or focus in)
/// arms one play; on the next frame, with the hover capability and without reduced motion, it
/// plays from 0 at <see cref="CardSpeed"/> once and holds. Leaving, reduced motion, losing the
/// hover capability or losing the slot returns it to the still at once, with no fade; it plays
/// again only after a new entry.</para>
/// </remarks>
public sealed class PreviewPolicy
{
    /// <summary>The hero's hold after the cross-fade to 0, before it plays (the cross-fade's 250 ms).</summary>
    public const double HoldMs = 250;

    /// <summary>The hero plays at 2x: 500 observations per second, about 10 s for 5 000.</summary>
    public const double HeroSpeed = 2;

    /// <summary>A card plays at 4x.</summary>
    public const double CardSpeed = 4;

    private bool _started;

    // Hero.
    private bool _autoplayDecided;
    private bool _restartRequested;
    private double? _holdUntilMs;
    private bool _played;

    // Card.
    private bool _hovered;
    private bool _focused;
    private bool _armed;
    private bool _cardPlaying;

    /// <summary>A policy for one preview of <paramref name="mode"/> over <paramref name="playback"/>.</summary>
    public PreviewPolicy(PreviewMode mode, Playback playback)
    {
        ArgumentNullException.ThrowIfNull(playback);
        if (!Enum.IsDefined(mode))
        {
            throw new ArgumentOutOfRangeException(nameof(mode), mode, null);
        }

        Mode = mode;
        Playback = playback;
    }

    /// <summary>The mode.</summary>
    public PreviewMode Mode { get; }

    /// <summary>The playback the policy moves.</summary>
    public Playback Playback { get; }

    /// <summary>True while the hero holds before playing.</summary>
    public bool IsHolding => _holdUntilMs is not null || _restartRequested;

    /// <summary>The hero's button: what <see cref="Toggle"/> does now.</summary>
    public HeroControl HeroControl =>
        Playback.State == PlaybackState.Playing || IsHolding ? HeroControl.Pause
        : Playback.State == PlaybackState.Completed && _played ? HeroControl.Replay
        : HeroControl.Play;

    /// <summary>
    /// The query of the hero's "Open this in the lab" link (DEC-32 as amended): the shown state's
    /// canonical query - with <c>t</c> equal to the sample size when Completed and <c>t = k</c>
    /// when paused part-way, without <c>t</c> while playing or at 0.
    /// </summary>
    public static string HeroLinkQuery(Lab01Session session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return session.Playback.State == PlaybackState.Playing
            ? LabLink.Format(Lab01.Definition, session.Values, session.Seed, 0)
            : session.CanonicalQuery;
    }

    /// <summary>A card's pointer entered (<paramref name="over"/> true) or left the card.</summary>
    public void Hover(bool over) => SetIntent(over, _focused);

    /// <summary>A card's link received (<paramref name="focused"/> true) or lost focus.</summary>
    public void Focus(bool focused) => SetIntent(_hovered, focused);

    /// <summary>
    /// The hero's Pause/Play/Replay button. Pause acts at once; Play from a pause plays on;
    /// Play from the still, and Replay, restart on the next frame with the cross-fade and the
    /// hold, then play. Any press ends a pending autoplay.
    /// </summary>
    public void Toggle()
    {
        if (Mode != PreviewMode.Hero)
        {
            throw new InvalidOperationException("Only the hero has a Pause/Play button.");
        }

        _autoplayDecided = true;
        if (IsHolding)
        {
            _restartRequested = false;
            _holdUntilMs = null;
            return;
        }

        switch (Playback.State)
        {
            case PlaybackState.Playing:
                Playback.Pause();
                break;
            case PlaybackState.Ready or PlaybackState.Paused when Playback.Progress < Playback.Max:
                Playback.Speed = HeroSpeed;
                Playback.Play();
                _played = true;
                break;
            default:
                _restartRequested = true;
                break;
        }
    }

    /// <summary>
    /// One frame at <paramref name="timestampMs"/> with <paramref name="environment"/>, before
    /// the stage's step; <paramref name="ownsSlot"/> is whether a card owns
    /// <see cref="CardPreviewSlot"/> (ignored for the hero).
    /// </summary>
    public PreviewFrame Frame(double timestampMs, StageEnvironment environment, bool ownsSlot = true) =>
        Mode == PreviewMode.Hero ? HeroFrame(timestampMs, environment) : CardFrame(environment, ownsSlot);

    private PreviewFrame HeroFrame(double timestampMs, StageEnvironment environment)
    {
        var reduced = environment.HasFlag(StageEnvironment.ReducedMotion);
        var halfVisible = environment.HasFlag(StageEnvironment.HalfVisible);

        if (!_started)
        {
            _started = true;
            ShowStill();
            return new PreviewFrame(true, Transition.None, !_autoplayDecided && halfVisible, false);
        }

        if (!_autoplayDecided && halfVisible)
        {
            _autoplayDecided = true;
            if (!reduced)
            {
                _restartRequested = true;
            }
        }

        if (_restartRequested)
        {
            _restartRequested = false;
            Playback.Seek(0);
            Playback.Speed = HeroSpeed;
            _holdUntilMs = timestampMs + HoldMs;
            _played = true;
            return new PreviewFrame(true, reduced ? Transition.None : Transition.CrossFade, true, false);
        }

        if (_holdUntilMs is { } holdUntil)
        {
            if (timestampMs < holdUntil)
            {
                return new PreviewFrame(false, Transition.None, true, false);
            }

            _holdUntilMs = null;
            Playback.Play();
        }

        return new PreviewFrame(false, Transition.None, Playback.State == PlaybackState.Playing, false);
    }

    private PreviewFrame CardFrame(StageEnvironment environment, bool ownsSlot)
    {
        var canPlay = environment.HasFlag(StageEnvironment.CanHover)
                      && !environment.HasFlag(StageEnvironment.ReducedMotion);
        var engaged = _hovered || _focused;
        var draw = false;

        if (!_started)
        {
            _started = true;
            ShowStill();
            draw = true;
        }

        if (_cardPlaying)
        {
            if (Playback.State != PlaybackState.Playing)
            {
                // Completed: hold it; the still and the held end look the same.
                _cardPlaying = false;
                return new PreviewFrame(draw, Transition.None, false, false);
            }

            if (!engaged || !canPlay || !ownsSlot)
            {
                _cardPlaying = false;
                _armed = false;
                ShowStill();
                return new PreviewFrame(true, Transition.None, false, false);
            }

            return new PreviewFrame(draw, Transition.None, true, true);
        }

        if (_armed && engaged && canPlay)
        {
            _armed = false;
            _cardPlaying = true;
            Playback.Restart();
            Playback.Speed = CardSpeed;
            Playback.Play();
            return new PreviewFrame(true, Transition.None, true, true);
        }

        return new PreviewFrame(draw, Transition.None, false, false);
    }

    private void SetIntent(bool hovered, bool focused)
    {
        if (Mode != PreviewMode.Card)
        {
            throw new InvalidOperationException("Only a card takes hover and focus.");
        }

        var wasEngaged = _hovered || _focused;
        _hovered = hovered;
        _focused = focused;
        var engaged = hovered || focused;
        if (engaged && !wasEngaged)
        {
            _armed = true;
        }
        else if (!engaged)
        {
            _armed = false;
        }
    }

    private void ShowStill()
    {
        if (Playback.State != PlaybackState.Completed)
        {
            Playback.RunToEnd();
        }
    }
}
