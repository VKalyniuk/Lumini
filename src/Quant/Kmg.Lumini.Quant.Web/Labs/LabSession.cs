using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>What one frame's <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}.Refresh(FillPolicy, double)"/> did.</summary>
/// <param name="View">What the frame shows, from <see cref="FillPolicy.View"/>; <see cref="FillView.Hold"/> after a failure.</param>
/// <param name="ShownChanged">True when the session's <c>Shown</c> is a new result to draw.</param>
/// <param name="IsComplete">True when the run is filled to its maximum: no further frame is needed for the fill.</param>
/// <param name="Failed">True when the step failed, now or before for the same inputs (ENG-04): no frame is needed for the fill.</param>
public readonly record struct LabFrameFill(FillView View, bool ShownChanged, bool IsComplete, bool Failed);

/// <summary>What the draw-dependent parts of a lab page show (DEC-54).</summary>
public enum LabDrawState
{
    /// <summary>The session's <c>Shown</c> holds a result: draw it.</summary>
    Result,

    /// <summary>
    /// Above the session's work level and nothing computed: the prerender, the no-script view, a
    /// stage that is not live, or a first live computation that failed. The charts show
    /// <see cref="LabText.AboveLevelCaption"/>; an empirical readout "—" with
    /// <see cref="LabText.AboveLevelReason"/>.
    /// </summary>
    NotComputed,

    /// <summary>
    /// Live above the level, before the first complete frame: no caption; an empirical readout
    /// "—" with <see cref="LabText.Computing"/>, not announced.
    /// </summary>
    Computing,
}

/// <summary>
/// What <see cref="LabStageFrame{TSession, TParameters, TResult, TModel}"/> needs of a session
/// (spec Q-019, Contracts): the frame's fill and its playback.
/// </summary>
/// <typeparam name="TParameters">The lab's typed parameters.</typeparam>
/// <typeparam name="TResult">A snapshot with the parameters it was computed for.</typeparam>
public interface ILabFrameSession<TParameters, TResult>
    where TParameters : class
    where TResult : class
{
    /// <summary>True once the stage's frames fill the run.</summary>
    bool IsLive { get; }

    /// <summary>True when <see cref="Shown"/> holds a result (DEC-54).</summary>
    bool HasResult { get; }

    /// <summary>What the stage shows; null while <see cref="HasResult"/> is false.</summary>
    TResult? Shown { get; }

    /// <summary>The typed current parameters.</summary>
    TParameters Parameters { get; }

    /// <summary>The playback.</summary>
    Playback Playback { get; }

    /// <summary>Advances a playing playback to frame <paramref name="timestampMs"/>; returns the progress units added.</summary>
    int Advance(double timestampMs);

    /// <summary>One frame's step, called by the stage before it draws.</summary>
    LabFrameFill Refresh(FillPolicy policy, double timestampMs);

    /// <summary>The transition of the newest applied change not yet drawn, then <see cref="Transition.None"/>.</summary>
    Transition TakePendingTransition();
}

/// <summary>
/// The session LAB02-LAB09 share (spec Q-019, Contracts and Domain; DEC-110): the parameter
/// values, the seed, the <see cref="Labs.Playback"/> and one computation that fills in slices. It
/// applies a change - a parameter, a typed value, a preset, a Try this, reset, a new or typed seed
/// - and reports the <see cref="Transition"/> it asks for; it owns the canonical query, the Share
/// URL, the link's notices, the work-warning state, the DEC-54 fill before live and the ENG-04
/// failure handling. A lab's own rules come in through the protected hooks. Plain C#: no JS
/// interop, no clock, no random source.
/// </summary>
/// <remarks>
/// <para><b>Construction</b> (rule 2): the base constructor makes no virtual call; the derived
/// constructor ends with <see cref="Initialise"/>, which opens, refreshes and throws when the
/// first computation at or below the level failed.</para>
/// <para><b>Fill before live</b> (DEC-54): until the stage's first frame
/// (<see cref="Refresh(FillPolicy, double)"/>) the session is not live, and a read of
/// <see cref="Shown"/> or <see cref="Complete"/> fills completely and synchronously - only when
/// <see cref="WorkTotal"/> is at or below <see cref="WorkWarningLevel"/>. Above it nothing is
/// computed before live: <see cref="HasResult"/> is false and <see cref="DrawState"/> says what to
/// render instead. Live, <see cref="HasResult"/> turns true at the first complete frame, which asks
/// for no transition.</para>
/// <para><b>Moves</b> (DEC-44, DEC-46): a drag or held key on a continuous parameter
/// (<see cref="IsContinuous"/>) is a continuous move until <see cref="DragEnd"/> or
/// <see cref="SliderKeyEnd"/>; any other drag holds (<see cref="FillChange.Held"/>). A release is
/// <see cref="FillChange.AfterMove"/> when <see cref="ReleasesIntoAfterMove"/> says so, else
/// <see cref="FillChange.Discrete"/>.</para>
/// <para><b>Without progress</b> (spec Q-032, rules 6-12): when the current values have no
/// progress (<see cref="LabDefinition.ProgressMaxOf"/> is null, <see cref="HasProgress"/> false)
/// the playback is pinned at its end, <see cref="SizeOf"/> - the run's work-item count - so the
/// key, the fill plan and the snapshot run at the run's maximum; <see cref="Advance"/> adds
/// nothing, a Try this sets no progress and <see cref="CanonicalQuery"/> has no <c>t</c>. A move
/// from outside (a preview, a stray bar) is undone before the next key is read.</para>
/// </remarks>
/// <typeparam name="TParameters">The lab's typed parameters.</typeparam>
/// <typeparam name="TSnapshot">The lab's snapshot.</typeparam>
/// <typeparam name="TResult">A snapshot with the parameters it was computed for.</typeparam>
/// <typeparam name="TComputation">The lab's computation seam.</typeparam>
public abstract class LabSession<TParameters, TSnapshot, TResult, TComputation> : ILabFrameSession<TParameters, TResult>
    where TParameters : class
    where TResult : class
    where TComputation : class, ILabComputation<TParameters, TSnapshot>
{
    /// <summary>The reason code of a failed computation, in <see cref="Playback.FailureReason"/>.</summary>
    public const string ComputationErrorReason = "computation-error";

    private readonly LabDefinition _definition;
    private readonly TComputation _computation;
    private readonly string _relativePath;
    private readonly string _labCode;
    private readonly List<LabNotice> _notices = [];

    private TResult? _complete;
    private TResult? _shown;
    private (ParameterValues Values, Seed Seed)? _retargeted;
    private (ParameterValues Values, Seed Seed, int Progress)? _computedKey;
    private (ParameterValues Values, Seed Seed, int Progress, int Ready)? _provisionalKey;
    private (ParameterValues Values, Seed Seed, int Progress)? _failedKey;
    private Transition _pendingTransition;
    private FillChange _change = FillChange.Discrete;

    // The progress when the move ended into AfterMove: playback or the scrubber moving it ends AfterMove.
    private int _afterMoveProgress;

    // Whether the current values have progress, and SizeOf(Parameters): both set on open and on
    // every values change (spec Q-032, rules 6 and 9), never recomputed per read.
    private bool _hasProgress;
    private int _size;

    /// <summary>
    /// A session of the lab <paramref name="definition"/> over <paramref name="computation"/>, with
    /// the work level <paramref name="workWarningLevel"/>. It makes no virtual call (rule 2): the
    /// derived constructor ends with <see cref="Initialise"/>.
    /// </summary>
    /// <param name="definition">The lab's definition.</param>
    /// <param name="computation">The computation the session fills.</param>
    /// <param name="workWarningLevel">The work level, not negative.</param>
    /// <param name="relativePath">The lab's path relative to the site's base URI.</param>
    /// <param name="labCode">The lab's code, "LAB04", in the first-computation failure.</param>
    /// <param name="text">The bundle the session words its messages and notices in (spec Q-060, R4).</param>
    protected LabSession(
        LabDefinition definition,
        TComputation computation,
        int workWarningLevel,
        string relativePath,
        string labCode,
        QuantText text)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(computation);
        ArgumentOutOfRangeException.ThrowIfNegative(workWarningLevel);
        ArgumentNullException.ThrowIfNull(text);
        _definition = definition;
        _computation = computation;
        WorkWarningLevel = workWarningLevel;
        _relativePath = relativePath;
        _labCode = labCode;
        Text = text;
    }

    /// <summary>The bundle the session words its messages and notices in (spec Q-060, R4).</summary>
    protected QuantText Text { get; }

    /// <summary>The current parameter values, all valid.</summary>
    public ParameterValues Values { get; private set; } = null!;

    /// <summary>The typed view of <see cref="Values"/>.</summary>
    public TParameters Parameters { get; private set; } = null!;

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>
    /// The playback; its <see cref="Playback.Max"/> is always the lab's size (<see cref="SizeOf"/>):
    /// the progress bound, or the work-item count while <see cref="HasProgress"/> is false, when
    /// the playback is pinned at that end (spec Q-032).
    /// </summary>
    public Playback Playback { get; private set; } = null!;

    /// <summary>
    /// True when the current values have progress (<see cref="LabDefinition.ProgressMaxOf"/> is
    /// not null; spec Q-032, rule 6); set on open and on every values change.
    /// </summary>
    public bool HasProgress => _hasProgress;

    /// <summary>The computation the session fills; a chart model reads its running series.</summary>
    public TComputation Computation => _computation;

    /// <summary>
    /// The work level, in draws, above which the session shows the work warning and fills nothing
    /// before live (DEC-49, DEC-54).
    /// </summary>
    public int WorkWarningLevel { get; }

    /// <summary>The notices of the link the session opened from, version first (ENG-42).</summary>
    public IReadOnlyList<LabNotice> Notices => _notices;

    /// <summary>The raw query the session last opened from, without a leading <c>?</c>; null when it was opened from a parsed link.</summary>
    public string? LastAppliedQuery { get; private set; }

    /// <summary>
    /// How many times the session opened: 1 after construction, one more per re-open from a link
    /// (spec Q-045, A3b). A frame that sees it change fits its held chart tops afresh.
    /// </summary>
    public int OpenCount { get; private set; }

    /// <summary>The exception of the last failed computation.</summary>
    public Exception? LastError { get; private set; }

    /// <summary>True while a failed computation left the last valid result on show (ENG-04); false when there is none.</summary>
    public bool IsPartial => Playback.State == PlaybackState.Failed && _failedKey is not null && _complete is not null;

    /// <summary>True while a failed computation left no complete result (spec Q-054, rule 2): <see cref="IsPartial"/>'s counterpart.</summary>
    public bool IsFailedWithoutResult => Playback.State == PlaybackState.Failed && _failedKey is not null && _complete is null;

    /// <summary>
    /// True when <see cref="Shown"/> holds a result (DEC-54): from the constructor's fill at or
    /// below the level; above it, from the first complete live frame.
    /// </summary>
    public bool HasResult
    {
        get
        {
            RefreshIfNotLive();
            return _shown is not null;
        }
    }

    /// <summary>What the draw-dependent parts render: a result, or the DEC-54 state, prerendered or computing.</summary>
    public LabDrawState DrawState =>
        HasResult ? LabDrawState.Result
        : IsLive && !IsFailedForCurrentInputs ? LabDrawState.Computing
        : LabDrawState.NotComputed;

    /// <summary>The reason an empirical readout shows "—" with no result: <see cref="LabText.AboveLevelReason"/> or <see cref="LabText.Computing"/>; null with a result.</summary>
    public string? DrawPendingReason => DrawState switch
    {
        LabDrawState.NotComputed => Text.Lab.AboveLevelReason,
        LabDrawState.Computing => Text.Lab.Computing,
        _ => null,
    };

    /// <summary>
    /// The last complete result; null while <see cref="HasResult"/> is false. While the session
    /// is not live it is recomputed, filling completely, if the inputs changed and the work is at
    /// or below the level; after a failed computation it is the last valid one.
    /// </summary>
    public TResult? Complete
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
    /// before it. Null while <see cref="HasResult"/> is false. While not live, as <see cref="Complete"/>.
    /// </summary>
    public TResult? Shown
    {
        get
        {
            RefreshIfNotLive();
            return _shown;
        }
    }

    /// <summary>The run's ready prefix for the current inputs (after the last step).</summary>
    public int Ready => _computation.Ready;

    /// <summary>True once the stage's frames fill the run (<see cref="Refresh(FillPolicy, double)"/> has run).</summary>
    public bool IsLive { get; private set; }

    /// <summary>True during a continuous move (DEC-44): a drag of a continuous parameter, until <see cref="DragEnd"/> or <see cref="SliderKeyEnd"/>.</summary>
    public bool IsContinuousMove => _change == FillChange.Continuous;

    /// <summary>
    /// The kind of the newest change, for <see cref="FillPolicy"/>: <see cref="FillChange.Continuous"/>
    /// during a continuous move, <see cref="FillChange.Held"/> during a held drag,
    /// <see cref="FillChange.AfterMove"/> from a release that qualifies until its fill completes or
    /// another change takes over (playback or the scrubber moving the progress included), otherwise
    /// <see cref="FillChange.Discrete"/>.
    /// </summary>
    public FillChange Change =>
        _change == FillChange.AfterMove && Playback.Progress != _afterMoveProgress ? FillChange.Discrete : _change;

    /// <summary>The total work, in draws, compared with <see cref="WorkWarningLevel"/>.</summary>
    public abstract long WorkTotal { get; }

    /// <summary>True when the work-warning line shows: <see cref="WorkTotal"/> above <see cref="WorkWarningLevel"/> (DEC-49).</summary>
    public bool ShowsWorkWarning => WorkTotal > WorkWarningLevel;

    /// <summary>The canonical query of the current state, <see cref="LabLink.Format"/>, current progress included; without progress no <c>t</c> (spec Q-032, rule 12).</summary>
    public string CanonicalQuery => LabLink.Format(_definition, Values, Seed, _hasProgress ? Playback.Progress : 0);

    /// <summary>The playback units per second at 1x.</summary>
    protected abstract double UnitsPerSecond { get; }

    /// <summary>The items one progress unit costs at most: the fill plan's items per progress unit.</summary>
    protected abstract int ItemsPerUnit { get; }

    /// <summary>The most progress units a provisional frame fills; null, no limit.</summary>
    protected virtual int? ProvisionalUnitLimit => null;

    // At or below the session's level: the session fills completely before live.
    private bool IsWithinWorkLevel => !ShowsWorkWarning;

    private bool IsFailedForCurrentInputs =>
        Playback.State == PlaybackState.Failed && _failedKey is { } failed
        && KeyEquals(failed, (Values, Seed, Playback.Progress));

    /// <summary>
    /// The Share URL (ENG-43): <paramref name="baseUri"/> (<c>NavigationManager.BaseUri</c>) + the
    /// lab's relative path under the session's language prefix (<c>es/labs/...</c>; none in English,
    /// <see cref="SitePaths.For"/>) + <c>?</c> + <see cref="CanonicalQuery"/>.
    /// </summary>
    public string ShareUrl(string baseUri)
    {
        ArgumentException.ThrowIfNullOrEmpty(baseUri);
        var root = baseUri.EndsWith('/') ? baseUri : baseUri + "/";
        return root + SitePaths.For(Text.Language, "/" + _relativePath)[1..] + "?" + CanonicalQuery;
    }

    /// <summary>
    /// Re-opens from <paramref name="query"/> (a same-page navigation): a no-op exactly when the
    /// query, parsed and adjusted as an opening would apply it, formats to the current
    /// <see cref="CanonicalQuery"/> (spec Q-053, B2a). A re-open resets the values, the seed, the
    /// playback (its speed is kept) and the notices, and keeps the work level; true when it did.
    /// Before live it fills synchronously only at or below the level (DEC-54).
    /// </summary>
    public bool Reopen(string? query)
    {
        var normalised = NormaliseQuery(query);
        var link = AdjustLink(LabLink.Parse(_definition, normalised));
        if (string.Equals(CanonicalQueryOf(link), CanonicalQuery, StringComparison.Ordinal))
        {
            return false;
        }

        OpenAdjusted(link, normalised, Playback.Speed);
        _pendingTransition = Transition.CrossFade;
        return true;
    }

    /// <summary>Removes <paramref name="notice"/> from <see cref="Notices"/> ("Dismiss notice").</summary>
    public void DismissNotice(LabNotice notice) => _notices.Remove(notice);

    /// <summary>
    /// Sets parameter <paramref name="id"/> to <paramref name="value"/>. An invalid value is
    /// refused with its message (<see cref="MessageFor"/>) and changes nothing.
    /// <paramref name="drag"/> - a pointer drag or a held slider key - asks for
    /// <see cref="Transition.None"/>, and starts a continuous move for a continuous parameter
    /// (<see cref="IsContinuous"/>, <see cref="OnMoveStarting"/>), a held change for any other
    /// (<see cref="OnHeldDragStarting"/>); both hooks run before the values change (rule 3a).
    /// </summary>
    public LabChange ApplyParameter(string id, double value, bool drag = false)
    {
        var parameter = _definition.Parameter(id);
        var check = _definition.Check(id, value, Values);
        if (check != ParameterCheck.Valid)
        {
            return LabChange.Refused(MessageFor(parameter, check));
        }

        return ApplyChecked(id, IsContinuous(parameter), Values.With(id, value), drag);
    }

    /// <summary>
    /// Sets parameters <paramref name="firstId"/> and <paramref name="secondId"/> as one change
    /// (spec Q-066, *Two values as one change*): <paramref name="second"/> is checked against the
    /// values with <paramref name="first"/> applied, and one invalid value refuses both with its
    /// message. The change is continuous only when both parameters are; the move hook runs once,
    /// with <paramref name="firstId"/>. Otherwise as <see cref="ApplyParameter"/>.
    /// </summary>
    public LabChange ApplyParameters(string firstId, double first, string secondId, double second, bool drag = false)
    {
        var firstParameter = _definition.Parameter(firstId);
        var firstCheck = _definition.Check(firstId, first, Values);
        if (firstCheck != ParameterCheck.Valid)
        {
            return LabChange.Refused(MessageFor(firstParameter, firstCheck));
        }

        var withFirst = Values.With(firstId, first);
        var secondParameter = _definition.Parameter(secondId);
        var secondCheck = _definition.Check(secondId, second, withFirst);
        if (secondCheck != ParameterCheck.Valid)
        {
            return LabChange.Refused(MessageFor(secondParameter, secondCheck));
        }

        var continuous = IsContinuous(firstParameter) && IsContinuous(secondParameter);
        return ApplyChecked(firstId, continuous, withFirst.With(secondId, second), drag);
    }

    // The checked values of ApplyParameter and ApplyParameters: the drag hooks for hookId run
    // before the values change (rule 3a), then a discrete change or a drag's continuous or held one.
    private LabChange ApplyChecked(string hookId, bool continuous, ParameterValues values, bool drag)
    {
        if (drag && continuous && !IsContinuousMove)
        {
            OnMoveStarting(hookId);
        }
        else if (drag && !continuous && Change != FillChange.Held)
        {
            OnHeldDragStarting(hookId);
        }

        var change = ApplyValues(values);
        if (!drag)
        {
            MarkDiscrete();
            return Pending(change);
        }

        _change = continuous || IsContinuousMove ? FillChange.Continuous : FillChange.Held;
        return change with { Transition = Transition.None };
    }

    /// <summary>
    /// Applies a value typed into parameter <paramref name="id"/>'s field (UX-14, UX-15): parsed by
    /// <see cref="NumberFormat.TryParse"/> and, when valid, applied as the lab's
    /// <see cref="Normalise"/> leaves it, as a discrete change; otherwise refused with its message, keeping the last valid value. Text that does not parse
    /// is refused with <see cref="LabText.CommaDecimalMessage"/> when a real parameter's text
    /// parses with its commas read as points, with <see cref="LabText.NumberMessage"/> otherwise,
    /// and with the whole-number message for an integer parameter (DEC-182). A choice parameter
    /// has no field and throws. A parameter with a <see cref="ControlSpecOf"/> spec reads the text in
    /// its display units (<see cref="ControlSpec.TryParseDisplay"/>), checks the commas on the text
    /// without its unit and names its display bounds and unit when refusing (spec Q-044, rules 3
    /// and 5).
    /// </summary>
    public LabChange ApplyTypedValue(string id, string? text)
    {
        var parameter = _definition.Parameter(id);
        if (parameter.Kind == ParameterKind.Choice)
        {
            throw new ArgumentException($"Parameter '{id}' is a choice and has no typed field.", nameof(id));
        }

        var spec = ControlSpecOf(parameter);
        var value = 0d;
        if (!(spec?.TryParseDisplay(text, out value) ?? NumberFormat.TryParse(text, out value)))
        {
            if (parameter.Kind == ParameterKind.Integer)
            {
                return LabChange.Refused(MessageFor(parameter, ParameterCheck.OutOfRange));
            }

            return LabChange.Refused(NumberFormat.TryParse((spec?.StripDisplayUnit(text) ?? text)?.Replace(',', '.'), out _)
                ? Text.Lab.CommaDecimalMessage
                : spec?.NumberMessage(Text.Lab, Symbol(parameter), parameter.Min, parameter.Max)
                    ?? Text.Lab.NumberMessage(Symbol(parameter), parameter.Min, parameter.Max));
        }

        return ApplyParameter(id, value);
    }

    /// <summary>Applies preset <paramref name="id"/> (<see cref="Preset.ApplyTo"/>); the seed and the progress are kept.</summary>
    public LabChange ApplyPreset(string id)
    {
        var preset = _definition.Presets.Single(p => string.Equals(p.Id, id, StringComparison.Ordinal));
        MarkDiscrete();
        return Pending(ApplyValues(preset.ApplyTo(Values)));
    }

    /// <summary>
    /// Applies Try-this experiment <paramref name="id"/> (<see cref="TryThis.ApplyTo"/> and
    /// <see cref="TryThis.ProgressAfter"/>): <see cref="ProgressDirective.End"/> runs to the new
    /// size. It never starts playback. When the new values have no progress the directive is
    /// ignored (spec Q-032, rule 11).
    /// </summary>
    public LabChange ApplyTryThis(string id)
    {
        var tryThis = _definition.TryThis.Single(t => string.Equals(t.Id, id, StringComparison.Ordinal));
        var change = ApplyValues(tryThis.ApplyTo(Values));
        MarkDiscrete();
        if (!_hasProgress)
        {
            return Pending(change);
        }

        var progress = tryThis.ProgressAfter(Playback.Progress, SizeOf(Parameters));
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
        return Pending(ApplyValues(_definition.Defaults()));
    }

    /// <summary>Moves to <paramref name="seed"/> at the same progress (New seed, UX-31; or a typed seed): a cross-fade.</summary>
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

    /// <summary>Applies a typed seed, parsed by <see cref="Seed.TryParse"/>; a refused one keeps the last valid seed (UX-30).</summary>
    public LabChange ApplyTypedSeed(string? text) =>
        Seed.TryParse(text, out var seed) ? ApplySeed(seed) : LabChange.Refused(Text.Lab.SeedInvalid);

    /// <summary>A pointer drag ended: ends a continuous move or a held drag. True when it ended a continuous move.</summary>
    public bool DragEnd() => EndMove();

    /// <summary>A held slider key was released, or its slider lost focus: as <see cref="DragEnd"/>.</summary>
    public bool SliderKeyEnd() => EndMove();

    /// <summary>
    /// Advances a playing playback to frame <paramref name="timestampMs"/> at
    /// <see cref="UnitsPerSecond"/> times the speed; returns the units added. Without progress it
    /// re-pins a playback moved from outside and adds nothing (spec Q-032, rule 10).
    /// </summary>
    public int Advance(double timestampMs)
    {
        if (!_hasProgress)
        {
            RepinIfMoved();
            return 0;
        }

        return Playback.Advance(timestampMs, UnitsPerSecond, SizeOf(Parameters));
    }

    /// <summary>The transition of the newest applied change not yet drawn, then <see cref="Transition.None"/> until the next change.</summary>
    public Transition TakePendingTransition()
    {
        var transition = _pendingTransition;
        _pendingTransition = Transition.None;
        return transition;
    }

    /// <summary>
    /// The synchronous step, for reads when no frame runs: at or below the level, when the values,
    /// the seed or the progress changed since the last complete result, retargets the run, fills
    /// it completely and takes the complete snapshot; above the level it computes nothing and
    /// leaves no result (DEC-54). True when <see cref="Shown"/> changed. A throw from the retarget,
    /// the fill or the snapshot sets <see cref="PlaybackState.Failed"/> and keeps the last valid
    /// result (ENG-04). Without progress it first re-pins a playback moved from outside, and a run
    /// whose maximum is not the playback's throws (spec Q-032, rules 7a and 9).
    /// </summary>
    public bool Refresh()
    {
        RepinIfMoved();
        if (!IsWithinWorkLevel)
        {
            var hadResult = _shown is not null;
            _complete = null;
            _shown = null;
            _computedKey = null;
            _provisionalKey = null;
            return hadResult;
        }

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
        }
        catch (Exception exception) when (IsComputationError(exception))
        {
            Fail(key, exception);
            return false;
        }

        CheckWorkAgreement();
        try
        {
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
    /// <paramref name="policy"/>'s plan for <see cref="Change"/> with <see cref="ItemsPerUnit"/> as
    /// the items per progress unit (a continuous move no further than
    /// <see cref="ProvisionalUnitLimit"/>), and takes what the view asks for - the complete snapshot on
    /// <see cref="FillView.Final"/>, the provisional one on <see cref="FillView.Provisional"/>,
    /// nothing on a hold. An AfterMove change ends once its fill is complete.
    /// Before the first result a continuous move plans and views as
    /// <see cref="FillChange.Discrete"/>, and the first complete frame drops any pending transition
    /// (DEC-54: drawn with no morph). A throw from the retarget, the fill or the snapshot sets
    /// <see cref="PlaybackState.Failed"/>, keeps the last valid result (or none) and is not
    /// retried until the inputs change (ENG-04). Without progress it first re-pins a playback
    /// moved from outside, and a run whose maximum is not the playback's throws (spec Q-032,
    /// rules 7a and 9).
    /// </summary>
    public LabFrameFill Refresh(FillPolicy policy, double timestampMs)
    {
        ArgumentNullException.ThrowIfNull(policy);
        IsLive = true;
        RepinIfMoved();

        var key = (Values, Seed, Playback.Progress);
        if (_failedKey is { } failed && KeyEquals(failed, key))
        {
            return new LabFrameFill(FillView.Hold, false, _computation.Ready == _computation.Max, true);
        }

        try
        {
            RetargetIfChanged();
        }
        catch (Exception exception) when (IsComputationError(exception))
        {
            Fail(key, exception);
            return new LabFrameFill(FillView.Hold, false, _computation.Ready == _computation.Max, true);
        }

        CheckWorkAgreement();
        try
        {
            var progress = key.Progress;
            var change = _change = Change;
            var hadResult = _shown is not null;
            var planned = !hadResult && change == FillChange.Continuous ? FillChange.Discrete : change;
            var plan = policy.Plan(_computation.Ready, _computation.Max, progress, planned, ItemsPerUnit);
            var limit = planned == FillChange.Continuous ? ProvisionalUnitLimit : null;
            if (limit is { } units)
            {
                // A continuous move fills no further than the lab's provisional limit.
                var target = Math.Min(plan.Target, units);
                if (plan.ItemCap > 0 && target > _computation.Ready)
                {
                    _computation.Fill(target, plan.ItemCap);
                }
            }
            else if (plan.ItemCap > 0)
            {
                _computation.Fill(plan.Target, plan.ItemCap);
            }

            var ready = _computation.Ready;
            if (change == FillChange.AfterMove && ready == _computation.Max)
            {
                // The release fill is done: AfterMove never outlives it.
                _change = FillChange.Discrete;
            }

            var view = policy.View(ready, _computation.Max, progress, planned, timestampMs);
            var shownChanged = view switch
            {
                FillView.Final => TakeComplete(key) && ShowComplete(),
                FillView.Provisional => TakeProvisional((key.Values, key.Seed, progress, ready)),
                _ => false,
            };

            if (!hadResult && _shown is not null)
            {
                // The first complete frame above the level is drawn with no morph (DEC-54).
                _pendingTransition = Transition.None;
            }

            return new LabFrameFill(view, shownChanged, ready == _computation.Max, false);
        }
        catch (Exception exception) when (IsComputationError(exception))
        {
            Fail(key, exception);
            return new LabFrameFill(FillView.Hold, false, _computation.Ready == _computation.Max, true);
        }
    }

    /// <summary>
    /// Ends the derived constructor (rule 2): opens from <paramref name="link"/>, refreshes, and
    /// throws when nothing was computed and the run is within the level - the first computation
    /// failed and there is no last view to keep.
    /// </summary>
    protected void Initialise(LinkParseResult link, string? appliedQuery)
    {
        ArgumentNullException.ThrowIfNull(link);
        OpenFrom(link, appliedQuery, speed: 1);
        Refresh();
        if (_computedKey is null && IsWithinWorkLevel)
        {
            throw new InvalidOperationException($"The first {_labCode} computation failed.", LastError);
        }
    }

    /// <summary>The typed parameters of <paramref name="values"/>.</summary>
    protected abstract TParameters ParametersFrom(ParameterValues values);

    /// <summary>
    /// The playback's maximum for <paramref name="parameters"/>: the size progress runs over,
    /// equal to <see cref="LabDefinition.ProgressMaxOf"/> while the values have progress, else the
    /// run's work-item count (spec Q-032, rules 7 and 7a). A pure function of the parameters.
    /// </summary>
    protected abstract int SizeOf(TParameters parameters);

    /// <summary>
    /// The progress a values change from <paramref name="from"/> to <paramref name="to"/> lands on
    /// (spec Q-032, rule 8; DEC-266): <paramref name="progress"/> is the playback's progress before
    /// the change, null when <paramref name="from"/> had no progress. Called on every values
    /// change, with or without progress on either side; the return is clamped to the new size and
    /// ignored when <paramref name="to"/> has no progress. By default the progress is kept, and
    /// entering progress lands on 0; a lab overrides it only to restore progress the learner built
    /// in this session.
    /// </summary>
    protected virtual int ProgressAfterChange(ParameterValues from, ParameterValues to, int? progress) => progress ?? 0;

    /// <summary>
    /// The link a session opens from, given the parsed <paramref name="link"/>: called first when
    /// opening (<c>Open</c>, <c>FromLink</c> and <see cref="Reopen"/>), before the size, the notices
    /// and the first retarget (spec Q-035, *The per-lab contract*). By default the link as parsed; a
    /// lab overrides it to open a state its page cannot show yet as one it can.
    /// </summary>
    protected virtual LinkParseResult AdjustLink(LinkParseResult link) => link;

    /// <summary>
    /// The values a change applies, given the valid <paramref name="values"/> it asks for: called
    /// first in every values change - a parameter (after its range check), a typed value, a preset,
    /// a Try this and reset - before the size and <see cref="TransitionBetween"/> (spec Q-038,
    /// *The per-lab contract*). By default the values as asked; a lab overrides it to snap a value
    /// onto the stops it shows, returning valid values and idempotent. Opening goes through
    /// <see cref="AdjustLink"/> instead.
    /// </summary>
    protected virtual ParameterValues Normalise(ParameterValues values) => values;

    /// <summary>The notices of <paramref name="link"/>, version first (ENG-42).</summary>
    protected abstract IEnumerable<LabNotice> LinkNotices(LinkParseResult link);

    /// <summary>The result of <paramref name="snapshot"/> computed for <paramref name="parameters"/>.</summary>
    protected abstract TResult ResultOf(TSnapshot snapshot, TParameters parameters);

    /// <summary>The transition a change from <paramref name="from"/> to <paramref name="to"/> asks for.</summary>
    protected abstract Transition TransitionBetween(ParameterValues from, ParameterValues to);

    /// <summary>The message refusing a value of <paramref name="parameter"/> with <paramref name="check"/>.</summary>
    protected abstract string MessageFor(ParameterDefinition parameter, ParameterCheck check);

    /// <summary>The symbol of <paramref name="parameter"/> as <see cref="MessageFor"/> writes it ("σ", "n").</summary>
    protected abstract string Symbol(ParameterDefinition parameter);

    /// <summary>
    /// The control spec <see cref="ApplyTypedValue"/> reads <paramref name="parameter"/>'s typed
    /// text and names its bounds through (spec Q-044); null by default, the stored units. A lab
    /// with a scaled control returns the spec its sliders render from for every non-choice
    /// parameter.
    /// </summary>
    protected virtual ControlSpec? ControlSpecOf(ParameterDefinition parameter) => null;

    /// <summary>
    /// The out-of-range message of <paramref name="parameter"/> (spec Q-044, rule 5): the
    /// whole-number message for an integer, else the range message in the display units of
    /// <see cref="ControlSpecOf"/>, or <see cref="LabText.RangeMessage"/> without one. A lab's
    /// <see cref="MessageFor"/> returns it for a scaled parameter.
    /// </summary>
    protected string OutOfRangeMessage(ParameterDefinition parameter)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        var symbol = Symbol(parameter);
        if (parameter.Kind == ParameterKind.Integer)
        {
            return Text.Lab.WholeNumberMessage(symbol, parameter.Min, parameter.Max);
        }

        return ControlSpecOf(parameter)?.RangeMessage(Text.Lab, symbol, parameter.Min, parameter.Max)
            ?? Text.Lab.RangeMessage(symbol, parameter.Min, parameter.Max);
    }

    /// <summary>True when a drag of <paramref name="parameter"/> is a continuous move; by default a Model-class parameter.</summary>
    protected virtual bool IsContinuous(ParameterDefinition parameter) => parameter.Class == ParameterClass.Model;

    /// <summary>A continuous move of <paramref name="id"/> starts; called before the values change (rule 3a).</summary>
    protected virtual void OnMoveStarting(string id)
    {
    }

    /// <summary>A held drag of <paramref name="id"/> starts; called before the values change (rule 3a).</summary>
    protected virtual void OnHeldDragStarting(string id)
    {
    }

    /// <summary>True when the release of a continuous move is <see cref="FillChange.AfterMove"/>; false by default.</summary>
    protected virtual bool ReleasesIntoAfterMove() => false;

    /// <summary>A drag or held key was released, after the release change is set (rule 3b); runs on every release.</summary>
    protected virtual void OnMoveEnded()
    {
    }

    /// <summary>A change other than a drag was applied.</summary>
    protected virtual void OnDiscreteChange()
    {
    }

    /// <summary>The session opened or re-opened from a link.</summary>
    protected virtual void OnOpened()
    {
    }

    /// <summary>True when the run is retargeted at the current inputs and filled to its maximum.</summary>
    protected bool IsRunCompleteForCurrentInputs() =>
        _retargeted is { } at && at.Values.Equals(Values) && at.Seed == Seed
        && _computation.Max > 0 && _computation.Ready >= _computation.Max;

    /// <summary>Sets the pending transition to <paramref name="transition"/> directly.</summary>
    protected void RequestTransition(Transition transition) => _pendingTransition = transition;

    /// <summary>A raw query without its leading <c>?</c>; empty for null or empty.</summary>
    protected static string NormaliseQuery(string? query) =>
        string.IsNullOrEmpty(query) ? string.Empty : query[0] == '?' ? query[1..] : query;

    // Takes the complete snapshot for key unless it is already taken; false when the run is not ready that far.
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

        _complete = ResultOf(_computation.Snapshot(key.Progress), Parameters);
        _computedKey = key;
        _failedKey = null;
        LastError = null;
        return true;
    }

    // Shows the complete result; true when that changed what is shown.
    private bool ShowComplete()
    {
        if (_complete is null || ReferenceEquals(_shown, _complete))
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

        _shown = ResultOf(_computation.Provisional(key.Progress), Parameters);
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

    // Without progress, undoes a move from outside (a preview's Restart or Play, a stray bar)
    // before the key is read (spec Q-032, rule 9).
    private void RepinIfMoved()
    {
        if (!_hasProgress && (Playback.Progress != Playback.Max || Playback.State == PlaybackState.Playing))
        {
            Playback.Pin(_size);
        }
    }

    // Without progress the playback's maximum is the run's work: a mismatch is a lab defect, never
    // a computation error (spec Q-032, rule 7a).
    private void CheckWorkAgreement()
    {
        if (!_hasProgress && _computation.Max != Playback.Max)
        {
            throw new InvalidOperationException(
                $"{_labCode}: the run's maximum is {_computation.Max}, but the playback's is {Playback.Max}.");
        }
    }

    // While the values have progress, SizeOf must equal the progress bound (spec Q-032, rule 7).
    private void CheckSizeAgreement(int size, int? bound)
    {
        if (bound is { } max && size != max)
        {
            throw new InvalidOperationException(
                $"{_labCode}: the size is {size}, but the progress bound is {max}.");
        }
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

    // Ends a continuous move or a held drag (rule 3b): the release change first, then OnMoveEnded.
    private bool EndMove()
    {
        var ended = _change == FillChange.Continuous;
        if (ended && ReleasesIntoAfterMove())
        {
            _change = FillChange.AfterMove;
            _afterMoveProgress = Playback.Progress;
        }
        else
        {
            _change = FillChange.Discrete;
        }

        OnMoveEnded();
        return ended;
    }

    // A change other than a drag; it does not end a continuous move in progress, but the release is then Discrete.
    private void MarkDiscrete()
    {
        if (_change != FillChange.Continuous)
        {
            _change = FillChange.Discrete;
        }

        OnDiscreteChange();
    }

    private static bool IsComputationError(Exception exception) =>
        exception is ArgumentException or InvalidOperationException or ArithmeticException or IndexOutOfRangeException;

    // The canonical query OpenAdjusted would leave for the adjusted link, without opening it: the
    // progress clamp, and no t for values without progress (spec Q-053, B2a).
    private string CanonicalQueryOf(LinkParseResult adjusted)
    {
        if (_definition.ProgressMaxOf(adjusted.Values) is null)
        {
            return LabLink.Format(_definition, adjusted.Values, adjusted.Seed, 0);
        }

        var size = SizeOf(ParametersFrom(adjusted.Values));
        return LabLink.Format(_definition, adjusted.Values, adjusted.Seed, Math.Clamp(adjusted.Progress, 0, size));
    }

    // The lab's adjustment comes first, so the size, the notices and the first retarget all read
    // the adjusted link (spec Q-035).
    private void OpenFrom(LinkParseResult link, string? appliedQuery, double speed) =>
        OpenAdjusted(AdjustLink(link), appliedQuery, speed);

    private void OpenAdjusted(LinkParseResult link, string? appliedQuery, double speed)
    {
        // The size is checked before any state changes (spec Q-032, rule 7).
        var parameters = ParametersFrom(link.Values);
        var size = SizeOf(parameters);
        var bound = _definition.ProgressMaxOf(link.Values);
        CheckSizeAgreement(size, bound);

        Values = link.Values;
        Parameters = parameters;
        Seed = link.Seed;
        _size = size;
        _hasProgress = bound is not null;
        Playback = new Playback(size) { Speed = speed };

        if (!_hasProgress)
        {
            // No progress: pinned at the end; the link's t was already dropped (spec Q-032, rule 8).
            Playback.Pin(size);
        }
        else
        {
            // A link's progress above the size is clamped silently and shows Completed (product-owner).
            var progress = Math.Clamp(link.Progress, 0, size);
            if (progress == size)
            {
                Playback.RunToEnd();
            }
            else
            {
                Playback.Seek(progress);
            }
        }

        _notices.Clear();
        _notices.AddRange(LinkNotices(link));
        LastAppliedQuery = appliedQuery;
        _failedKey = null;
        _pendingTransition = Transition.None;
        _change = FillChange.Discrete;
        OpenCount++;
        OnOpened();
    }

    private LabChange ApplyValues(ParameterValues next)
    {
        // The lab's normalisation comes first, so the size, the transition and the values all
        // read the normalised values (spec Q-038).
        next = Normalise(next);

        // The size is checked before any state changes (spec Q-032, rule 7).
        var parameters = ParametersFrom(next);
        var size = SizeOf(parameters);
        var bound = _definition.ProgressMaxOf(next);
        CheckSizeAgreement(size, bound);

        var from = Values;
        var transition = TransitionBetween(from, next);
        int? progress = _hasProgress ? Playback.Progress : null;
        Values = next;
        Parameters = parameters;
        _size = size;
        _hasProgress = bound is not null;

        // Into, out of and between states with or without progress (spec Q-032, rule 8).
        var after = ProgressAfterChange(from, next, progress);
        if (!_hasProgress)
        {
            Playback.Pin(size);
        }
        else
        {
            var landed = Math.Clamp(after, 0, size);
            if (progress is { } before && landed == Math.Min(before, size))
            {
                // Today's path: a failed playback stays failed.
                if (Playback.Max != size)
                {
                    Playback.ClampTo(size);
                }
            }
            else
            {
                Playback.ClampTo(size);
                Playback.Seek(landed);
            }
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

    private static bool KeyEquals(
        (ParameterValues Values, Seed Seed, int Progress) left,
        (ParameterValues Values, Seed Seed, int Progress) right) =>
        left.Values.Equals(right.Values) && left.Seed == right.Seed && left.Progress == right.Progress;

    private static bool ProvisionalKeyEquals(
        (ParameterValues Values, Seed Seed, int Progress, int Ready) left,
        (ParameterValues Values, Seed Seed, int Progress, int Ready) right) =>
        left.Values.Equals(right.Values) && left.Seed == right.Seed && left.Progress == right.Progress
        && left.Ready == right.Ready;
}
