using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One number of LAB04's readouts (spec Q-017, rule 5; DEC-78, DEC-89): each empirical value next
/// to its theory, and the coverage's two counts for its second line "{covered} / {completed} cover μ".
/// </summary>
public enum Lab04Readout
{
    /// <summary>Replicates computed so far, r (shown as r / R).</summary>
    Replicates,

    /// <summary>The share of the completed intervals that cover μ.</summary>
    Coverage,

    /// <summary>The number of completed intervals that cover μ (the coverage's second line).</summary>
    Covered,

    /// <summary>The number of completed intervals (the coverage's second line).</summary>
    Completed,

    /// <summary>The theoretical coverage: 1 − α under Student t, 2·F_t,n−1(z₁₋α/₂) − 1 under naive z.</summary>
    TheoreticalCoverage,

    /// <summary>The mean length of the completed intervals.</summary>
    MeanWidth,

    /// <summary>The expected length of one interval, E[width].</summary>
    ExpectedWidth,

    /// <summary>The mean of s²ₙ₋₁ over the replicates.</summary>
    MeanUnbiasedVariance,

    /// <summary>The true variance σ², the expectation of s²ₙ₋₁.</summary>
    Variance,

    /// <summary>The mean of s²ₙ over the replicates.</summary>
    MeanBiasedVariance,

    /// <summary>The expectation of s²ₙ, (n − 1)σ²/n.</summary>
    ExpectedBiasedVariance,
}

/// <summary>
/// One entry of LAB04's phone strip (DEC-89): its label and the readout it shows, with the theory
/// readout it is set against, or none.
/// </summary>
/// <param name="Label">The strip's label: "Replicates", "Coverage | theory", "Width | E[width]".</param>
/// <param name="Readout">The readout shown first.</param>
/// <param name="Theory">The theory readout after the bar; null for Replicates.</param>
public sealed record Lab04StripEntry(string Label, Lab04Readout Readout, Lab04Readout? Theory);

/// <summary>
/// LAB04's readouts rolling together (spec Q-017, rule 5; UX-12), as <see cref="Lab03ReadoutRoll"/>:
/// one <see cref="ReadoutTween"/> per <see cref="Lab04Readout"/>, each with its provisional mark
/// (DEC-45) and, while undefined, the reason its "—" shows ("Needs at least 1 replicate."). Set
/// either from the shown snapshot or, above the session's work-warning level before any
/// replicate is computed, in the DEC-54 state (<see cref="AboveLevel"/>): the empirical readouts
/// and the counts show "—" with "Too many draws to compute in advance." (the prerender) or
/// "Computing…" (live, until the first complete frame), while Replicates r / R and every theory
/// value come from <see cref="Lab04Theory.For(Lab04Parameters)"/>. Plain C#: time comes in as the
/// frame timestamp.
/// </summary>
public sealed class Lab04ReadoutRoll
{
    private static readonly Lab04Readout[] Readouts = Enum.GetValues<Lab04Readout>();

    private readonly ReadoutTween[] _tweens;
    private readonly bool[] _provisional;
    private readonly string?[] _reasons;
    private readonly Lab04Text _lab04;

    /// <summary>Readouts showing <paramref name="snapshot"/>, not rolling.</summary>
    public Lab04ReadoutRoll(Lab04Snapshot snapshot, Lab04Text lab04)
    {
        _lab04 = lab04 ?? throw new ArgumentNullException(nameof(lab04));
        ArgumentNullException.ThrowIfNull(snapshot);
        _tweens = Readouts.Select(readout => new ReadoutTween(TargetOf(readout, snapshot))).ToArray();
        _provisional = Readouts.Select(readout => IsProvisionalIn(readout, snapshot)).ToArray();
        _reasons = Readouts.Select(readout => ReasonOf(readout, snapshot, _lab04)).ToArray();
    }

    private Lab04ReadoutRoll(Lab04Parameters parameters, int progress, bool computing, LabText text, Lab04Text lab04)
    {
        _lab04 = lab04 ?? throw new ArgumentNullException(nameof(lab04));
        var theory = Lab04Theory.For(parameters);
        _tweens = Readouts
            .Select(readout => new ReadoutTween(AboveLevelTargetOf(readout, theory, progress)))
            .ToArray();
        _provisional = new bool[Readouts.Length];
        _reasons = Readouts.Select(readout => AboveLevelReasonOf(readout, computing, text)).ToArray();
    }

    /// <summary>
    /// The phone strip under 768 px (DEC-89), in order: Replicates r / R, then "Coverage | theory",
    /// then "Width | E[width]"; the variance pairs stay in the full card.
    /// </summary>
    public static IReadOnlyList<Lab04StripEntry> PhoneStrip(Lab04Text lab04) =>
    [
        new(lab04.Replicates, Lab04Readout.Replicates, null),
        new(lab04.StripCoverage, Lab04Readout.Coverage, Lab04Readout.TheoreticalCoverage),
        new(lab04.StripWidth, Lab04Readout.MeanWidth, Lab04Readout.ExpectedWidth),
    ];

    /// <summary>
    /// Readouts in the DEC-54 state for <paramref name="parameters"/> at <paramref name="progress"/>,
    /// with no run and no replicate computed, not rolling: Replicates r / R and every theory value
    /// show their values; the empirical values and the counts show "—" with "Too many draws to
    /// compute in advance.", or "Computing…" when <paramref name="computing"/> (the live island
    /// before its first complete frame), at every progress, 0 included (DEC-54, rule 3). Nothing is
    /// marked provisional.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Replicates</c>.</exception>
    public static Lab04ReadoutRoll AboveLevel(Lab04Parameters parameters, int progress, LabText text, Lab04Text lab04, bool computing = false)
    {
        CheckAboveLevel(parameters, progress);
        return new Lab04ReadoutRoll(parameters, progress, computing, text, lab04);
    }

    /// <summary>
    /// Moves every readout to <paramref name="snapshot"/>'s value at <paramref name="timestampMs"/>
    /// and sets its provisional mark and its reason in the same call, so a mark changes in the same
    /// render as its value (spec Q-009, rule 17; DEC-45): the first complete snapshot clears every mark.
    /// </summary>
    public void Set(Lab04Snapshot snapshot, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(TargetOf(readout, snapshot), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = IsProvisionalIn(readout, snapshot);
            _reasons[(int)readout] = ReasonOf(readout, snapshot, _lab04);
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
        Lab04Parameters parameters, int progress, bool computing, LabText text, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        CheckAboveLevel(parameters, progress);
        var theory = Lab04Theory.For(parameters);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(AboveLevelTargetOf(readout, theory, progress), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = false;
            _reasons[(int)readout] = AboveLevelReasonOf(readout, computing, text);
        }
    }

    /// <summary>The final value of <paramref name="readout"/>; null when undefined.</summary>
    public double? Target(Lab04Readout readout) => _tweens[(int)readout].Target;

    /// <summary>The value <paramref name="readout"/> shows at <paramref name="timestampMs"/>; null when undefined.</summary>
    public double? ValueAt(Lab04Readout readout, double timestampMs) => _tweens[(int)readout].ValueAt(timestampMs);

    /// <summary>
    /// Whether <paramref name="readout"/> is shown provisional ("≈", muted; DEC-45): set with its
    /// value; never while it is undefined, never for Replicates or a theory value.
    /// </summary>
    public bool IsProvisional(Lab04Readout readout) => _provisional[(int)readout];

    /// <summary>Why <paramref name="readout"/> shows "—", as its tooltip reads; null while it has a value.</summary>
    public string? Reason(Lab04Readout readout) => _reasons[(int)readout];

    /// <summary>
    /// What <paramref name="readout"/> shows at <paramref name="timestampMs"/>: its value, its
    /// provisional mark and its reason together, all from the same set.
    /// </summary>
    public Lab04ReadoutValue Shown(Lab04Readout readout, double timestampMs) =>
        new(ValueAt(readout, timestampMs), IsProvisional(readout), Reason(readout));

    /// <summary>Whether any readout still rolls at <paramref name="timestampMs"/>.</summary>
    public bool IsRolling(double timestampMs) => _tweens.Any(tween => tween.IsRolling(timestampMs));

    /// <summary>
    /// The value of <paramref name="readout"/> in <paramref name="snapshot"/>; null when undefined.
    /// Replicates is the progress r; the empirical values and the counts are taken at the
    /// snapshot's prefix, the counts undefined below 1 replicate (the counts line is not shown at
    /// r = 0); the theory values are the snapshot's theory.
    /// </summary>
    public static double? TargetOf(Lab04Readout readout, Lab04Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return readout switch
        {
            Lab04Readout.Replicates => snapshot.Progress,
            Lab04Readout.Covered => snapshot.Completed >= 1 ? snapshot.Covered : null,
            Lab04Readout.Completed => snapshot.Completed >= 1 ? snapshot.Completed : null,
            _ when EstimateOf(readout, snapshot) is { } estimate => estimate.IsDefined ? estimate.Value : null,
            _ => TheoryOf(readout, snapshot.Theory),
        };
    }

    /// <summary>
    /// Why <paramref name="readout"/> is undefined in <paramref name="snapshot"/>, as its tooltip
    /// reads ("Needs at least 1 replicate."); null when it has a value.
    /// </summary>
    public static string? ReasonOf(Lab04Readout readout, Lab04Snapshot snapshot, Lab04Text lab04)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return readout switch
        {
            Lab04Readout.Covered or Lab04Readout.Completed =>
                snapshot.Completed >= 1 ? null : lab04.NeedsOneReplicate,
            _ => EstimateOf(readout, snapshot)?.Reason is { } reason ? lab04.Undefined(reason) : null,
        };
    }

    /// <summary>
    /// Whether <paramref name="readout"/> is provisional in <paramref name="snapshot"/> (DEC-45): an
    /// empirical value or a count while the snapshot's values are taken at fewer replicates than
    /// its progress, and only when it is defined. Replicates and the theory values never are.
    /// </summary>
    public static bool IsProvisionalIn(Lab04Readout readout, Lab04Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return IsEmpirical(readout) && snapshot.IsProvisional && TargetOf(readout, snapshot) is not null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> can ever be shown provisional (DEC-45): the readouts
    /// reserve the width of its "≈" (UX-41). These are also the readouts that depend on the draws
    /// (DEC-54).
    /// </summary>
    public static bool CanBeProvisional(Lab04Readout readout) => IsEmpirical(readout);

    private static bool IsEmpirical(Lab04Readout readout) => readout
        is Lab04Readout.Coverage
        or Lab04Readout.Covered
        or Lab04Readout.Completed
        or Lab04Readout.MeanWidth
        or Lab04Readout.MeanUnbiasedVariance
        or Lab04Readout.MeanBiasedVariance;

    private static Estimate? EstimateOf(Lab04Readout readout, Lab04Snapshot snapshot) => readout switch
    {
        Lab04Readout.Coverage => snapshot.Coverage,
        Lab04Readout.MeanWidth => snapshot.MeanWidth,
        Lab04Readout.MeanUnbiasedVariance => snapshot.MeanUnbiasedVariance,
        Lab04Readout.MeanBiasedVariance => snapshot.MeanBiasedVariance,
        _ => null,
    };

    private static double? TheoryOf(Lab04Readout readout, Lab04Theory theory) => readout switch
    {
        Lab04Readout.TheoreticalCoverage => theory.Coverage,
        Lab04Readout.ExpectedWidth => theory.ExpectedWidth,
        Lab04Readout.Variance => theory.Variance,
        Lab04Readout.ExpectedBiasedVariance => theory.ExpectedBiasedVariance,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, null),
    };

    private static double? AboveLevelTargetOf(Lab04Readout readout, Lab04Theory theory, int progress) =>
        readout switch
        {
            Lab04Readout.Replicates => progress,
            _ when IsEmpirical(readout) => null,
            _ => TheoryOf(readout, theory),
        };

    // An empirical readout's reason above the level (DEC-54, rule 3): at every progress, 0
    // included, "Too many draws to compute in advance." or, live, "Computing…".
    private static string? AboveLevelReasonOf(Lab04Readout readout, bool computing, LabText text) =>
        !IsEmpirical(readout) ? null
        : computing ? text.Computing
        : text.AboveLevelReason;

    private static void CheckAboveLevel(Lab04Parameters parameters, int progress)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (progress < 0 || progress > parameters.Replicates)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Replicates.");
        }
    }
}

/// <summary>
/// What one LAB04 readout shows (spec Q-009, rule 17): its value - null when undefined -, whether
/// it is provisional and, while undefined, why, taken together so a mark or a reason never changes
/// in a different render from its value.
/// </summary>
/// <param name="Value">The value shown; null when undefined.</param>
/// <param name="IsProvisional">Whether it is shown provisional ("≈", muted); never for an undefined value.</param>
/// <param name="Reason">Why it shows "—"; null while it has a value.</param>
public readonly record struct Lab04ReadoutValue(double? Value, bool IsProvisional, string? Reason);
