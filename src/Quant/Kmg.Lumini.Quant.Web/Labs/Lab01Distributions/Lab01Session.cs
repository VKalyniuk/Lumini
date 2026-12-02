using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// Computes LAB01's snapshot for one set of parameters, a seed and a progress. The default runs
/// one <see cref="Lab01Run"/>; a test passes its own to make a computation fail (ENG-04).
/// </summary>
public delegate Lab01Snapshot Lab01Compute(Lab01Parameters parameters, Seed seed, int progress);

/// <summary>
/// The session's seam over one refresh step (spec Q-009, rule 14; the ENG-04 failure seam): the
/// run pattern's members the session calls - retarget, fill, snapshot. The default,
/// <see cref="Lab01RunComputation"/>, is one <see cref="Lab01Run"/>; a test passes its own to make
/// a step fail or to watch what the session asks for.
/// </summary>
public interface ILab01Computation
{
    /// <summary>The leading progress units ready for <see cref="Snapshot"/> (<see cref="Lab01Run.Ready"/>).</summary>
    int Ready { get; }

    /// <summary>The largest progress (<see cref="Lab01Run.Max"/>); 0 before the first <see cref="Retarget"/>.</summary>
    int Max { get; }

    /// <summary>Moves to new inputs without filling (<see cref="Lab01Run.Retarget"/>).</summary>
    void Retarget(Lab01Parameters parameters, Seed seed);

    /// <summary>Extends the ready prefix (<see cref="Lab01Run.Fill"/>); returns the new <see cref="Ready"/>.</summary>
    int Fill(int target, int maxItems);

    /// <summary>The complete snapshot at <paramref name="progress"/>, at most <see cref="Ready"/> (<see cref="Lab01Run.Snapshot"/>).</summary>
    Lab01Snapshot Snapshot(int progress);

    /// <summary>The snapshot to draw while filling (<see cref="Lab01Run.Provisional"/>).</summary>
    Lab01Snapshot Provisional(int progress);
}

/// <summary>
/// The default <see cref="ILab01Computation"/>: one <see cref="Lab01Run"/>, created by the first
/// <see cref="Retarget"/> (which therefore fills it completely, as the session's first
/// computation always does).
/// </summary>
public sealed class Lab01RunComputation : ILab01Computation
{
    private Lab01Run? _run;

    /// <inheritdoc />
    public int Ready => _run?.Ready ?? 0;

    /// <inheritdoc />
    public int Max => _run?.Max ?? 0;

    /// <inheritdoc />
    public void Retarget(Lab01Parameters parameters, Seed seed)
    {
        if (_run is null)
        {
            _run = new Lab01Run(parameters, seed);
        }
        else
        {
            _run.Retarget(parameters, seed);
        }
    }

    /// <inheritdoc />
    public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

    /// <inheritdoc />
    public Lab01Snapshot Snapshot(int progress) => Run.Snapshot(progress);

    /// <inheritdoc />
    public Lab01Snapshot Provisional(int progress) => Run.Provisional(progress);

    private Lab01Run Run =>
        _run ?? throw new InvalidOperationException("Retarget the LAB01 computation before filling it.");
}

/// <summary>A snapshot and the parameters it was computed for: what the stage and the readouts show together (spec Q-009, rule 16).</summary>
/// <param name="Snapshot">The snapshot.</param>
/// <param name="Parameters">The parameters <paramref name="Snapshot"/> was computed for.</param>
public sealed record Lab01Result(Lab01Snapshot Snapshot, Lab01Parameters Parameters);

/// <summary>What one frame's <see cref="Lab01Session.Refresh(FillPolicy, double)"/> did.</summary>
/// <param name="View">What the frame shows, from <see cref="FillPolicy.View"/>; <see cref="FillView.Hold"/> after a failure.</param>
/// <param name="ShownChanged">True when <see cref="Lab01Session.Shown"/> is a new result to draw.</param>
/// <param name="IsComplete">True when the run is filled to its maximum: no further frame is needed for the fill.</param>
/// <param name="Failed">True when the step failed, now or before for the same inputs (ENG-04): no frame is needed for the fill.</param>
public readonly record struct Lab01FrameFill(FillView View, bool ShownChanged, bool IsComplete, bool Failed);

/// <summary>
/// One LAB01 session (spec Q-006): the parameter values (every distribution's, so switching back
/// restores them, DEC-29), the seed, the <see cref="Labs.Playback"/>, and one
/// <see cref="Lab01Run"/> (behind <see cref="ILab01Computation"/>) that fills in slices (spec
/// Q-009). It applies a change - a parameter, a typed value, a preset, a Try this, reset, a new or
/// typed seed - and reports the <see cref="Transition"/> it asks for (UX-13); it owns the
/// canonical query, the Share URL and the link's notices. Plain C#: no JS interop, no clock, no
/// random source - a new seed comes in.
/// </summary>
/// <remarks>
/// <para>The snapshot is computed lazily, in one step - retarget the run if the values or the
/// seed changed, fill it, take the snapshot - inside one try (rule 14). Until the stage's first
/// frame (<see cref="Refresh(FillPolicy, double)"/>) the session is not live: the server
/// prerender, a <see cref="Reopen"/> before the stage starts or after a start failure, and the
/// previews read <see cref="Snapshot"/>, which fills completely and synchronously (rule 13).
/// Once live, each frame fills a slice by <see cref="FillPolicy"/> and <see cref="Snapshot"/> is
/// the last complete snapshot; <see cref="Shown"/> is what the frame shows - the last complete
/// result, or a provisional one during a continuous move (rules 9, 10, 16). A step that throws
/// sets <see cref="PlaybackState.Failed"/> with reason <see cref="ComputationErrorReason"/> and
/// keeps the last valid snapshot, shown as partial (ENG-04); it is not retried until the inputs
/// change again. The first computation, in the constructor, has no last view to keep, so its
/// exception propagates.</para>
/// <para>A continuous move (<see cref="IsContinuousMove"/>, DEC-44) is a drag - a pointer drag
/// or a held key - of a Model-class parameter or of bins, until <see cref="DragEnd"/> or
/// <see cref="SliderKeyEnd"/>; an n drag holds, and the scrubber, which moves the
/// <see cref="Playback"/> directly, never starts one (rule 8).</para>
/// <para>Transitions by parameter class (UX-13): a change of the distribution (Structure) or the
/// seed cross-fades; otherwise a Model or View change morphs; otherwise a Size change grows. Only
/// parameters that apply under the new values count, the distribution always. A drag asks for
/// <see cref="Transition.None"/>.</para>
/// </remarks>
public sealed class Lab01Session
{
    /// <summary>Playback at 1x draws 250 observations per second (doc 4, ENG-04).</summary>
    public const double ObservationsPerSecond = 250;

    /// <summary>The reason code of a failed computation, in <see cref="Playback.FailureReason"/>.</summary>
    public const string ComputationErrorReason = "computation-error";

    /// <summary>The lab's path relative to the site's base URI.</summary>
    public const string RelativePath = "labs/" + Lab01.Slug;

    /// <summary>
    /// The most observations a provisional frame fills (spec Q-009, rule 7): LAB01's default n, so
    /// a change at the default size is never provisional.
    /// </summary>
    public const int PreviewItemsPerFrame = 5_000;

    /// <summary>
    /// The most observations a held frame, or a frame filling on towards n, fills (rule 7): the
    /// largest seed-change slice that fits one x6 frame (task 2's profile), above playback's 800.
    /// </summary>
    public const int HoldItemsPerFrame = 6_000;

    /// <summary>
    /// The most observations a frame fills after a continuous move that began on a complete
    /// result (rule 7, <see cref="FillChange.AfterMove"/>): sized like the hold cap, from the
    /// costliest refill item instead of the seed's - lambda's model refill from cached uniforms
    /// and standard variates, 1.69 us at x6 - into the same 28 ms, rounded down (tech-lead, task 15b).
    /// </summary>
    public const int RefillItemsPerFrame = 15_000;

    private static readonly LabDefinition Definition = Lab01.Definition;

    private readonly ILab01Computation _computation;

    // The bundle the session words its messages and notices in (spec Q-060, R4).
    private readonly QuantText _text;
    private readonly List<LabNotice> _notices = [];

    private Lab01Result _complete = null!;
    private Lab01Result _shown = null!;
    private (ParameterValues Values, Seed Seed)? _retargeted;
    private (ParameterValues Values, Seed Seed, int Progress)? _computedKey;
    private (ParameterValues Values, Seed Seed, int Progress, int Ready)? _provisionalKey;
    private (ParameterValues Values, Seed Seed, int Progress)? _failedKey;
    private Transition _pendingTransition;
    private FillChange _change = FillChange.Discrete;

    // The continuous move in progress began on a complete result of the inputs it moves from, and
    // nothing since (a discrete change, a larger n) has left items without cached uniforms (rule 7).
    private bool _moveBeganComplete;
    private int _moveSize;

    // The progress when the move ended into AfterMove: playback, Step, Restart, Run to end or the
    // scrubber moving it ends AfterMove (their own kind, which holds like a discrete change).
    private int _afterMoveProgress;

    private Lab01Session(LinkParseResult link, string? appliedQuery, ILab01Computation computation, QuantText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        _computation = computation;
        _text = text;
        Open(link, appliedQuery, speed: 1);
        Refresh();
        if (_computedKey is null)
        {
            // The first computation failed: there is no last view to keep.
            throw new InvalidOperationException("The first LAB01 computation failed.", LastError);
        }
    }

    /// <summary>The current parameter values, every distribution's, all valid.</summary>
    public ParameterValues Values { get; private set; } = null!;

    /// <summary>The typed view of <see cref="Values"/>.</summary>
    public Lab01Parameters Parameters { get; private set; } = null!;

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The playback; its <see cref="Playback.Max"/> is always the sample size.</summary>
    public Playback Playback { get; private set; } = null!;

    /// <summary>The notices of the link the session opened from, version first (ENG-42).</summary>
    public IReadOnlyList<LabNotice> Notices => _notices;

    /// <summary>
    /// The raw query the session last opened from, without a leading <c>?</c>; null when it was
    /// opened from a parsed link.
    /// </summary>
    public string? LastAppliedQuery { get; private set; }

    /// <summary>
    /// How many times the session opened: 1 after construction, one more per <see cref="Reopen"/>
    /// that re-opened (spec Q-045, A3b). A frame that sees it change fits its held chart tops afresh.
    /// </summary>
    public int OpenCount { get; private set; }

    /// <summary>The exception of the last failed computation, while <see cref="IsPartial"/>.</summary>
    public Exception? LastError { get; private set; }

    /// <summary>True while a failed computation left the last valid snapshot on show (ENG-04).</summary>
    public bool IsPartial => Playback.State == PlaybackState.Failed && _failedKey is not null;

    /// <summary>
    /// The last complete snapshot (rule 13). While the session is not live it is recomputed,
    /// filling completely, if the inputs changed; after a failed computation it is the last valid
    /// one. <see cref="Complete"/> pairs it with its parameters.
    /// </summary>
    public Lab01Snapshot Snapshot => Complete.Snapshot;

    /// <summary>
    /// The last complete snapshot with the parameters it was computed for. While live it may lag
    /// the current inputs (a hold, a continuous move); otherwise as <see cref="Snapshot"/>.
    /// </summary>
    public Lab01Result Complete
    {
        get
        {
            RefreshIfNotLive();
            return _complete;
        }
    }

    /// <summary>
    /// What the stage shows, with the parameters it was computed for (rule 16): the last complete
    /// result, or during a continuous move the provisional one; during a hold, the result shown
    /// before it. The readouts read this pair. While not live, as <see cref="Complete"/>.
    /// </summary>
    public Lab01Result Shown
    {
        get
        {
            RefreshIfNotLive();
            return _shown;
        }
    }

    /// <summary>True when <see cref="Shown"/> is provisional: its histogram covers fewer observations than its progress.</summary>
    public bool IsProvisional => Shown.Snapshot.IsProvisional;

    /// <summary>The observations <see cref="Shown"/>'s histogram covers, N of the stage tag (<see cref="Lab01Snapshot.Prefix"/>).</summary>
    public int Prefix => Shown.Snapshot.Prefix;

    /// <summary>The run's ready prefix: the leading observations computed for the current inputs (after the last step).</summary>
    public int Ready => _computation.Ready;

    /// <summary>
    /// True once the stage's frames fill the run (<see cref="Refresh(FillPolicy, double)"/> has
    /// run); until then every read fills completely and synchronously (rule 13).
    /// </summary>
    public bool IsLive { get; private set; }

    /// <summary>
    /// True during a continuous move (rule 8, DEC-44): set by <see cref="ApplyParameter"/> with
    /// <c>drag: true</c> for a Model-class parameter or bins; cleared by <see cref="DragEnd"/> and
    /// <see cref="SliderKeyEnd"/>. Never set by n or the scrubber.
    /// </summary>
    public bool IsContinuousMove => _change == FillChange.Continuous;

    /// <summary>
    /// The kind of the newest change, for <see cref="FillPolicy"/>: <see cref="FillChange.Continuous"/>
    /// during a continuous move, <see cref="FillChange.Held"/> during an n drag,
    /// <see cref="FillChange.AfterMove"/> from the end of a continuous move that began on a
    /// complete result until its fill completes or another change (any discrete change, an n drag,
    /// playback or the scrubber moving the progress) takes over, otherwise
    /// <see cref="FillChange.Discrete"/> (playback and the scrubber hold like a discrete change).
    /// </summary>
    public FillChange Change =>
        _change == FillChange.AfterMove && Playback.Progress != _afterMoveProgress ? FillChange.Discrete : _change;

    /// <summary>The canonical query of the current state, <see cref="LabLink.Format"/>, current progress included.</summary>
    public string CanonicalQuery => LabLink.Format(Definition, Values, Seed, Playback.Progress);

    /// <summary>Opens a session from a raw query string (the request's or the address bar's).</summary>
    /// <remarks>A <paramref name="compute"/> replaces the whole step with one call per snapshot (the Q-006 seam); prefer <see cref="ILab01Computation"/>.</remarks>
    public static Lab01Session Open(QuantText text, string? query, Lab01Compute? compute = null) =>
        new(LabLink.Parse(Definition, query), Normalise(query), ComputationFor(compute), text);

    /// <summary>Opens a session from a raw query string over <paramref name="computation"/> (the step's seam).</summary>
    public static Lab01Session Open(QuantText text, string? query, ILab01Computation computation)
    {
        ArgumentNullException.ThrowIfNull(computation);
        return new Lab01Session(LabLink.Parse(Definition, query), Normalise(query), computation, text);
    }

    /// <summary>Opens a session from a parsed link.</summary>
    public static Lab01Session FromLink(QuantText text, LinkParseResult link, Lab01Compute? compute = null)
    {
        ArgumentNullException.ThrowIfNull(link);
        return new Lab01Session(link, null, ComputationFor(compute), text);
    }

    /// <summary>
    /// The Share URL (ENG-43): <paramref name="baseUri"/> (<c>NavigationManager.BaseUri</c>) +
    /// <c>labs/distributions</c> under the session's language prefix (<c>es/labs/distributions</c>;
    /// none in English, <see cref="SitePaths.For"/>) + <c>?</c> + <see cref="CanonicalQuery"/>.
    /// </summary>
    public string ShareUrl(string baseUri)
    {
        ArgumentException.ThrowIfNullOrEmpty(baseUri);
        var root = baseUri.EndsWith('/') ? baseUri : baseUri + "/";
        return root + SitePaths.For(_text.Language, "/" + RelativePath)[1..] + "?" + CanonicalQuery;
    }

    /// <summary>
    /// Re-opens from <paramref name="query"/> (a same-page navigation): a no-op exactly when the
    /// query, parsed as an opening would apply it, formats to the current <see cref="CanonicalQuery"/>
    /// (spec Q-053, B2a). A re-open resets the values, the seed, the playback (its speed is kept)
    /// and the notices; true when it did.
    /// </summary>
    public bool Reopen(string? query)
    {
        var normalised = Normalise(query);
        var link = LabLink.Parse(Definition, normalised);
        if (string.Equals(CanonicalQueryOf(link), CanonicalQuery, StringComparison.Ordinal))
        {
            return false;
        }

        Open(link, normalised, Playback.Speed);
        _pendingTransition = Transition.CrossFade;
        return true;
    }

    /// <summary>Removes <paramref name="notice"/> from <see cref="Notices"/> ("Dismiss notice").</summary>
    public void DismissNotice(LabNotice notice) => _notices.Remove(notice);

    /// <summary>
    /// Sets parameter <paramref name="id"/> to <paramref name="value"/> - a slider, a segmented
    /// control, the distribution. An invalid value is refused with its message and changes
    /// nothing. <paramref name="drag"/> - a pointer drag or a held slider key - asks for
    /// <see cref="Transition.None"/>, and starts a continuous move for a Model-class parameter or
    /// bins, a held change for n (rule 8).
    /// </summary>
    public LabChange ApplyParameter(string id, double value, bool drag = false)
    {
        var parameter = Definition.Parameter(id);
        var check = Definition.Check(id, value, Values);
        if (check != ParameterCheck.Valid)
        {
            return LabChange.Refused(MessageFor(parameter, check));
        }

        var continuous = parameter.Class == ParameterClass.Model || string.Equals(id, Lab01.BinsId, StringComparison.Ordinal);
        if (drag && continuous && !IsContinuousMove)
        {
            // A move starts: record whether it starts on a complete result of the current inputs,
            // so every item the release refills has its cached uniforms (rule 7, task 15b).
            _moveBeganComplete = IsRunCompleteForCurrentInputs();
            _moveSize = Parameters.SampleSize;
        }

        var change = ApplyValues(Values.With(id, value));
        if (!drag)
        {
            MarkDiscrete();
            return Pending(change);
        }

        _change = continuous || IsContinuousMove ? FillChange.Continuous : FillChange.Held;
        return change with { Transition = Transition.None };
    }

    /// <summary>
    /// Applies a value typed into parameter <paramref name="id"/>'s field (UX-14, UX-15): parsed
    /// by <see cref="NumberFormat.TryParse"/> and applied unsnapped when valid; otherwise refused
    /// with "&lt;symbol&gt; must be between ...", "... must be a whole number between ..." or the
    /// Uniform gap message, and the last valid value stays. Text that does not parse is refused
    /// with <see cref="LabText.CommaDecimalMessage"/> when a real parameter's text parses with its
    /// commas read as points, with <see cref="LabText.NumberMessage"/> otherwise, and with the
    /// whole-number message for an integer parameter (DEC-182). A choice parameter has no field and
    /// throws.
    /// </summary>
    public LabChange ApplyTypedValue(string id, string? text)
    {
        var parameter = Definition.Parameter(id);
        if (parameter.Kind == ParameterKind.Choice)
        {
            throw new ArgumentException($"Parameter '{id}' is a choice and has no typed field.", nameof(id));
        }

        if (!NumberFormat.TryParse(text, out var value))
        {
            if (parameter.Kind == ParameterKind.Integer)
            {
                return LabChange.Refused(MessageFor(parameter, ParameterCheck.OutOfRange));
            }

            return LabChange.Refused(NumberFormat.TryParse(text?.Replace(',', '.'), out _)
                ? _text.Lab.CommaDecimalMessage
                : _text.Lab.NumberMessage(_text.Lab01.ParameterSymbol(parameter.Id), parameter.Min, parameter.Max));
        }

        return ApplyParameter(id, value);
    }

    /// <summary>Applies preset <paramref name="id"/> (Q-005 <see cref="Preset.ApplyTo"/>); progress is kept, clamped to the size.</summary>
    public LabChange ApplyPreset(string id)
    {
        var preset = Definition.Presets.Single(p => string.Equals(p.Id, id, StringComparison.Ordinal));
        MarkDiscrete();
        return Pending(ApplyValues(preset.ApplyTo(Values)));
    }

    /// <summary>
    /// Applies Try-this experiment <paramref name="id"/> (Q-005 <see cref="TryThis.ApplyTo"/> and
    /// <see cref="TryThis.ProgressAfter"/>): <see cref="ProgressDirective.End"/> runs to the new
    /// size, <see cref="ProgressDirective.Keep"/> keeps progress clamped. It never starts playback.
    /// </summary>
    public LabChange ApplyTryThis(string id)
    {
        var tryThis = Definition.TryThis.Single(t => string.Equals(t.Id, id, StringComparison.Ordinal));
        var change = ApplyValues(tryThis.ApplyTo(Values));
        MarkDiscrete();
        var progress = tryThis.ProgressAfter(Playback.Progress, Parameters.SampleSize);
        if (progress != Playback.Progress)
        {
            if (progress == Playback.Max)
            {
                Playback.RunToEnd();
            }
            else
            {
                Playback.Seek(progress);
            }
        }

        return Pending(change);
    }

    /// <summary>"Reset to defaults": every parameter to its default; the seed is kept, progress clamped.</summary>
    public LabChange Reset()
    {
        MarkDiscrete();
        return Pending(ApplyValues(Definition.Defaults()));
    }

    /// <summary>
    /// Moves to <paramref name="seed"/> at the same progress (New seed, UX-31, with a seed from
    /// <c>Seed.New(RandomNumberGenerator.Fill)</c>; or a typed seed): a cross-fade.
    /// </summary>
    public LabChange ApplySeed(Seed seed)
    {
        if (seed == Seed)
        {
            return LabChange.To(Transition.None);
        }

        Seed = seed;
        MarkDiscrete();
        return Pending(LabChange.To(Transition.CrossFade));
    }

    /// <summary>
    /// Applies a typed seed, parsed by <see cref="Seed.TryParse"/>; a refused one keeps the last
    /// valid seed with "Seed must be 1 to 8 hex characters (0-9, a-f)." (UX-30).
    /// </summary>
    public LabChange ApplyTypedSeed(string? text) =>
        Seed.TryParse(text, out var seed) ? ApplySeed(seed) : LabChange.Refused(_text.Lab.SeedInvalid);

    /// <summary>
    /// A pointer drag ended (rule 8): ends a continuous move or an n drag. True when it ended a
    /// continuous move.
    /// </summary>
    public bool DragEnd() => EndMove();

    /// <summary>
    /// A held slider key was released, or its slider lost focus (rule 8): ends a continuous move
    /// or an n drag the repeats started, like <see cref="DragEnd"/>; ignored otherwise. True when
    /// it ended a continuous move.
    /// </summary>
    public bool SliderKeyEnd() => EndMove();

    /// <summary>
    /// Advances a playing playback to frame <paramref name="timestampMs"/> at
    /// <see cref="ObservationsPerSecond"/> times the speed; returns the observations added.
    /// </summary>
    public int Advance(double timestampMs) =>
        Playback.Advance(timestampMs, ObservationsPerSecond, Parameters.SampleSize);

    /// <summary>
    /// The transition of the newest applied change not yet drawn, then <see cref="Transition.None"/>
    /// until the next change (the frame loop takes it once per draw; the newest change wins).
    /// </summary>
    public Transition TakePendingTransition()
    {
        var transition = _pendingTransition;
        _pendingTransition = Transition.None;
        return transition;
    }

    /// <summary>
    /// The synchronous step, for reads when no frame runs (rule 13): when the values, the seed or
    /// the progress changed since the last complete snapshot, retargets the run (if the values or
    /// the seed changed), fills it completely and takes the complete snapshot, inside one try
    /// (rule 14); <see cref="Shown"/> becomes that snapshot. True when <see cref="Shown"/>
    /// changed. A throw sets <see cref="PlaybackState.Failed"/> and keeps the last valid snapshot
    /// (ENG-04).
    /// </summary>
    public bool Refresh()
    {
        var key = (Values, Seed, Playback.Progress);
        if (_computedKey is { } computed && KeyEquals(computed, key))
        {
            return ShowComplete();
        }

        if (_failedKey is { } failed && KeyEquals(failed, key))
        {
            return false;
        }

        try
        {
            RetargetIfChanged();
            _computation.Fill(_computation.Max, int.MaxValue);
            return TakeComplete(key) && ShowComplete();
        }
        catch (Exception exception) when (IsComputationError(exception))
        {
            Fail(key, exception);
            return false;
        }
    }

    /// <summary>
    /// One frame's step (spec Q-009, rules 7-10, 14), called by the stage before it draws: makes
    /// the session live, retargets the run if the values or the seed changed, fills one slice by
    /// <paramref name="policy"/>'s plan for <see cref="Change"/> - up to the progress first, then
    /// on towards n - and takes what <paramref name="policy"/>'s view asks for, all inside one
    /// try: on <see cref="FillView.Final"/> the complete snapshot (never beyond the ready prefix),
    /// which <see cref="Shown"/> becomes; on <see cref="FillView.Provisional"/> the provisional
    /// one, retaken when the inputs or the ready prefix changed; on a hold nothing, so
    /// <see cref="Shown"/> stays. <paramref name="policy"/> is the stage's own (it keeps the hold
    /// clock), with the caps <see cref="PreviewItemsPerFrame"/>, <see cref="HoldItemsPerFrame"/>
    /// and <see cref="RefillItemsPerFrame"/>.
    /// A throw sets <see cref="PlaybackState.Failed"/>, keeps the last valid result and is not
    /// retried until the inputs change (ENG-04).
    /// </summary>
    public Lab01FrameFill Refresh(FillPolicy policy, double timestampMs)
    {
        ArgumentNullException.ThrowIfNull(policy);
        IsLive = true;

        var key = (Values, Seed, Playback.Progress);
        if (_failedKey is { } failed && KeyEquals(failed, key))
        {
            return new Lab01FrameFill(FillView.Hold, false, _computation.Ready == _computation.Max, true);
        }

        try
        {
            RetargetIfChanged();
            var progress = key.Progress;
            var change = _change = Change;
            var plan = policy.Plan(_computation.Ready, _computation.Max, progress, change);
            if (plan.ItemCap > 0)
            {
                _computation.Fill(plan.Target, plan.ItemCap);
            }

            var ready = _computation.Ready;
            if (change == FillChange.AfterMove && ready == _computation.Max)
            {
                // The release fill is done: AfterMove never outlives it.
                _change = FillChange.Discrete;
            }

            var view = policy.View(ready, _computation.Max, progress, change, timestampMs);
            var shownChanged = view switch
            {
                FillView.Final => TakeComplete(key) && ShowComplete(),
                FillView.Provisional => TakeProvisional((key.Values, key.Seed, progress, ready)),
                _ => false,
            };

            return new Lab01FrameFill(view, shownChanged, ready == _computation.Max, false);
        }
        catch (Exception exception) when (IsComputationError(exception))
        {
            Fail(key, exception);
            return new Lab01FrameFill(FillView.Hold, false, _computation.Ready == _computation.Max, true);
        }
    }

    // Takes the complete snapshot for key unless it is already taken; false when the run is not
    // ready that far (it never asks beyond Ready).
    private bool TakeComplete((ParameterValues Values, Seed Seed, int Progress) key)
    {
        if (_computedKey is { } computed && KeyEquals(computed, key))
        {
            return true;
        }

        if (_computation.Ready < key.Progress)
        {
            return false;
        }

        _complete = new Lab01Result(_computation.Snapshot(key.Progress), Parameters);
        _computedKey = key;
        _failedKey = null;
        LastError = null;
        return true;
    }

    // Shows the complete result; true when that changed what is shown.
    private bool ShowComplete()
    {
        if (ReferenceEquals(_shown, _complete))
        {
            return false;
        }

        _shown = _complete;
        _provisionalKey = null;
        return true;
    }

    private bool TakeProvisional((ParameterValues Values, Seed Seed, int Progress, int Ready) key)
    {
        if (_provisionalKey is { } shown && ProvisionalKeyEquals(shown, key))
        {
            return false;
        }

        _shown = new Lab01Result(_computation.Provisional(key.Progress), Parameters);
        _provisionalKey = key;
        _failedKey = null;
        LastError = null;
        return true;
    }

    private void RetargetIfChanged()
    {
        if (_retargeted is { } at && at.Values.Equals(Values) && at.Seed == Seed)
        {
            return;
        }

        _computation.Retarget(Parameters, Seed);
        _retargeted = (Values, Seed);
    }

    private void RefreshIfNotLive()
    {
        if (!IsLive)
        {
            Refresh();
        }
    }

    private void Fail((ParameterValues Values, Seed Seed, int Progress) key, Exception exception)
    {
        _failedKey = key;
        LastError = exception;
        Playback.Fail(ComputationErrorReason);
    }

    // Ends a continuous move or an n drag: the fill left after a move that began on a complete
    // result, with no larger n since, is AfterMove (its refill cap); any other is Discrete.
    private bool EndMove()
    {
        var ended = _change == FillChange.Continuous;
        if (ended && _moveBeganComplete && Parameters.SampleSize <= _moveSize)
        {
            _change = FillChange.AfterMove;
            _afterMoveProgress = Playback.Progress;
        }
        else
        {
            _change = FillChange.Discrete;
        }

        _moveBeganComplete = false;
        return ended;
    }

    // A change other than a drag; it does not end a continuous move in progress (rule 8), but the
    // fill after it is no longer only a refill, so the move's release is Discrete.
    private void MarkDiscrete()
    {
        if (_change != FillChange.Continuous)
        {
            _change = FillChange.Discrete;
        }

        _moveBeganComplete = false;
    }

    // The run is retargeted to the current values and seed and filled to its maximum.
    private bool IsRunCompleteForCurrentInputs() =>
        _retargeted is { } at && at.Values.Equals(Values) && at.Seed == Seed
        && _computation.Max > 0 && _computation.Ready >= _computation.Max;

    private static bool IsComputationError(Exception exception) =>
        exception is ArgumentException or InvalidOperationException or ArithmeticException or IndexOutOfRangeException;

    // The canonical query Open would leave for link, without opening it: the progress clamped to
    // the sample size (spec Q-053, B2a).
    private static string CanonicalQueryOf(LinkParseResult link) =>
        LabLink.Format(Definition, link.Values, link.Seed,
            Math.Clamp(link.Progress, 0, Lab01Parameters.From(link.Values).SampleSize));

    private void Open(LinkParseResult link, string? appliedQuery, double speed)
    {
        Values = link.Values;
        Parameters = Lab01Parameters.From(link.Values);
        Seed = link.Seed;
        var size = Parameters.SampleSize;
        Playback = new Playback(size) { Speed = speed };

        // A link's t above the size is clamped silently and shows Completed (product-owner).
        var progress = Math.Clamp(link.Progress, 0, size);
        if (progress == size)
        {
            Playback.RunToEnd();
        }
        else
        {
            Playback.Seek(progress);
        }

        _notices.Clear();
        _notices.AddRange(Lab01LinkNotices.For(link, _text.Lab, _text.Lab01));
        LastAppliedQuery = appliedQuery;
        _failedKey = null;
        _pendingTransition = Transition.None;
        _change = FillChange.Discrete;
        _moveBeganComplete = false;
        OpenCount++;
    }

    private LabChange ApplyValues(ParameterValues next)
    {
        var transition = TransitionBetween(Values, next);
        Values = next;
        Parameters = Lab01Parameters.From(next);
        if (Playback.Max != Parameters.SampleSize)
        {
            Playback.ClampTo(Parameters.SampleSize);
        }

        return LabChange.To(transition);
    }

    private LabChange Pending(LabChange change)
    {
        if (change.Applied && change.Transition != Transition.None)
        {
            _pendingTransition = change.Transition;
        }

        return change;
    }

    private static Transition TransitionBetween(ParameterValues current, ParameterValues next)
    {
        bool structure = false, morph = false, size = false;
        foreach (var parameter in Definition.Parameters)
        {
            if (current[parameter.Id].Equals(next[parameter.Id]) || !Definition.Applies(parameter.Id, next))
            {
                continue;
            }

            switch (parameter.Class)
            {
                case ParameterClass.Structure:
                    structure = true;
                    break;
                case ParameterClass.Size:
                    size = true;
                    break;
                default:
                    morph = true;
                    break;
            }
        }

        return structure ? Transition.CrossFade
            : morph ? Transition.Morph
            : size ? Transition.Grow
            : Transition.None;
    }

    private string MessageFor(ParameterDefinition parameter, ParameterCheck check)
    {
        if (check == ParameterCheck.ConstraintViolated)
        {
            return _text.Lab.GapMessage(
                _text.Lab01.ParameterSymbol(Lab01.AId), _text.Lab01.ParameterSymbol(Lab01.BId), Lab01.MinUniformWidth);
        }

        if (check == ParameterCheck.NotAChoice)
        {
            throw new ArgumentOutOfRangeException(
                nameof(check), check, $"Parameter '{parameter.Id}' takes a choice index.");
        }

        var symbol = _text.Lab01.ParameterSymbol(parameter.Id);
        return parameter.Kind == ParameterKind.Integer
            ? _text.Lab.WholeNumberMessage(symbol, parameter.Min, parameter.Max)
            : _text.Lab.RangeMessage(symbol, parameter.Min, parameter.Max);
    }

    private static bool KeyEquals(
        (ParameterValues Values, Seed Seed, int Progress) left,
        (ParameterValues Values, Seed Seed, int Progress) right) =>
        left.Values.Equals(right.Values) && left.Seed == right.Seed && left.Progress == right.Progress;

    private static string Normalise(string? query) =>
        string.IsNullOrEmpty(query) ? string.Empty : query[0] == '?' ? query[1..] : query;

    private static bool ProvisionalKeyEquals(
        (ParameterValues Values, Seed Seed, int Progress, int Ready) left,
        (ParameterValues Values, Seed Seed, int Progress, int Ready) right) =>
        left.Values.Equals(right.Values) && left.Seed == right.Seed && left.Progress == right.Progress
        && left.Ready == right.Ready;

    private static ILab01Computation ComputationFor(Lab01Compute? compute) =>
        compute is null ? new Lab01RunComputation() : new ComputeAdapter(compute);

    // The Q-006 seam as a computation: every fill is complete at once and every snapshot, final
    // or provisional, is one call of the delegate.
    private sealed class ComputeAdapter(Lab01Compute compute) : ILab01Computation
    {
        private Lab01Parameters? _parameters;
        private Seed _seed;

        public int Ready { get; private set; }

        public int Max => _parameters?.SampleSize ?? 0;

        public void Retarget(Lab01Parameters parameters, Seed seed)
        {
            _parameters = parameters;
            _seed = seed;
            Ready = 0;
        }

        public int Fill(int target, int maxItems)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(target);
            ArgumentOutOfRangeException.ThrowIfNegative(maxItems);
            Ready = Max;
            return Ready;
        }

        public Lab01Snapshot Snapshot(int progress) => compute(Parameters, _seed, progress);

        public Lab01Snapshot Provisional(int progress) => compute(Parameters, _seed, progress);

        private Lab01Parameters Parameters =>
            _parameters ?? throw new InvalidOperationException("Retarget the LAB01 computation first.");
    }
}
