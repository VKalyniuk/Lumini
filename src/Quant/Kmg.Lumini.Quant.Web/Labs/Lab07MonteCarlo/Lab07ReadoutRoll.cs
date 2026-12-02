using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One number of LAB07's readouts (spec Q-024, *Readouts*; DEC-158, DEC-167): each empirical value
/// next to its theory, and the two counts of the hits line ("943 / 1 200 inside").
/// </summary>
public enum Lab07Readout
{
    /// <summary>Points of the main run so far, k (shown as k / N).</summary>
    Points,

    /// <summary>The main run's points inside the quarter circle (the hits line's count; hit or miss only).</summary>
    Hits,

    /// <summary>The main run's points the hits are counted over (the hits line's total; hit or miss only).</summary>
    HitsOutOf,

    /// <summary>The main run's estimate π̂ for the selected estimator.</summary>
    Estimate,

    /// <summary>The estimate's theory, π.</summary>
    Pi,

    /// <summary>The main run's error |π̂ − π|.</summary>
    Error,

    /// <summary>The error's theory, the selected estimator's standard error √(v/k).</summary>
    StandardError,

    /// <summary>The standard deviation of the R replicates' estimates.</summary>
    Spread,

    /// <summary>The spread's theory, √(v/k).</summary>
    SpreadTheory,
}

/// <summary>
/// One entry of LAB07's phone strip (spec Q-024, *Phone strip*): its label and the readout it
/// shows, with the theory readout it is set against, or none.
/// </summary>
/// <param name="Label">The strip's label: "Points", "π̂ | π", "Spread | √(v/k)".</param>
/// <param name="Readout">The readout shown first.</param>
/// <param name="Theory">The theory readout after the bar; null for Points.</param>
public sealed record Lab07StripEntry(string Label, Lab07Readout Readout, Lab07Readout? Theory);

/// <summary>
/// LAB07's readouts rolling together (spec Q-024, rule 5; DEC-158, DEC-167), as
/// <see cref="Lab06ReadoutRoll"/>: one <see cref="ReadoutTween"/> per <see cref="Lab07Readout"/>,
/// each with its provisional mark (DEC-45) and, while undefined, the reason its "—" shows
/// (<see cref="Lab07Text.Undefined"/>). Points and every theory value are taken at the snapshot's
/// progress - the standard error from the selected estimator's
/// <see cref="Lab07Theory.StandardErrorAt"/>, never <see cref="Lab07Snapshot.StandardError"/>,
/// which is at the prefix -; the empirical values and the hits line at its prefix, so in a
/// provisional snapshot only those carry the mark (LAB02's rule, <see cref="Lab02ReadoutRoll.TargetOf"/>).
/// k and the hits come from the snapshot only, N from the parameters (R3). The hits row is there
/// under hit or miss only (<see cref="ShowsHits"/>). Set either from the shown snapshot or, above
/// the session's work-warning level before any point is computed, in the DEC-54 state
/// (<see cref="AboveLevel"/>). Plain C#: time comes in as the frame timestamp.
/// </summary>
public sealed class Lab07ReadoutRoll
{
    private static readonly Lab07Readout[] Readouts = Enum.GetValues<Lab07Readout>();

    private static IReadOnlyList<Lab07StripEntry> StripOf(Lab07Text lab07) =>
    [
        new(lab07.Points, Lab07Readout.Points, null),
        new(Lab07Text.StripEstimate, Lab07Readout.Estimate, Lab07Readout.Pi),
        new(lab07.StripSpread, Lab07Readout.Spread, Lab07Readout.SpreadTheory),
    ];

    private readonly ReadoutTween[] _tweens;
    private readonly bool[] _provisional;
    private readonly string?[] _reasons;
    private readonly Lab07Text _lab07;

    /// <summary>
    /// Readouts showing <paramref name="snapshot"/> of a run with <paramref name="parameters"/>,
    /// not rolling.
    /// </summary>
    public Lab07ReadoutRoll(Lab07Snapshot snapshot, Lab07Parameters parameters, Lab07Text lab07)
    {
        _lab07 = lab07 ?? throw new ArgumentNullException(nameof(lab07));
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        _tweens = Readouts.Select(readout => new ReadoutTween(TargetOf(readout, snapshot))).ToArray();
        _provisional = Readouts.Select(readout => IsProvisionalIn(readout, snapshot)).ToArray();
        _reasons = Readouts.Select(readout => ReasonOf(readout, snapshot, _lab07)).ToArray();
        TotalPoints = parameters.Points;
        ShowsHits = snapshot.Theory.Estimator == Lab07Estimator.HitOrMiss;
    }

    private Lab07ReadoutRoll(Lab07Parameters parameters, int progress, bool computing, LabText text, Lab07Text lab07)
    {
        _lab07 = lab07 ?? throw new ArgumentNullException(nameof(lab07));
        var theory = Lab07Theory.For(parameters);
        _tweens = Readouts.Select(readout => new ReadoutTween(AboveLevelTargetOf(readout, theory, progress))).ToArray();
        _provisional = new bool[Readouts.Length];
        _reasons = Readouts.Select(readout => AboveLevelReasonOf(readout, parameters, progress, computing, text, _lab07)).ToArray();
        TotalPoints = parameters.Points;
        ShowsHits = parameters.Estimator == Lab07Estimator.HitOrMiss;
    }

    /// <summary>
    /// The phone strip under 768 px, in order: Points k / N, then "π̂ | π", then "Spread | √(v/k)";
    /// the hits and the error stay in the full card.
    /// </summary>
    public static IReadOnlyList<Lab07StripEntry> PhoneStrip(Lab07Text lab07) => StripOf(lab07);

    /// <summary>The number of points N of the shown state, the Points readout's total.</summary>
    public int TotalPoints { get; private set; }

    /// <summary>
    /// Whether the hits row is shown: under hit or miss only; under mean value the row is absent
    /// and its space not reserved (DEC-158).
    /// </summary>
    public bool ShowsHits { get; private set; }

    /// <summary>
    /// Readouts in the DEC-54 state for <paramref name="parameters"/> at <paramref name="progress"/>,
    /// with no run and no point computed, not rolling: Points k / N and the theory values at k show
    /// their values; the empirical values and the hits counts show "—" with "Too many draws to
    /// compute in advance.", or "Computing…" when <paramref name="computing"/> (the live island
    /// before its first complete frame). A reason that holds whatever the draws - no point at
    /// k = 0, a single replicate for the spread - is shown in its place (LAB02's rule). Nothing is
    /// marked provisional.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Points</c>.</exception>
    public static Lab07ReadoutRoll AboveLevel(Lab07Parameters parameters, int progress, LabText text, Lab07Text lab07, bool computing = false)
    {
        CheckAboveLevel(parameters, progress);
        return new Lab07ReadoutRoll(parameters, progress, computing, text, lab07);
    }

    /// <summary>
    /// Moves every readout to <paramref name="snapshot"/>'s value at <paramref name="timestampMs"/>
    /// and sets its provisional mark and its reason in the same call, so a mark changes in the same
    /// render as its value (DEC-45): the first complete snapshot clears every mark.
    /// </summary>
    public void Set(
        Lab07Snapshot snapshot, Lab07Parameters parameters, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(TargetOf(readout, snapshot), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = IsProvisionalIn(readout, snapshot);
            _reasons[(int)readout] = ReasonOf(readout, snapshot, _lab07);
        }

        TotalPoints = parameters.Points;
        ShowsHits = snapshot.Theory.Estimator == Lab07Estimator.HitOrMiss;
    }

    /// <summary>
    /// Moves every readout to the DEC-54 state of <see cref="AboveLevel"/> for
    /// <paramref name="parameters"/> at <paramref name="progress"/>, at <paramref name="timestampMs"/>;
    /// every mark clears.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Points</c>.</exception>
    public void SetAboveLevel(
        Lab07Parameters parameters, int progress, bool computing, LabText text, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        CheckAboveLevel(parameters, progress);
        var theory = Lab07Theory.For(parameters);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(AboveLevelTargetOf(readout, theory, progress), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = false;
            _reasons[(int)readout] = AboveLevelReasonOf(readout, parameters, progress, computing, text, _lab07);
        }

        TotalPoints = parameters.Points;
        ShowsHits = parameters.Estimator == Lab07Estimator.HitOrMiss;
    }

    /// <summary>The final value of <paramref name="readout"/>; null when undefined.</summary>
    public double? Target(Lab07Readout readout) => _tweens[(int)readout].Target;

    /// <summary>The value <paramref name="readout"/> shows at <paramref name="timestampMs"/>; null when undefined.</summary>
    public double? ValueAt(Lab07Readout readout, double timestampMs) => _tweens[(int)readout].ValueAt(timestampMs);

    /// <summary>
    /// Whether <paramref name="readout"/> is shown provisional ("≈", muted; DEC-45): set with its
    /// value; never while it is undefined, never for Points or a theory value.
    /// </summary>
    public bool IsProvisional(Lab07Readout readout) => _provisional[(int)readout];

    /// <summary>Why <paramref name="readout"/> shows "—", as its tooltip reads; null while it has a value.</summary>
    public string? Reason(Lab07Readout readout) => _reasons[(int)readout];

    /// <summary>
    /// What <paramref name="readout"/> shows at <paramref name="timestampMs"/>: its value, its
    /// provisional mark and its reason together, all from the same set.
    /// </summary>
    public Lab07ReadoutValue Shown(Lab07Readout readout, double timestampMs) =>
        new(ValueAt(readout, timestampMs), IsProvisional(readout), Reason(readout));

    /// <summary>Whether any readout still rolls at <paramref name="timestampMs"/>.</summary>
    public bool IsRolling(double timestampMs) => _tweens.Any(tween => tween.IsRolling(timestampMs));

    /// <summary>
    /// The hits readout, one line, "943 / 1 200 inside", from the two counts' values at
    /// <paramref name="timestampMs"/>, both at the snapshot's prefix; null under mean value and
    /// while the counts are undefined (at k = 0, and above the level). It carries the hits'
    /// provisional mark.
    /// </summary>
    public string? HitsLine(double timestampMs) =>
        ShowsHits
        && ValueAt(Lab07Readout.Hits, timestampMs) is { } hits
        && ValueAt(Lab07Readout.HitsOutOf, timestampMs) is { } points
            ? _lab07.HitsLine((long)Math.Round(hits), (long)Math.Round(points))
            : null;

    /// <summary>The name of <paramref name="readout"/> (DEC-167).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is the hits line's total, which has no name of its own.</exception>
    public static string Name(Lab07Readout readout, Lab07Text lab07) => readout switch
    {
        Lab07Readout.Points => lab07.Points,
        Lab07Readout.Hits => lab07.Hits,
        Lab07Readout.Estimate => lab07.Estimate,
        Lab07Readout.Pi => Lab07Text.Pi,
        Lab07Readout.Error => lab07.Error,
        Lab07Readout.StandardError => lab07.StandardError,
        Lab07Readout.Spread => lab07.Spread,
        Lab07Readout.SpreadTheory => Lab07Text.SpreadTheory,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "A count has no name of its own."),
    };

    /// <summary>The tooltip of <paramref name="readout"/> (DEC-167).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is the hits line's total, which has no tooltip of its own.</exception>
    public static string Tooltip(Lab07Readout readout, Lab07Text lab07) => readout switch
    {
        Lab07Readout.Points => lab07.PointsTooltip,
        Lab07Readout.Hits => lab07.HitsTooltip,
        Lab07Readout.Estimate => lab07.EstimateTooltip,
        Lab07Readout.Pi => lab07.PiTooltip,
        Lab07Readout.Error => lab07.ErrorTooltip,
        Lab07Readout.StandardError => lab07.StandardErrorTooltip,
        Lab07Readout.Spread => lab07.SpreadTooltip,
        Lab07Readout.SpreadTheory => lab07.SpreadTheoryTooltip,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "A count has no tooltip of its own."),
    };

    /// <summary>
    /// <paramref name="value"/> of <paramref name="readout"/> as the card writes it: a whole number
    /// for Points and the hits counts, else 4 significant digits.
    /// </summary>
    public static string Format(Lab07Readout readout, double value) =>
        IsWhole(readout) ? NumberFormat.Integer((long)Math.Round(value)) : NumberFormat.Real(value);

    /// <summary><see cref="Format"/> as assistive technology reads it (DEC-57: never an "e").</summary>
    public static string FormatSpoken(Lab07Readout readout, double value, Lab07Text lab07) =>
        IsWhole(readout) ? NumberFormat.Integer((long)Math.Round(value)) : NumberFormat.RealSpoken(value, lab07.Powers);

    /// <summary>
    /// The value of <paramref name="readout"/> in <paramref name="snapshot"/>; null when undefined.
    /// Points and the theory values π and √(v/k) are taken at the snapshot's progress, the standard
    /// error from the selected estimator's <see cref="Lab07Theory.StandardErrorAt"/>; the estimate,
    /// the error, the spread and the hits counts are the snapshot's own, taken at its prefix (the
    /// counts undefined with the estimate, at k = 0, and whatever the estimator: the card shows
    /// them under hit or miss only).
    /// </summary>
    public static double? TargetOf(Lab07Readout readout, Lab07Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        return readout switch
        {
            Lab07Readout.Points => snapshot.Progress,
            Lab07Readout.Hits => snapshot.Estimate.IsDefined ? snapshot.Hits : null,
            Lab07Readout.HitsOutOf => snapshot.Estimate.IsDefined ? snapshot.Points : null,
            Lab07Readout.Estimate => Value(snapshot.Estimate),
            Lab07Readout.Pi => theory.Pi,
            Lab07Readout.Error => Value(snapshot.AbsoluteError),
            Lab07Readout.StandardError or Lab07Readout.SpreadTheory => Value(theory.StandardErrorAt(snapshot.Progress)),
            Lab07Readout.Spread => Value(snapshot.ReplicateStandardDeviation),
            _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, null),
        };
    }

    /// <summary>
    /// Why <paramref name="readout"/> is undefined in <paramref name="snapshot"/>, as its tooltip
    /// reads (<see cref="Lab07Text.Undefined"/>): "Needs at least 1 point." for every empirical
    /// value and the hits counts at k = 0, and for the theory's √(v/k) at progress 0; "Needs at
    /// least 2 replicates." for the spread at R = 1 (k = 0 takes precedence, as the engine reports
    /// it); null when it has a value.
    /// </summary>
    public static string? ReasonOf(Lab07Readout readout, Lab07Snapshot snapshot, Lab07Text lab07)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var estimate = readout switch
        {
            Lab07Readout.Hits or Lab07Readout.HitsOutOf or Lab07Readout.Estimate => snapshot.Estimate,
            Lab07Readout.Error => snapshot.AbsoluteError,
            Lab07Readout.Spread => snapshot.ReplicateStandardDeviation,
            Lab07Readout.StandardError or Lab07Readout.SpreadTheory => snapshot.Theory.StandardErrorAt(snapshot.Progress),
            _ => (Estimate?)null,
        };

        return estimate?.Reason is { } reason ? lab07.Undefined(reason) : null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> is provisional in <paramref name="snapshot"/> (DEC-45): an
    /// empirical value or a hits count while the snapshot's values are taken at fewer points than
    /// its progress, and only when it is defined. Points and the theory values never are.
    /// </summary>
    public static bool IsProvisionalIn(Lab07Readout readout, Lab07Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return IsEmpirical(readout) && snapshot.IsProvisional && TargetOf(readout, snapshot) is not null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> can ever be shown provisional (DEC-45): the readouts
    /// reserve the width of its "≈" (UX-41). These are also the readouts that depend on the draws
    /// (DEC-54).
    /// </summary>
    public static bool CanBeProvisional(Lab07Readout readout) => IsEmpirical(readout);

    private static bool IsEmpirical(Lab07Readout readout) => readout
        is Lab07Readout.Hits
        or Lab07Readout.HitsOutOf
        or Lab07Readout.Estimate
        or Lab07Readout.Error
        or Lab07Readout.Spread;

    private static bool IsWhole(Lab07Readout readout) =>
        readout is Lab07Readout.Points or Lab07Readout.Hits or Lab07Readout.HitsOutOf;

    private static double? AboveLevelTargetOf(Lab07Readout readout, Lab07Theory theory, int progress) => readout switch
    {
        Lab07Readout.Points => progress,
        Lab07Readout.Pi => theory.Pi,
        Lab07Readout.StandardError or Lab07Readout.SpreadTheory => Value(theory.StandardErrorAt(progress)),
        _ => null,
    };

    // A readout's reason above the level: the theory's √(v/k) only at k = 0; an empirical one a
    // reason that holds whatever the draws (no point at k = 0, then a single replicate for the
    // spread) before DEC-54's shared reason.
    private static string? AboveLevelReasonOf(Lab07Readout readout, Lab07Parameters parameters, int progress, bool computing, LabText text, Lab07Text lab07)
    {
        if (readout is Lab07Readout.StandardError or Lab07Readout.SpreadTheory)
        {
            return progress == 0 ? lab07.NeedsOnePoint : null;
        }

        if (!IsEmpirical(readout))
        {
            return null;
        }

        if (progress == 0)
        {
            return lab07.NeedsOnePoint;
        }

        if (readout is Lab07Readout.Spread && parameters.Replicates < 2)
        {
            return lab07.NeedsTwoReplicates;
        }

        return computing ? text.Computing : text.AboveLevelReason;
    }

    private static void CheckAboveLevel(Lab07Parameters parameters, int progress)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (progress < 0 || progress > parameters.Points)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Points.");
        }
    }

    private static double? Value(Estimate estimate) => estimate.IsDefined ? estimate.Value : null;
}

/// <summary>
/// What one LAB07 readout shows: its value - null when undefined -, whether it is provisional and,
/// while undefined, why, taken together so a mark or a reason never changes in a different render
/// from its value.
/// </summary>
/// <param name="Value">The value shown; null when undefined.</param>
/// <param name="IsProvisional">Whether it is shown provisional ("≈", muted); never for an undefined value.</param>
/// <param name="Reason">Why it shows "—"; null while it has a value.</param>
public readonly record struct Lab07ReadoutValue(double? Value, bool IsProvisional, string? Reason);
