using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One number of LAB03's readouts (spec Q-014, rule 5; DEC-60). The four moments are of Z in Z
/// mode and of the replicate means x̄ in raw mode, each next to its theory value.
/// </summary>
public enum Lab03Readout
{
    /// <summary>Replicates computed so far, r (shown as r / R).</summary>
    Replicates,

    /// <summary>The mean of Z, or of x̄ in raw mode.</summary>
    Mean,

    /// <summary>The theory mean: E[Z] = 0, or μ in raw mode.</summary>
    MeanTheory,

    /// <summary>The standard deviation of Z, or of x̄ in raw mode.</summary>
    StandardDeviation,

    /// <summary>The theory standard deviation: √Var[Z] = 1, or σ/√n in raw mode.</summary>
    StandardDeviationTheory,

    /// <summary>The skewness of Z (equal to that of x̄).</summary>
    Skewness,

    /// <summary>The theory skewness γ₁/√n, in both modes.</summary>
    SkewnessTheory,

    /// <summary>The excess kurtosis of Z (equal to that of x̄).</summary>
    ExcessKurtosis,

    /// <summary>The theory excess kurtosis γ₂/n, in both modes.</summary>
    ExcessKurtosisTheory,

    /// <summary>Replicates left of the first bar: a count, no theory.</summary>
    BelowRange,

    /// <summary>Replicates right of the last bar: a count, no theory.</summary>
    AboveRange,
}

/// <summary>
/// LAB03's readouts rolling together (spec Q-014, rule 5; UX-12), as <see cref="Lab02ReadoutRoll"/>:
/// one <see cref="ReadoutTween"/> per <see cref="Lab03Readout"/>, each with its provisional mark
/// (DEC-45) and, while undefined, the reason its "—" shows, from <see cref="Lab03Text.Undefined"/>.
/// Set either from the shown snapshot in a <see cref="Lab03Show"/> mode or, above
/// <see cref="Lab03.WorkWarningLevel"/> before any replicate is computed, in the DEC-54 state
/// (<see cref="AboveLevel"/>): the empirical readouts show "—" with "Too many draws to compute in
/// advance." (the prerender) or "Computing…" (live, until the first complete frame), while
/// Replicates r / R and every theory value come from <see cref="Lab03Theory.For(Lab03Parameters)"/>.
/// Plain C#: time comes in as the frame timestamp.
/// </summary>
public sealed class Lab03ReadoutRoll
{
    private static readonly Lab03Readout[] Readouts = Enum.GetValues<Lab03Readout>();

    private readonly ReadoutTween[] _tweens;
    private readonly bool[] _provisional;
    private readonly string?[] _reasons;
    private readonly Lab03Text _lab03;

    /// <summary>Readouts showing <paramref name="snapshot"/> in <paramref name="show"/> mode, not rolling.</summary>
    public Lab03ReadoutRoll(Lab03Snapshot snapshot, Lab03Show show, Lab03Text lab03)
    {
        _lab03 = lab03 ?? throw new ArgumentNullException(nameof(lab03));
        ArgumentNullException.ThrowIfNull(snapshot);
        Show = show;
        _tweens = Readouts.Select(readout => new ReadoutTween(TargetOf(readout, snapshot, show))).ToArray();
        _provisional = Readouts.Select(readout => IsProvisionalIn(readout, snapshot, show)).ToArray();
        _reasons = Readouts.Select(readout => ReasonOf(readout, snapshot, show, _lab03)).ToArray();
    }

    private Lab03ReadoutRoll(Lab03Parameters parameters, int progress, bool computing, LabText text, Lab03Text lab03)
    {
        _lab03 = lab03 ?? throw new ArgumentNullException(nameof(lab03));
        var theory = Lab03Theory.For(parameters);
        Show = parameters.Show;
        _tweens = Readouts
            .Select(readout => new ReadoutTween(AboveLevelTargetOf(readout, theory, parameters.Show, progress)))
            .ToArray();
        _provisional = new bool[Readouts.Length];
        _reasons = Readouts.Select(readout => AboveLevelReasonOf(readout, computing, text)).ToArray();
    }

    /// <summary>The mode the readouts were last set in: the moments of Z or of the raw means x̄.</summary>
    public Lab03Show Show { get; private set; }

    /// <summary>
    /// Readouts in the DEC-54 state for <paramref name="parameters"/> at <paramref name="progress"/>
    /// in <see cref="Lab03Parameters.Show"/> mode, with no run and no replicate computed, not
    /// rolling: Replicates r / R and every theory value show their values; the empirical moments
    /// and the range counts show "—" with "Too many draws to compute in advance.", or "Computing…"
    /// when <paramref name="computing"/> (the live island before its first complete frame), at
    /// every progress, 0 included (DEC-54, rule 3). Nothing is marked provisional.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Replicates</c>.</exception>
    public static Lab03ReadoutRoll AboveLevel(Lab03Parameters parameters, int progress, LabText text, Lab03Text lab03, bool computing = false)
    {
        CheckAboveLevel(parameters, progress);
        return new Lab03ReadoutRoll(parameters, progress, computing, text, lab03);
    }

    /// <summary>
    /// Moves every readout to <paramref name="snapshot"/>'s value in <paramref name="show"/> mode at
    /// <paramref name="timestampMs"/> and sets its provisional mark and its reason in the same
    /// call, so a mark changes in the same render as its value (spec Q-009, rule 17; DEC-45): the
    /// first complete snapshot clears every mark.
    /// </summary>
    public void Set(Lab03Snapshot snapshot, Lab03Show show, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Show = show;
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(TargetOf(readout, snapshot, show), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = IsProvisionalIn(readout, snapshot, show);
            _reasons[(int)readout] = ReasonOf(readout, snapshot, show, _lab03);
        }
    }

    /// <summary>
    /// Moves every readout to the DEC-54 state of <see cref="AboveLevel"/> for
    /// <paramref name="parameters"/> at <paramref name="progress"/>, at <paramref name="timestampMs"/>;
    /// every mark clears.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Replicates</c>.</exception>
    public void SetAboveLevel(
        Lab03Parameters parameters, int progress, bool computing, LabText text, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        CheckAboveLevel(parameters, progress);
        var theory = Lab03Theory.For(parameters);
        Show = parameters.Show;
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(
                AboveLevelTargetOf(readout, theory, parameters.Show, progress), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = false;
            _reasons[(int)readout] = AboveLevelReasonOf(readout, computing, text);
        }
    }

    /// <summary>The final value of <paramref name="readout"/>; null when undefined.</summary>
    public double? Target(Lab03Readout readout) => _tweens[(int)readout].Target;

    /// <summary>The value <paramref name="readout"/> shows at <paramref name="timestampMs"/>; null when undefined.</summary>
    public double? ValueAt(Lab03Readout readout, double timestampMs) => _tweens[(int)readout].ValueAt(timestampMs);

    /// <summary>
    /// Whether <paramref name="readout"/> is shown provisional ("≈", muted; DEC-45): set with its
    /// value; never while it is undefined, never for Replicates or a theory value.
    /// </summary>
    public bool IsProvisional(Lab03Readout readout) => _provisional[(int)readout];

    /// <summary>Why <paramref name="readout"/> shows "—", as its tooltip reads; null while it has a value.</summary>
    public string? Reason(Lab03Readout readout) => _reasons[(int)readout];

    /// <summary>
    /// What <paramref name="readout"/> shows at <paramref name="timestampMs"/>: its value, its
    /// provisional mark and its reason together, all from the same set.
    /// </summary>
    public Lab03ReadoutValue Shown(Lab03Readout readout, double timestampMs) =>
        new(ValueAt(readout, timestampMs), IsProvisional(readout), Reason(readout));

    /// <summary>Whether any readout still rolls at <paramref name="timestampMs"/>.</summary>
    public bool IsRolling(double timestampMs) => _tweens.Any(tween => tween.IsRolling(timestampMs));

    /// <summary>
    /// The value of <paramref name="readout"/> in <paramref name="snapshot"/> in
    /// <paramref name="show"/> mode; null when undefined. Replicates is the progress r; the
    /// moments and the range counts are taken at the snapshot's prefix; the theory values are
    /// the snapshot's theory: in Z mode 0, 1, γ₁/√n and γ₂/n, in raw mode μ, σ/√n, γ₁/√n and γ₂/n.
    /// </summary>
    public static double? TargetOf(Lab03Readout readout, Lab03Snapshot snapshot, Lab03Show show)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return readout switch
        {
            Lab03Readout.Replicates => snapshot.Progress,
            Lab03Readout.BelowRange => snapshot.Histogram.Below,
            Lab03Readout.AboveRange => snapshot.Histogram.Above,
            _ when EstimateOf(readout, snapshot, show) is { } estimate => Value(estimate),
            _ => TheoryOf(readout, snapshot.Theory, show),
        };
    }

    /// <summary>
    /// Why <paramref name="readout"/> is undefined in <paramref name="snapshot"/> in
    /// <paramref name="show"/> mode, as its tooltip reads ("Needs at least 2 replicates.",
    /// "Undefined - all replicate means are equal."); null when it has a value.
    /// </summary>
    public static string? ReasonOf(Lab03Readout readout, Lab03Snapshot snapshot, Lab03Show show, Lab03Text lab03)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return EstimateOf(readout, snapshot, show)?.Reason is { } reason ? lab03.Undefined(reason) : null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> is provisional in <paramref name="snapshot"/> (DEC-45): an
    /// empirical value - a moment or a range count - while the snapshot's values are taken at
    /// fewer replicates than its progress, and only when it is defined. Replicates and the theory
    /// values never are.
    /// </summary>
    public static bool IsProvisionalIn(Lab03Readout readout, Lab03Snapshot snapshot, Lab03Show show)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return IsEmpirical(readout) && snapshot.IsProvisional && TargetOf(readout, snapshot, show) is not null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> can ever be shown provisional (DEC-45): the readouts
    /// reserve the width of its "≈" (UX-41). These are also the readouts that depend on the draws
    /// (DEC-54).
    /// </summary>
    public static bool CanBeProvisional(Lab03Readout readout) => IsEmpirical(readout);

    private static bool IsEmpirical(Lab03Readout readout) => readout
        is Lab03Readout.Mean
        or Lab03Readout.StandardDeviation
        or Lab03Readout.Skewness
        or Lab03Readout.ExcessKurtosis
        or Lab03Readout.BelowRange
        or Lab03Readout.AboveRange;

    // The estimate behind an empirical moment: Z's in Z mode, the raw means' in raw mode (whose
    // skewness and excess kurtosis equal Z's). Null for every other readout.
    private static Estimate? EstimateOf(Lab03Readout readout, Lab03Snapshot snapshot, Lab03Show show)
    {
        var moments = show == Lab03Show.Mean ? snapshot.RawMeans : snapshot.Z;
        return readout switch
        {
            Lab03Readout.Mean => moments.Mean,
            Lab03Readout.StandardDeviation => moments.StandardDeviation,
            Lab03Readout.Skewness => moments.Skewness,
            Lab03Readout.ExcessKurtosis => moments.ExcessKurtosis,
            _ => null,
        };
    }

    private static double? TheoryOf(Lab03Readout readout, Lab03Theory theory, Lab03Show show) => readout switch
    {
        Lab03Readout.MeanTheory => show == Lab03Show.Mean ? theory.SourceMean : theory.ZMean,
        Lab03Readout.StandardDeviationTheory => show == Lab03Show.Mean ? theory.MeanStandardError : theory.ZStandardDeviation,
        Lab03Readout.SkewnessTheory => theory.ZSkewness,
        Lab03Readout.ExcessKurtosisTheory => theory.ZExcessKurtosis,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, null),
    };

    private static double? AboveLevelTargetOf(Lab03Readout readout, Lab03Theory theory, Lab03Show show, int progress) =>
        readout switch
        {
            Lab03Readout.Replicates => progress,
            _ when IsEmpirical(readout) => null,
            _ => TheoryOf(readout, theory, show),
        };

    // An empirical readout's reason above the level (DEC-54, rule 3): at every progress, 0
    // included, "Too many draws to compute in advance." or, live, "Computing…".
    private static string? AboveLevelReasonOf(Lab03Readout readout, bool computing, LabText text) =>
        !IsEmpirical(readout) ? null
        : computing ? text.Computing
        : text.AboveLevelReason;

    private static void CheckAboveLevel(Lab03Parameters parameters, int progress)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (progress < 0 || progress > parameters.Replicates)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Replicates.");
        }
    }

    private static double? Value(Estimate estimate) => estimate.IsDefined ? estimate.Value : null;
}

/// <summary>
/// What one LAB03 readout shows (spec Q-009, rule 17): its value - null when undefined -, whether
/// it is provisional and, while undefined, why, taken together so a mark or a reason never changes
/// in a different render from its value.
/// </summary>
/// <param name="Value">The value shown; null when undefined.</param>
/// <param name="IsProvisional">Whether it is shown provisional ("≈", muted); never for an undefined value.</param>
/// <param name="Reason">Why it shows "—"; null while it has a value.</param>
public readonly record struct Lab03ReadoutValue(double? Value, bool IsProvisional, string? Reason);
