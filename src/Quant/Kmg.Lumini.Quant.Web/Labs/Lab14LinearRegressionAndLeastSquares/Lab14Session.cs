using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One LAB14 session (spec Q-066, *The per-lab contract* and the behaviour rules), on
/// <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}"/> (spec Q-019), as
/// <see cref="Lab09Session"/>: the parameter values, the seed, the <see cref="Labs.Playback"/> over
/// the points (1x = 2.5 points per second) and one <see cref="ILab14Computation"/> that fills in
/// slices. Beyond LAB09's it drags the canvas handles (<see cref="ApplyStageDrag"/>), fits the
/// trial line to the least-squares line (<see cref="FitOls"/>) and keeps the clamp note. LAB14 has
/// no product limit. Plain C#: no JS interop, no clock, no random source.
/// </summary>
/// <remarks>
/// <para><b>Fill</b> (Q-065 R2): a point costs one item. A model, trial or extra change keeps the
/// run's ready prefix, so a drag over a complete run fills nothing and every frame is final; every
/// release is <see cref="FillChange.AfterMove"/>. A seed or n change fills; an n drag holds.</para>
/// <para><b>Continuous</b>: a drag of a data slider (b0, b1, s, h), of the trial line (c0, c1) or
/// of the extra point (x_o, y_o) is a continuous move - the base counts only Model-class ones -
/// and n's is a held drag. Any continuous move holds the drag-start <see cref="Lab14Axes"/> in
/// <see cref="HeldAxes"/> (rule 2); the release clears them and, when the axes moved, asks for a
/// morph. Opening clears them.</para>
/// <para><b>Transitions</b>: the seed (in the base's <c>ApplySeed</c>) cross-fades; a model value,
/// the extra point and a trial line change by a slider morph; n grows; the squares and the reverse
/// views cross-fade. A drag asks for <see cref="Transition.None"/>.</para>
/// <para><b>The clamp note</b> (rule 5): after a <see cref="FitOls"/> that clamped, until any
/// change that moves a line - c0, c1, any Model or Size value, the seed, the progress, a preset,
/// Try this, Reset, Reopen, Open; only the squares and the reverse views leave it.</para>
/// </remarks>
public sealed class Lab14Session : LabSession<Lab14Parameters, Lab14Snapshot, Lab14Result, ILab14Computation>
{
    /// <summary>Playback at 1x adds 2.5 points per second (Q-065 R2).</summary>
    public const double PointsPerSecond = 2.5;

    /// <summary>The lab's path relative to the site's base URI.</summary>
    public const string RelativePath = "labs/" + Lab14.Slug;

    // The caps at the largest n, so any fill completes in one frame (as LAB09's).

    /// <summary>The most points a provisional frame fills: 1 000, the largest n. <see cref="FillPolicy"/> rejects a zero cap.</summary>
    public const int PreviewItemsPerFrame = 1_000;

    /// <summary>The most points a held frame, or a frame filling on towards n, fills: 1 000, the largest n.</summary>
    public const int HoldItemsPerFrame = 1_000;

    /// <summary>The most points a frame fills after a move (<see cref="FillChange.AfterMove"/>), equal to the hold cap.</summary>
    public const int RefillItemsPerFrame = HoldItemsPerFrame;

    private static readonly LabDefinition Definition = Lab14.Definition;

    // The state a clamped Fit OLS left the note for: the values but the two views, the seed, the
    // progress and the opening; null without a note.
    private ClampKey? _clamp;

    // True from a stage drag's first applied move to its final.
    private bool _stageDragMoved;

    private Lab14Session(LinkParseResult link, string? appliedQuery, ILab14Computation computation, int workWarningLevel, QuantText text)
        : base(Definition, computation, workWarningLevel, RelativePath, "LAB14", text)
    {
        Initialise(link, appliedQuery);
    }

    /// <summary>The theory of the current parameters, with no run (<see cref="Lab14Theory.For"/>): the true line and the theory readouts while <c>HasResult</c> is false.</summary>
    public Lab14Theory Theory => Lab14Theory.For(Parameters);

    /// <summary>
    /// The axes held at the start of a continuous move (rule 2), which the stage frame builds the
    /// chart model with; null otherwise. Set when such a move starts, cleared by its release and
    /// by opening; an n drag sets nothing.
    /// </summary>
    public Lab14Axes? HeldAxes { get; private set; }

    /// <summary>True when <c>Shown</c> is provisional: its values are taken at fewer points than its progress.</summary>
    public bool IsProvisional => Shown?.Snapshot.IsProvisional ?? false;

    /// <summary>The points <c>Shown</c>'s values are taken at; 0 with no result.</summary>
    public int Prefix => Shown?.Snapshot.Prefix ?? 0;

    /// <summary>The total work n, in points.</summary>
    public override long WorkTotal => Parameters.Points;

    /// <summary>The work-warning line, "n = 1 000 points", while <c>ShowsWorkWarning</c>; null otherwise.</summary>
    public string? WorkWarning =>
        ShowsWorkWarning ? Text.Lab14.WorkWarning(Parameters.Points) : null;

    /// <summary>
    /// True when Fit OLS is enabled: there is a result and the shown fit's intercept and slope are
    /// defined (Q-065 R5).
    /// </summary>
    public bool CanFitOls => Shown?.Snapshot.Fit is { } fit && fit.Intercept.IsDefined && fit.Slope.IsDefined;

    /// <summary>
    /// Why Fit OLS is unavailable: the shown fit's undefined reason ("Needs at least 2 points." or
    /// "No spread in x."); null while it is enabled and with no result (DEC-54).
    /// </summary>
    public string? FitOlsHint =>
        Shown?.Snapshot.Fit is { } fit && !CanFitOls
            ? Text.Lab14.ForUndefined((fit.Slope.Reason ?? fit.Intercept.Reason)!, Lab14NoSpread.X)
            : null;

    /// <summary>True while the clamp note shows: after a clamped <see cref="FitOls"/>, until a change that moves a line (rule 5).</summary>
    public bool ShowsClampNote
    {
        get
        {
            if (_clamp is { } key && !key.Equals(ClampKeyNow()))
            {
                _clamp = null;
            }

            return _clamp is not null;
        }
    }

    /// <summary>The clamp note while <see cref="ShowsClampNote"/>; null otherwise.</summary>
    public string? ClampNote => ShowsClampNote ? Text.Lab14.FitOlsClampNote : null;

    /// <inheritdoc/>
    protected override double UnitsPerSecond => PointsPerSecond;

    /// <summary>A progress unit is one point: one item (Q-065 R2).</summary>
    protected override int ItemsPerUnit => 1;

    /// <summary>
    /// Opens a session from a raw query string over <paramref name="computation"/> (default: a new
    /// <see cref="Lab14RunComputation"/>), with <paramref name="workWarningLevel"/> (default
    /// <see cref="Lab14.WorkWarningLevel"/>; a test injects a lower one to reach the above-level state).
    /// </summary>
    public static Lab14Session Open(QuantText text, string? query, ILab14Computation? computation = null, int workWarningLevel = Lab14.WorkWarningLevel) =>
        new(LabLink.Parse(Definition, query), NormaliseQuery(query), computation ?? new Lab14RunComputation(), workWarningLevel, text);

    /// <summary>Opens a session from a parsed link, as <see cref="Open"/>.</summary>
    public static Lab14Session FromLink(QuantText text, LinkParseResult link, ILab14Computation? computation = null, int workWarningLevel = Lab14.WorkWarningLevel)
    {
        ArgumentNullException.ThrowIfNull(link);
        return new Lab14Session(link, null, computation ?? new Lab14RunComputation(), workWarningLevel, text);
    }

    /// <summary>
    /// A drag of canvas handle <paramref name="target"/> (spec Q-066, *Two-value drag*): LineLeft
    /// and LineRight send the handle's new y in <paramref name="a"/>, which with the other handle's
    /// y from the current c0, c1 gives the line (<see cref="Lab14ChartModel.LineThroughHandles"/>);
    /// the dragged y is quantised to the trial intercept slider's step and clamped so c0 and c1
    /// stay in their ranges, so the other handle never moves (rule 3). MapPoint sends (c0, c1) and
    /// Extra (x_o, y_o), each quantised to its slider's step and clamped to its range. A move is
    /// one continuous change (<see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}.ApplyParameters"/>
    /// with <c>drag: true</c>). <paramref name="final"/> applies no value: after a move it ends it
    /// (<see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}.DragEnd"/>), after none
    /// (a click) it changes nothing. True when a value was applied or a move ended; Extra with the
    /// extra point off answers false.
    /// </summary>
    public bool ApplyStageDrag(Lab14DragTarget target, double a, double b, bool final)
    {
        if (target == Lab14DragTarget.Extra && !Parameters.HasExtra)
        {
            return false;
        }

        if (final)
        {
            if (!_stageDragMoved)
            {
                return false;
            }

            _stageDragMoved = false;
            DragEnd();
            return true;
        }

        if (!double.IsFinite(a) || !double.IsFinite(b))
        {
            return false;
        }

        var (firstId, first, secondId, second) = target switch
        {
            Lab14DragTarget.LineLeft or Lab14DragTarget.LineRight => TrialFromHandle(target, a),
            Lab14DragTarget.MapPoint => (
                Lab14.TrialInterceptId, Snap(Lab14.TrialInterceptId, a),
                Lab14.TrialSlopeId, Snap(Lab14.TrialSlopeId, b)),
            Lab14DragTarget.Extra => (
                Lab14.ExtraXId, Snap(Lab14.ExtraXId, a),
                Lab14.ExtraYId, Snap(Lab14.ExtraYId, b)),
            _ => throw new ArgumentOutOfRangeException(nameof(target), target, "Unknown LAB14 drag target."),
        };

        if (!ApplyParameters(firstId, first, secondId, second, drag: true).Applied)
        {
            return false;
        }

        _stageDragMoved = true;
        return true;
    }

    /// <summary>
    /// "Fit OLS" (Q-065 R5): sets c0 and c1 to the shown fit's intercept and slope - the frame on
    /// screen during playback, with no pause - at full precision, each clamped to its slider's
    /// range, as one change that is not a drag. True when it clamped, which shows the clamp note;
    /// with no result or an undefined fit it changes nothing and answers false.
    /// </summary>
    public bool FitOls()
    {
        if (!CanFitOls)
        {
            return false;
        }

        var fit = Shown!.Snapshot.Fit;
        var intercept = Definition.Parameter(Lab14.TrialInterceptId);
        var slope = Definition.Parameter(Lab14.TrialSlopeId);
        var c0 = Math.Clamp(fit.Intercept.Value, intercept.Min, intercept.Max);
        var c1 = Math.Clamp(fit.Slope.Value, slope.Min, slope.Max);
        var clamped = c0 != fit.Intercept.Value || c1 != fit.Slope.Value;
        if (!ApplyParameters(Lab14.TrialInterceptId, c0, Lab14.TrialSlopeId, c1).Applied)
        {
            return false;
        }

        _clamp = clamped ? ClampKeyNow() : null;
        return clamped;
    }

    /// <inheritdoc/>
    protected override Lab14Parameters ParametersFrom(ParameterValues values) => Lab14Parameters.From(values);

    /// <summary>The playback runs over the points, n.</summary>
    protected override int SizeOf(Lab14Parameters parameters) => parameters.Points;

    /// <inheritdoc/>
    protected override IEnumerable<LabNotice> LinkNotices(LinkParseResult link) => Lab14LinkNotices.For(link, Text.Lab, Text.Lab14);

    /// <inheritdoc/>
    protected override Lab14Result ResultOf(Lab14Snapshot snapshot, Lab14Parameters parameters) => new(snapshot, parameters);

    /// <summary>
    /// A drag is continuous for every slider but n: the data sliders, c0, c1, x_o and y_o (the base
    /// counts Model-class ones only, which leaves out the trial line); n's is a held drag.
    /// </summary>
    protected override bool IsContinuous(ParameterDefinition parameter) => parameter.Kind == ParameterKind.Real;

    /// <summary>Any continuous move holds the drag-start axes (rule 2, Q-019 rule 3a: before the values change), and clears the clamp note.</summary>
    protected override void OnMoveStarting(string id)
    {
        HeldAxes = Lab14ChartModel.AxesFor(Parameters);
        _clamp = null;
    }

    /// <summary>An n drag clears the clamp note.</summary>
    protected override void OnHeldDragStarting(string id) => _clamp = null;

    /// <summary>A move never refills (R2): its release is always AfterMove, with the refill cap.</summary>
    protected override bool ReleasesIntoAfterMove() => true;

    /// <summary>
    /// Every release clears the held axes and, when the axes moved, asks for a morph to the new
    /// ones (rule 2).
    /// </summary>
    protected override void OnMoveEnded()
    {
        _stageDragMoved = false;
        if (HeldAxes is { } held)
        {
            HeldAxes = null;
            if (held != Lab14ChartModel.AxesFor(Parameters))
            {
                RequestTransition(Transition.Morph);
            }
        }
    }

    /// <summary>A discrete change that moved a line clears the clamp note; the two views leave it.</summary>
    protected override void OnDiscreteChange()
    {
        if (_clamp is { } key && !key.Equals(ClampKeyNow()))
        {
            _clamp = null;
        }
    }

    /// <summary>Opening clears the held axes, the clamp note and a stage drag: no move state outlives a re-open.</summary>
    protected override void OnOpened()
    {
        HeldAxes = null;
        _clamp = null;
        _stageDragMoved = false;
    }

    // A model value, the extra point and a trial line change morph; n grows; the two views
    // cross-fade, and win over the rest.
    /// <inheritdoc/>
    protected override Transition TransitionBetween(ParameterValues from, ParameterValues to)
    {
        bool crossFade = false, morph = false, grow = false;
        foreach (var parameter in Definition.Parameters)
        {
            var id = parameter.Id;
            if (from[id].Equals(to[id]) || !Definition.Applies(id, to))
            {
                continue;
            }

            if (id is Lab14.SquaresId or Lab14.ReverseId)
            {
                crossFade = true;
            }
            else if (id == Lab14.PointsId)
            {
                grow = true;
            }
            else
            {
                morph = true;
            }
        }

        return crossFade ? Transition.CrossFade
            : morph ? Transition.Morph
            : grow ? Transition.Grow
            : Transition.None;
    }

    /// <summary>
    /// The message refusing a value: <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}.OutOfRangeMessage"/>,
    /// the whole-number message for n and the range message for the rest. LAB14 has no constraint
    /// and no product limit, and its choices are checkboxes, so
    /// <see cref="ParameterCheck.ConstraintViolated"/> and <see cref="ParameterCheck.NotAChoice"/> throw.
    /// </summary>
    protected override string MessageFor(ParameterDefinition parameter, ParameterCheck check)
    {
        if (check is ParameterCheck.ConstraintViolated or ParameterCheck.NotAChoice)
        {
            throw new ArgumentOutOfRangeException(
                nameof(check), check, $"Parameter '{parameter.Id}' cannot be refused with {check}.");
        }

        return OutOfRangeMessage(parameter);
    }

    /// <inheritdoc/>
    protected override string Symbol(ParameterDefinition parameter) => Text.Lab14.ParameterSymbol(parameter.Id);

    /// <summary>The spec every non-choice control renders from (<see cref="Lab14Controls.Spec"/>).</summary>
    protected override ControlSpec? ControlSpecOf(ParameterDefinition parameter) =>
        parameter.Kind == ParameterKind.Choice ? null : Lab14Controls.Spec(parameter.Id);

    // The trial line from a handle's new y: quantised to c0's step in handle space, clamped so that
    // with the other handle's current y both c0 and c1 stay in their ranges.
    private (string, double, string, double) TrialFromHandle(Lab14DragTarget target, double y)
    {
        var left = target == Lab14DragTarget.LineLeft;
        var c0 = Values[Lab14.TrialInterceptId];
        var c1 = Values[Lab14.TrialSlopeId];
        var other = c0 + (c1 * (left ? Lab14ChartModel.RightHandleX : Lab14ChartModel.LeftHandleX));
        var intercept = Definition.Parameter(Lab14.TrialInterceptId);
        var slope = Definition.Parameter(Lab14.TrialSlopeId);
        var spread = Lab14ChartModel.RightHandleX - Lab14ChartModel.LeftHandleX;

        // c0 = (y + other) / 2 in [c0 min, c0 max]; c1 = +-(other - y) / spread in [c1 min, c1 max].
        var low = Math.Max((2 * intercept.Min) - other, left ? other - (spread * slope.Max) : other + (spread * slope.Min));
        var high = Math.Min((2 * intercept.Max) - other, left ? other - (spread * slope.Min) : other + (spread * slope.Max));
        var dragged = Math.Clamp(Quantise(Lab14.TrialInterceptId, y), low, high);
        var (newC0, newC1) = left
            ? Lab14ChartModel.LineThroughHandles(dragged, other)
            : Lab14ChartModel.LineThroughHandles(other, dragged);

        // Rounding at a range's end must not refuse the move.
        return (
            Lab14.TrialInterceptId, Math.Clamp(newC0, intercept.Min, intercept.Max),
            Lab14.TrialSlopeId, Math.Clamp(newC1, slope.Min, slope.Max));
    }

    // A value on its slider's step grid, clamped to the slider's range.
    private static double Snap(string id, double value)
    {
        var parameter = Definition.Parameter(id);
        return Math.Clamp(Quantise(id, value), parameter.Min, parameter.Max);
    }

    // The nearest multiple of the slider's step, rounded to its decimals so the grid is exact.
    private static double Quantise(string id, double value)
    {
        var spec = Lab14Controls.Spec(id);
        return Math.Round(Math.Round(value / spec.Step, MidpointRounding.AwayFromZero) * spec.Step, spec.Decimals);
    }

    private ClampKey ClampKeyNow()
    {
        var values = Values.With(Lab14.SquaresId, Lab14.Off).With(Lab14.ReverseId, Lab14.Off);
        return new ClampKey(values, Seed, Playback.Progress, OpenCount);
    }

    // What the clamp note was shown for: the values with both views off, the seed, the progress
    // and the opening.
    private readonly record struct ClampKey(ParameterValues Values, Seed Seed, int Progress, int Opening);
}
