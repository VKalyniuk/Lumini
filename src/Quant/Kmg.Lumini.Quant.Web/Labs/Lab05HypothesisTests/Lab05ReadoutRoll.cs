using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One number of LAB05's readouts (spec Q-020, rule 5; DEC-104, DEC-120): each empirical value next
/// to its theory, the two counts of each rate's second line ("48 / 1 000 rejected", "31 / 50
/// families") and the latest test's p-value.
/// </summary>
public enum Lab05Readout
{
    /// <summary>Replicates computed so far, r (shown as r / R).</summary>
    Replicates,

    /// <summary>The share of the completed tests that reject H₀: the false rejection rate or the empirical power.</summary>
    RejectionRate,

    /// <summary>The number of completed tests that reject H₀ (the rate's second line).</summary>
    Rejections,

    /// <summary>The number of completed tests (the rate's second line).</summary>
    Completed,

    /// <summary>The rate's theory: α when H₀ is true, else the power.</summary>
    ExpectedRejectionRate,

    /// <summary>The share of the complete families with at least one rejection.</summary>
    FamilyRate,

    /// <summary>The number of complete families with at least one rejection (the family share's second line).</summary>
    FamilyRejections,

    /// <summary>The number of complete families (the family share's second line).</summary>
    CompleteBlocks,

    /// <summary>The family share's theory, 1 − (1 − α)ᵐ or 1 − (1 − power)ᵐ.</summary>
    ExpectedFamilyRate,

    /// <summary>The p-value of the latest test, 2·Φ(−|Z|).</summary>
    LatestPValue,
}

/// <summary>
/// One entry of LAB05's phone strip (spec Q-020, *Phone strip*): its label and the readout it
/// shows, with the theory readout it is set against, or none.
/// </summary>
/// <param name="Label">The strip's label: "Replicates", "False rejections | α" or "Power | theory", "Families | theory".</param>
/// <param name="Readout">The readout shown first.</param>
/// <param name="Theory">The theory readout after the bar; null for Replicates.</param>
public sealed record Lab05StripEntry(string Label, Lab05Readout Readout, Lab05Readout? Theory);

/// <summary>
/// LAB05's readouts rolling together (spec Q-020, rule 5; DEC-104, DEC-120; UX-12), as
/// <see cref="Lab04ReadoutRoll"/>: one <see cref="ReadoutTween"/> per <see cref="Lab05Readout"/>,
/// each with its provisional mark (DEC-45) and, while undefined, the reason its "—" shows. The
/// names follow <see cref="Lab05Theory.IsNullTrue"/> ("False rejection rate" against "α" under H₀,
/// "Empirical power" against "Power" otherwise); the latest p-value's second line comes from the
/// latest test's Rejected flag, never from p &lt; α (R3), and a p-value below 10⁻⁹⁹ shows as
/// "&lt; 1e−99". Set either from the shown snapshot or, above the session's work-warning level
/// before any replicate is computed, in the DEC-54 state (<see cref="AboveLevel"/>). Plain C#:
/// time comes in as the frame timestamp.
/// </summary>
public sealed class Lab05ReadoutRoll
{
    private static readonly Lab05Readout[] Readouts = Enum.GetValues<Lab05Readout>();


    private readonly ReadoutTween[] _tweens;
    private readonly bool[] _provisional;
    private readonly string?[] _reasons;
    private readonly Lab05Text _lab05;

    /// <summary>
    /// Readouts showing <paramref name="snapshot"/>, not rolling; <paramref name="latestRejected"/>
    /// is the Rejected flag of the snapshot's latest test, <c>Test(Prefix − 1)</c>, null when there
    /// is none.
    /// </summary>
    public Lab05ReadoutRoll(Lab05Snapshot snapshot, bool? latestRejected, Lab05Text lab05)
    {
        _lab05 = lab05 ?? throw new ArgumentNullException(nameof(lab05));
        ArgumentNullException.ThrowIfNull(snapshot);
        _tweens = Readouts.Select(readout => new ReadoutTween(TargetOf(readout, snapshot))).ToArray();
        _provisional = Readouts.Select(readout => IsProvisionalIn(readout, snapshot)).ToArray();
        _reasons = Readouts.Select(readout => ReasonOf(readout, snapshot, _lab05)).ToArray();
        IsNullTrue = snapshot.Theory.IsNullTrue;
        Decision = DecisionOf(snapshot, latestRejected, _lab05);
    }

    private Lab05ReadoutRoll(Lab05Parameters parameters, int progress, bool computing, LabText text, Lab05Text lab05)
    {
        _lab05 = lab05 ?? throw new ArgumentNullException(nameof(lab05));
        var theory = Lab05Theory.For(parameters);
        _tweens = Readouts
            .Select(readout => new ReadoutTween(AboveLevelTargetOf(readout, theory, progress)))
            .ToArray();
        _provisional = new bool[Readouts.Length];
        _reasons = Readouts.Select(readout => AboveLevelReasonOf(readout, computing, text)).ToArray();
        IsNullTrue = theory.IsNullTrue;
        Decision = null;
    }

    /// <summary>
    /// The phone strip under 768 px, in order: Replicates r / R, then "False rejections | α" under
    /// H₀ or "Power | theory" off it, then "Families | theory"; the p-value and the count lines stay
    /// in the full card.
    /// </summary>
    public static IReadOnlyList<Lab05StripEntry> PhoneStrip(bool isNullTrue, Lab05Text lab05) => StripOf(isNullTrue, lab05);

    /// <summary>The phone strip for the shown state's <see cref="IsNullTrue"/>.</summary>
    public IReadOnlyList<Lab05StripEntry> Strip => PhoneStrip(IsNullTrue, _lab05);

    /// <summary>Whether the shown state has μ = μ₀ (<see cref="Lab05Theory.IsNullTrue"/>), which picks the readouts' names.</summary>
    public bool IsNullTrue { get; private set; }

    /// <summary>
    /// The latest p-value's second line, "Rejected" or "Not rejected", from the latest test's
    /// Rejected flag; null while the p-value is undefined or no flag is known (not shown at r = 0).
    /// It carries the p-value's provisional mark.
    /// </summary>
    public string? Decision { get; private set; }

    /// <summary>
    /// Readouts in the DEC-54 state for <paramref name="parameters"/> at <paramref name="progress"/>,
    /// with no run and no replicate computed, not rolling: Replicates r / R and both theory values
    /// show their values; the empirical values and the counts show "—" with "Too many draws to
    /// compute in advance.", or "Computing…" when <paramref name="computing"/>, at every progress, 0
    /// included (DEC-54, rule 3). Nothing is marked provisional and no decision is shown.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Replicates</c>.</exception>
    public static Lab05ReadoutRoll AboveLevel(Lab05Parameters parameters, int progress, LabText text, Lab05Text lab05, bool computing = false)
    {
        CheckAboveLevel(parameters, progress);
        return new Lab05ReadoutRoll(parameters, progress, computing, text, lab05);
    }

    /// <summary>
    /// Moves every readout to <paramref name="snapshot"/>'s value at <paramref name="timestampMs"/>
    /// and sets its provisional mark, its reason, the names and the decision in the same call, so a
    /// mark changes in the same render as its value (DEC-45): the first complete snapshot clears
    /// every mark.
    /// </summary>
    public void Set(Lab05Snapshot snapshot, bool? latestRejected, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(TargetOf(readout, snapshot), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = IsProvisionalIn(readout, snapshot);
            _reasons[(int)readout] = ReasonOf(readout, snapshot, _lab05);
        }

        IsNullTrue = snapshot.Theory.IsNullTrue;
        Decision = DecisionOf(snapshot, latestRejected, _lab05);
    }

    /// <summary>
    /// Moves every readout to the DEC-54 state of <see cref="AboveLevel"/> for
    /// <paramref name="parameters"/> at <paramref name="progress"/>, at <paramref name="timestampMs"/>;
    /// every mark and the decision clear.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Replicates</c>.</exception>
    public void SetAboveLevel(
        Lab05Parameters parameters, int progress, bool computing, LabText text, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        CheckAboveLevel(parameters, progress);
        var theory = Lab05Theory.For(parameters);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(AboveLevelTargetOf(readout, theory, progress), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = false;
            _reasons[(int)readout] = AboveLevelReasonOf(readout, computing, text);
        }

        IsNullTrue = theory.IsNullTrue;
        Decision = null;
    }

    /// <summary>The final value of <paramref name="readout"/>; null when undefined.</summary>
    public double? Target(Lab05Readout readout) => _tweens[(int)readout].Target;

    /// <summary>The value <paramref name="readout"/> shows at <paramref name="timestampMs"/>; null when undefined.</summary>
    public double? ValueAt(Lab05Readout readout, double timestampMs) => _tweens[(int)readout].ValueAt(timestampMs);

    /// <summary>
    /// Whether <paramref name="readout"/> is shown provisional ("≈", muted; DEC-45): set with its
    /// value; never while it is undefined, never for Replicates or a theory value.
    /// </summary>
    public bool IsProvisional(Lab05Readout readout) => _provisional[(int)readout];

    /// <summary>Why <paramref name="readout"/> shows "—", as its tooltip reads; null while it has a value.</summary>
    public string? Reason(Lab05Readout readout) => _reasons[(int)readout];

    /// <summary>
    /// What <paramref name="readout"/> shows at <paramref name="timestampMs"/>: its value, its
    /// provisional mark and its reason together, all from the same set.
    /// </summary>
    public Lab05ReadoutValue Shown(Lab05Readout readout, double timestampMs) =>
        new(ValueAt(readout, timestampMs), IsProvisional(readout), Reason(readout));

    /// <summary>Whether any readout still rolls at <paramref name="timestampMs"/>.</summary>
    public bool IsRolling(double timestampMs) => _tweens.Any(tween => tween.IsRolling(timestampMs));

    /// <summary>
    /// The name of <paramref name="readout"/> in the shown state (DEC-104): "False rejection rate" /
    /// "Empirical power", "α" / "Power", "Families with a false rejection" / "Families with at least
    /// one rejection", "1 − (1 − α)ᵐ" / "1 − (1 − power)ᵐ" by <see cref="IsNullTrue"/>;
    /// "Replicates" and "Latest p-value" always.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is a count, which has no name of its own.</exception>
    public string Name(Lab05Readout readout) => readout switch
    {
        Lab05Readout.Replicates => _lab05.Replicates,
        Lab05Readout.RejectionRate => _lab05.RejectionRateName(IsNullTrue),
        Lab05Readout.ExpectedRejectionRate => _lab05.RejectionTheoryName(IsNullTrue),
        Lab05Readout.FamilyRate => _lab05.FamilyRateName(IsNullTrue),
        Lab05Readout.ExpectedFamilyRate => _lab05.FamilyTheoryName(IsNullTrue),
        Lab05Readout.LatestPValue => _lab05.LatestPValue,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "A count has no name of its own."),
    };

    /// <summary>The tooltip of <paramref name="readout"/>, following <see cref="Name"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is a count, which has no tooltip of its own.</exception>
    public string Tooltip(Lab05Readout readout) => readout switch
    {
        Lab05Readout.Replicates => _lab05.ReplicatesTooltip,
        Lab05Readout.RejectionRate => _lab05.RejectionRateTooltip(IsNullTrue),
        Lab05Readout.ExpectedRejectionRate => _lab05.RejectionTheoryTooltip(IsNullTrue),
        Lab05Readout.FamilyRate => _lab05.FamilyRateTooltip(IsNullTrue),
        Lab05Readout.ExpectedFamilyRate => _lab05.FamilyTheoryTooltip(IsNullTrue),
        Lab05Readout.LatestPValue => _lab05.LatestPValueTooltip,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "A count has no tooltip of its own."),
    };

    /// <summary>
    /// <paramref name="value"/> of <paramref name="readout"/> as the card writes it: a whole number
    /// for Replicates and the counts, the p-value with its floor ("&lt; 1e−99" below 10⁻⁹⁹), else
    /// 4 significant digits.
    /// </summary>
    public static string Format(Lab05Readout readout, double value, Lab05Text lab05) => readout switch
    {
        Lab05Readout.Replicates or Lab05Readout.Rejections or Lab05Readout.Completed
            or Lab05Readout.FamilyRejections or Lab05Readout.CompleteBlocks => NumberFormat.Integer((long)Math.Round(value)),
        Lab05Readout.LatestPValue => lab05.PValue(value),
        _ => NumberFormat.Real(value),
    };

    /// <summary><see cref="Format"/> as assistive technology reads it (DEC-57: never an "e").</summary>
    public static string FormatSpoken(Lab05Readout readout, double value, Lab05Text lab05) => readout switch
    {
        Lab05Readout.Replicates or Lab05Readout.Rejections or Lab05Readout.Completed
            or Lab05Readout.FamilyRejections or Lab05Readout.CompleteBlocks => NumberFormat.Integer((long)Math.Round(value)),
        Lab05Readout.LatestPValue => lab05.PValueSpoken(value),
        _ => NumberFormat.RealSpoken(value, lab05.Powers),
    };

    /// <summary>
    /// The value of <paramref name="readout"/> in <paramref name="snapshot"/>; null when undefined.
    /// Replicates is the progress r; the empirical values and the counts are the snapshot's own,
    /// taken at its prefix (R3: the counts come from each test's Rejected flag through the
    /// snapshot); the rate's counts are undefined below 1 replicate, the family counts while no
    /// family is complete; the theory values are the snapshot's theory.
    /// </summary>
    public static double? TargetOf(Lab05Readout readout, Lab05Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return readout switch
        {
            Lab05Readout.Replicates => snapshot.Progress,
            Lab05Readout.Rejections => snapshot.Completed >= 1 ? snapshot.Rejections : null,
            Lab05Readout.Completed => snapshot.Completed >= 1 ? snapshot.Completed : null,
            Lab05Readout.FamilyRejections => snapshot.CompleteBlocks >= 1 ? snapshot.FamilyRejections : null,
            Lab05Readout.CompleteBlocks => snapshot.CompleteBlocks >= 1 ? snapshot.CompleteBlocks : null,
            _ when EstimateOf(readout, snapshot) is { } estimate => estimate.IsDefined ? estimate.Value : null,
            _ => TheoryOf(readout, snapshot.Theory),
        };
    }

    /// <summary>
    /// Why <paramref name="readout"/> is undefined in <paramref name="snapshot"/>, as its tooltip
    /// reads: "Needs at least 1 replicate." for the rate, its counts and the p-value; "Needs at
    /// least {m} replicates for one family." ("Needs at least 1 replicate for one family." at m = 1)
    /// for the family share and its counts; null when it has a value.
    /// </summary>
    public static string? ReasonOf(Lab05Readout readout, Lab05Snapshot snapshot, Lab05Text lab05)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return readout switch
        {
            Lab05Readout.Rejections or Lab05Readout.Completed =>
                snapshot.Completed >= 1 ? null : lab05.NeedsOneReplicate,
            Lab05Readout.FamilyRate or Lab05Readout.FamilyRejections or Lab05Readout.CompleteBlocks =>
                snapshot.FamilyRate.Reason is { } familyReason ? lab05.FamilyUndefined(familyReason) : null,
            _ => EstimateOf(readout, snapshot)?.Reason is { } reason ? lab05.Undefined(reason) : null,
        };
    }

    /// <summary>
    /// Whether <paramref name="readout"/> is provisional in <paramref name="snapshot"/> (DEC-45): an
    /// empirical value or a count while the snapshot's values are taken at fewer replicates than
    /// its progress, and only when it is defined. Replicates and the theory values never are.
    /// </summary>
    public static bool IsProvisionalIn(Lab05Readout readout, Lab05Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return IsEmpirical(readout) && snapshot.IsProvisional && TargetOf(readout, snapshot) is not null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> can ever be shown provisional (DEC-45): the readouts
    /// reserve the width of its "≈" (UX-41). These are also the readouts that depend on the draws
    /// (DEC-54).
    /// </summary>
    public static bool CanBeProvisional(Lab05Readout readout) => IsEmpirical(readout);

    private static bool IsEmpirical(Lab05Readout readout) => readout
        is Lab05Readout.RejectionRate
        or Lab05Readout.Rejections
        or Lab05Readout.Completed
        or Lab05Readout.FamilyRate
        or Lab05Readout.FamilyRejections
        or Lab05Readout.CompleteBlocks
        or Lab05Readout.LatestPValue;

    private static Estimate? EstimateOf(Lab05Readout readout, Lab05Snapshot snapshot) => readout switch
    {
        Lab05Readout.RejectionRate => snapshot.RejectionRate,
        Lab05Readout.FamilyRate => snapshot.FamilyRate,
        Lab05Readout.LatestPValue => snapshot.LatestPValue,
        _ => null,
    };

    private static double? TheoryOf(Lab05Readout readout, Lab05Theory theory) => readout switch
    {
        Lab05Readout.ExpectedRejectionRate => theory.ExpectedRejectionRate,
        Lab05Readout.ExpectedFamilyRate => theory.ExpectedFamilyRate,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, null),
    };

    private static string? DecisionOf(Lab05Snapshot snapshot, bool? latestRejected, Lab05Text lab05) =>
        snapshot.LatestPValue.IsDefined && latestRejected is { } rejected ? lab05.Decision(rejected) : null;

    private static double? AboveLevelTargetOf(Lab05Readout readout, Lab05Theory theory, int progress) =>
        readout switch
        {
            Lab05Readout.Replicates => progress,
            _ when IsEmpirical(readout) => null,
            _ => TheoryOf(readout, theory),
        };

    // An empirical readout's reason above the level (DEC-54, rule 3): at every progress, 0
    // included, "Too many draws to compute in advance." or, live, "Computing…".
    private static string? AboveLevelReasonOf(Lab05Readout readout, bool computing, LabText text) =>
        !IsEmpirical(readout) ? null
        : computing ? text.Computing
        : text.AboveLevelReason;

    private static IReadOnlyList<Lab05StripEntry> StripOf(bool isNullTrue, Lab05Text lab05) =>
    [
        new(lab05.Replicates, Lab05Readout.Replicates, null),
        new(lab05.StripRate(isNullTrue), Lab05Readout.RejectionRate, Lab05Readout.ExpectedRejectionRate),
        new(lab05.StripFamilies, Lab05Readout.FamilyRate, Lab05Readout.ExpectedFamilyRate),
    ];

    private static void CheckAboveLevel(Lab05Parameters parameters, int progress)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (progress < 0 || progress > parameters.Replicates)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Replicates.");
        }
    }
}

/// <summary>
/// What one LAB05 readout shows: its value - null when undefined -, whether it is provisional and,
/// while undefined, why, taken together so a mark or a reason never changes in a different render
/// from its value.
/// </summary>
/// <param name="Value">The value shown; null when undefined.</param>
/// <param name="IsProvisional">Whether it is shown provisional ("≈", muted); never for an undefined value.</param>
/// <param name="Reason">Why it shows "—"; null while it has a value.</param>
public readonly record struct Lab05ReadoutValue(double? Value, bool IsProvisional, string? Reason);
