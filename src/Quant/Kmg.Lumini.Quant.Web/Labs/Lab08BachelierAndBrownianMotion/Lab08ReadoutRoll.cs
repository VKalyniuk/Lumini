using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One number of LAB08's readouts (spec Q-029, *LAB08 copy*, Readouts; DEC-207, DEC-224): each
/// empirical value next to its theory, the time with its step, and the count of the share's second
/// line ("125 / 400 paths below 0").
/// </summary>
public enum Lab08Readout
{
    /// <summary>The time elapsed, t in years (shown as t / T).</summary>
    Time,

    /// <summary>The step k the time is taken at (the time's second line, "step k of K").</summary>
    Step,

    /// <summary>The mean of Sₜ over all M paths.</summary>
    MeanPrice,

    /// <summary>The expected price E[Sₜ] = S₀ + νt.</summary>
    ExpectedPrice,

    /// <summary>The sample variance of Sₜ over all M paths (divisor M − 1).</summary>
    VarianceOfPrices,

    /// <summary>The variance of one path's price, Var(Sₜ) = σ²t.</summary>
    PriceVariance,

    /// <summary>The mean of Wₜ over all M paths.</summary>
    MeanOfW,

    /// <summary>The expected Brownian motion E[Wₜ] = 0.</summary>
    ExpectedW,

    /// <summary>The sample variance of Wₜ over all M paths (divisor M − 1).</summary>
    VarianceOfW,

    /// <summary>The variance of the Brownian motion, Var(Wₜ) = t.</summary>
    WVariance,

    /// <summary>The share of the M paths below 0.</summary>
    ShareBelowZero,

    /// <summary>The number of paths below 0 (the share's second line, out of M).</summary>
    PathsBelowZero,

    /// <summary>The probability P(Sₜ &lt; 0) that one path is below 0.</summary>
    NegativeProbability,
}

/// <summary>
/// One entry of LAB08's phone strip (spec Q-029, *Phone strip*): its label and the readout it
/// shows, with the theory readout it is set against, or none.
/// </summary>
/// <param name="Label">The strip's label: "Time", "Mean | theory", "Below 0 | theory".</param>
/// <param name="Readout">The readout shown first.</param>
/// <param name="Theory">The theory readout after the bar; null for Time.</param>
public sealed record Lab08StripEntry(string Label, Lab08Readout Readout, Lab08Readout? Theory);

/// <summary>
/// LAB08's readouts rolling together (spec Q-029; DEC-207, DEC-224), as
/// <see cref="Lab06ReadoutRoll"/>: one <see cref="ReadoutTween"/> per <see cref="Lab08Readout"/>,
/// each with its provisional mark (DEC-45) and, while undefined, the reason its "—" shows
/// (<see cref="Lab08Text.ForUndefined"/>). The time, its step and the theory values are taken at
/// the snapshot's progress, the empirical values and the count at its prefix, so in a provisional
/// snapshot only the empirical values carry the mark (LAB02's rule). Set either from the shown
/// snapshot or, above the session's work-warning level before any step is computed, in the DEC-54
/// state (<see cref="AboveLevel"/>). Plain C#: time comes in as the frame timestamp.
/// </summary>
public sealed class Lab08ReadoutRoll
{
    private static readonly Lab08Readout[] Readouts = Enum.GetValues<Lab08Readout>();

    private static IReadOnlyList<Lab08StripEntry> StripOf(Lab08Text lab08) =>
    [
        new(lab08.Time, Lab08Readout.Time, null),
        new(lab08.StripMean, Lab08Readout.MeanPrice, Lab08Readout.ExpectedPrice),
        new(lab08.StripBelowZero, Lab08Readout.ShareBelowZero, Lab08Readout.NegativeProbability),
    ];

    private readonly ReadoutTween[] _tweens;
    private readonly bool[] _provisional;
    private readonly string?[] _reasons;
    private readonly Lab08Text _lab08;

    /// <summary>Readouts showing <paramref name="snapshot"/>, not rolling.</summary>
    public Lab08ReadoutRoll(Lab08Snapshot snapshot, Lab08Text lab08)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _lab08 = lab08 ?? throw new ArgumentNullException(nameof(lab08));
        _tweens = Readouts.Select(readout => new ReadoutTween(TargetOf(readout, snapshot))).ToArray();
        _provisional = Readouts.Select(readout => IsProvisionalIn(readout, snapshot)).ToArray();
        _reasons = Readouts.Select(readout => ReasonOf(readout, snapshot, _lab08)).ToArray();
        Horizon = snapshot.Theory.Horizon;
        TotalSteps = snapshot.Theory.Steps;
        Paths = snapshot.Paths;
    }

    private Lab08ReadoutRoll(Lab08Parameters parameters, int progress, bool computing, LabText text, Lab08Text lab08)
    {
        _lab08 = lab08 ?? throw new ArgumentNullException(nameof(lab08));
        var theory = Lab08Theory.For(parameters);
        _tweens = Readouts.Select(readout => new ReadoutTween(AboveLevelTargetOf(readout, theory, progress))).ToArray();
        _provisional = new bool[Readouts.Length];
        _reasons = Readouts.Select(readout => AboveLevelReasonOf(readout, parameters, progress, computing, text, _lab08)).ToArray();
        Horizon = parameters.Horizon;
        TotalSteps = parameters.Steps;
        Paths = parameters.Paths;
    }

    /// <summary>
    /// The phone strip under 768 px, in order: Time t / T, then "Mean | theory", then "Below 0 |
    /// theory"; the variances, the moments of W and the count line stay in the full card.
    /// </summary>
    public static IReadOnlyList<Lab08StripEntry> PhoneStrip(Lab08Text lab08) => StripOf(lab08);

    /// <summary>The horizon T of the shown state, in years, the Time readout's total.</summary>
    public double Horizon { get; private set; }

    /// <summary>The number of steps K of the shown state, the step line's total.</summary>
    public int TotalSteps { get; private set; }

    /// <summary>The number of paths M of the shown state, the share's second line's total.</summary>
    public int Paths { get; private set; }

    /// <summary>
    /// Readouts in the DEC-54 state for <paramref name="parameters"/> at <paramref name="progress"/>,
    /// with no run and no step computed, not rolling: the time, its step and every theory value at
    /// k show their values; the empirical values and the count show "—" with "Too many draws to
    /// compute in advance.", or "Computing…" when <paramref name="computing"/> (the live island
    /// before its first complete frame). A reason that holds whatever the draws - no step at
    /// k = 0, a single path for the variances - is shown in its place (LAB02's rule). Nothing is
    /// marked provisional.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Steps</c>.</exception>
    public static Lab08ReadoutRoll AboveLevel(Lab08Parameters parameters, int progress, LabText text, Lab08Text lab08, bool computing = false)
    {
        CheckAboveLevel(parameters, progress);
        return new Lab08ReadoutRoll(parameters, progress, computing, text, lab08);
    }

    /// <summary>
    /// Moves every readout to <paramref name="snapshot"/>'s value at <paramref name="timestampMs"/>
    /// and sets its provisional mark and its reason in the same call, so a mark changes in the same
    /// render as its value (DEC-45): the first complete snapshot clears every mark.
    /// </summary>
    public void Set(Lab08Snapshot snapshot, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(TargetOf(readout, snapshot), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = IsProvisionalIn(readout, snapshot);
            _reasons[(int)readout] = ReasonOf(readout, snapshot, _lab08);
        }

        Horizon = snapshot.Theory.Horizon;
        TotalSteps = snapshot.Theory.Steps;
        Paths = snapshot.Paths;
    }

    /// <summary>
    /// Moves every readout to the DEC-54 state of <see cref="AboveLevel"/> for
    /// <paramref name="parameters"/> at <paramref name="progress"/>, at <paramref name="timestampMs"/>;
    /// every mark clears.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Steps</c>.</exception>
    public void SetAboveLevel(
        Lab08Parameters parameters, int progress, bool computing, LabText text, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        CheckAboveLevel(parameters, progress);
        var theory = Lab08Theory.For(parameters);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(AboveLevelTargetOf(readout, theory, progress), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = false;
            _reasons[(int)readout] = AboveLevelReasonOf(readout, parameters, progress, computing, text, _lab08);
        }

        Horizon = parameters.Horizon;
        TotalSteps = parameters.Steps;
        Paths = parameters.Paths;
    }

    /// <summary>The final value of <paramref name="readout"/>; null when undefined.</summary>
    public double? Target(Lab08Readout readout) => _tweens[(int)readout].Target;

    /// <summary>The value <paramref name="readout"/> shows at <paramref name="timestampMs"/>; null when undefined.</summary>
    public double? ValueAt(Lab08Readout readout, double timestampMs) => _tweens[(int)readout].ValueAt(timestampMs);

    /// <summary>
    /// Whether <paramref name="readout"/> is shown provisional ("≈", muted; DEC-45): set with its
    /// value; never while it is undefined, never for the time, its step or a theory value.
    /// </summary>
    public bool IsProvisional(Lab08Readout readout) => _provisional[(int)readout];

    /// <summary>Why <paramref name="readout"/> shows "—", as its tooltip reads; null while it has a value.</summary>
    public string? Reason(Lab08Readout readout) => _reasons[(int)readout];

    /// <summary>
    /// What <paramref name="readout"/> shows at <paramref name="timestampMs"/>: its value, its
    /// provisional mark and its reason together, all from the same set.
    /// </summary>
    public Lab08ReadoutValue Shown(Lab08Readout readout, double timestampMs) =>
        new(ValueAt(readout, timestampMs), IsProvisional(readout), Reason(readout));

    /// <summary>Whether any readout still rolls at <paramref name="timestampMs"/>.</summary>
    public bool IsRolling(double timestampMs) => _tweens.Any(tween => tween.IsRolling(timestampMs));

    /// <summary>The Time readout at <paramref name="timestampMs"/>: t and T in one number format, "0.500 / 1.000 years".</summary>
    public string TimeLine(double timestampMs) =>
        _lab08.TimeProgress(ValueAt(Lab08Readout.Time, timestampMs) ?? 0, Horizon);

    /// <summary>The Time readout's second line at <paramref name="timestampMs"/>: "step 125 of 250".</summary>
    public string StepLine(double timestampMs) =>
        _lab08.StepOfSteps((long)Math.Round(ValueAt(Lab08Readout.Step, timestampMs) ?? 0), TotalSteps);

    /// <summary>
    /// The share's second line, "125 / 400 paths below 0", from the count's value at
    /// <paramref name="timestampMs"/>; null while the count is undefined (not shown at k = 0). It
    /// carries the count's provisional mark.
    /// </summary>
    public string? SecondLine(double timestampMs) =>
        ValueAt(Lab08Readout.PathsBelowZero, timestampMs) is { } count
            ? _lab08.PathsBelowZero((long)Math.Round(count), Paths)
            : null;

    /// <summary>The name of <paramref name="readout"/> (DEC-224).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is the step or the count, which have no name of their own.</exception>
    public static string Name(Lab08Readout readout, Lab08Text lab08) => readout switch
    {
        Lab08Readout.Time => lab08.Time,
        Lab08Readout.MeanPrice => lab08.MeanPrice,
        Lab08Readout.ExpectedPrice => Lab08Text.ExpectedPrice,
        Lab08Readout.VarianceOfPrices => lab08.VarianceOfPrices,
        Lab08Readout.PriceVariance => Lab08Text.PriceVariance,
        Lab08Readout.MeanOfW => lab08.MeanOfW,
        Lab08Readout.ExpectedW => Lab08Text.ExpectedW,
        Lab08Readout.VarianceOfW => lab08.VarianceOfW,
        Lab08Readout.WVariance => Lab08Text.WVariance,
        Lab08Readout.ShareBelowZero => lab08.ShareBelowZero,
        Lab08Readout.NegativeProbability => Lab08Text.NegativeProbability,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "A second line has no name of its own."),
    };

    /// <summary>The tooltip of <paramref name="readout"/> (DEC-224).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is the step or the count, which have no tooltip of their own.</exception>
    public static string Tooltip(Lab08Readout readout, Lab08Text lab08) => readout switch
    {
        Lab08Readout.Time => lab08.TimeTooltip,
        Lab08Readout.MeanPrice => lab08.MeanPriceTooltip,
        Lab08Readout.ExpectedPrice => Lab08Text.ExpectedPriceTooltip,
        Lab08Readout.VarianceOfPrices => lab08.VarianceOfPricesTooltip,
        Lab08Readout.PriceVariance => Lab08Text.PriceVarianceTooltip,
        Lab08Readout.MeanOfW => lab08.MeanOfWTooltip,
        Lab08Readout.ExpectedW => Lab08Text.ExpectedWTooltip,
        Lab08Readout.VarianceOfW => lab08.VarianceOfWTooltip,
        Lab08Readout.WVariance => Lab08Text.WVarianceTooltip,
        Lab08Readout.ShareBelowZero => lab08.ShareBelowZeroTooltip,
        Lab08Readout.NegativeProbability => lab08.NegativeProbabilityTooltip,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "A second line has no tooltip of its own."),
    };

    /// <summary>
    /// The unit after the value of <paramref name="readout"/>: "price²" for the variance of prices,
    /// "years" for the variance of W; null for every other readout.
    /// </summary>
    public static string? Unit(Lab08Readout readout, Lab08Text lab08) => readout switch
    {
        Lab08Readout.VarianceOfPrices => lab08.VarianceOfPricesUnit,
        Lab08Readout.VarianceOfW => lab08.VarianceOfWUnit,
        _ => null,
    };

    /// <summary>
    /// <paramref name="value"/> of <paramref name="readout"/> as the card writes it: the time with
    /// three decimals (<see cref="Lab08Text.Years"/>), a whole number for the step and the count,
    /// else 4 significant digits.
    /// </summary>
    public static string Format(Lab08Readout readout, double value) =>
        readout == Lab08Readout.Time ? Lab08Text.Years(value)
        : IsWhole(readout) ? NumberFormat.Integer((long)Math.Round(value))
        : NumberFormat.Real(value);

    /// <summary><see cref="Format"/> as assistive technology reads it (DEC-57: never an "e").</summary>
    public static string FormatSpoken(Lab08Readout readout, double value, Lab08Text lab08) =>
        readout == Lab08Readout.Time ? Lab08Text.Years(value)
        : IsWhole(readout) ? NumberFormat.Integer((long)Math.Round(value))
        : NumberFormat.RealSpoken(value, lab08.Powers);

    /// <summary>
    /// The value of <paramref name="readout"/> in <paramref name="snapshot"/>; null when undefined.
    /// The time, its step and the theory values E[Sₜ], Var(Sₜ), E[Wₜ], Var(Wₜ) and P(Sₜ &lt; 0) are
    /// taken at the snapshot's progress; the mean and variance of prices and of W, the share below 0
    /// and its count are the snapshot's own, taken at its prefix (the count undefined with the share,
    /// at k = 0).
    /// </summary>
    public static double? TargetOf(Lab08Readout readout, Lab08Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var k = snapshot.Progress;
        return readout switch
        {
            Lab08Readout.Time => theory.TimeAt(k),
            Lab08Readout.Step => k,
            Lab08Readout.MeanPrice => Value(snapshot.PriceMean),
            Lab08Readout.ExpectedPrice => theory.PriceMeanAt(k),
            Lab08Readout.VarianceOfPrices => Value(snapshot.PriceVariance),
            Lab08Readout.PriceVariance => theory.PriceVarianceAt(k),
            Lab08Readout.MeanOfW => Value(snapshot.BrownianMean),
            Lab08Readout.ExpectedW => 0,
            Lab08Readout.VarianceOfW => Value(snapshot.BrownianVariance),
            Lab08Readout.WVariance => theory.BrownianVarianceAt(k),
            Lab08Readout.ShareBelowZero => Value(snapshot.NegativeShare),
            Lab08Readout.PathsBelowZero => snapshot.NegativeShare.IsDefined ? snapshot.NegativeCount : null,
            Lab08Readout.NegativeProbability => theory.NegativeShareAt(k),
            _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, null),
        };
    }

    /// <summary>
    /// Why <paramref name="readout"/> is undefined in <paramref name="snapshot"/>, as its tooltip
    /// reads (<see cref="Lab08Text.ForUndefined"/>): "Needs at least 1 step." for every empirical
    /// value and the count at k = 0, "Needs at least 2 paths." for the two variances at M = 1 (k = 0
    /// takes precedence, as the engine reports it); null when it has a value.
    /// </summary>
    public static string? ReasonOf(Lab08Readout readout, Lab08Snapshot snapshot, Lab08Text lab08)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var estimate = readout switch
        {
            Lab08Readout.MeanPrice => snapshot.PriceMean,
            Lab08Readout.VarianceOfPrices => snapshot.PriceVariance,
            Lab08Readout.MeanOfW => snapshot.BrownianMean,
            Lab08Readout.VarianceOfW => snapshot.BrownianVariance,
            Lab08Readout.ShareBelowZero or Lab08Readout.PathsBelowZero => snapshot.NegativeShare,
            _ => (Estimate?)null,
        };

        return estimate?.Reason is { } reason ? lab08.ForUndefined(reason) : null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> is provisional in <paramref name="snapshot"/> (DEC-45): an
    /// empirical value or the count while the snapshot's values are taken at fewer steps than its
    /// progress, and only when it is defined. The time, its step and the theory values never are.
    /// </summary>
    public static bool IsProvisionalIn(Lab08Readout readout, Lab08Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return IsEmpirical(readout) && snapshot.IsProvisional && TargetOf(readout, snapshot) is not null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> can ever be shown provisional (DEC-45): the readouts
    /// reserve the width of its "≈" (UX-41). These are also the readouts that depend on the draws
    /// (DEC-54).
    /// </summary>
    public static bool CanBeProvisional(Lab08Readout readout) => IsEmpirical(readout);

    private static bool IsEmpirical(Lab08Readout readout) => readout
        is Lab08Readout.MeanPrice
        or Lab08Readout.VarianceOfPrices
        or Lab08Readout.MeanOfW
        or Lab08Readout.VarianceOfW
        or Lab08Readout.ShareBelowZero
        or Lab08Readout.PathsBelowZero;

    private static bool IsVariance(Lab08Readout readout) =>
        readout is Lab08Readout.VarianceOfPrices or Lab08Readout.VarianceOfW;

    private static bool IsWhole(Lab08Readout readout) =>
        readout is Lab08Readout.Step or Lab08Readout.PathsBelowZero;

    private static double? AboveLevelTargetOf(Lab08Readout readout, Lab08Theory theory, int progress) => readout switch
    {
        Lab08Readout.Time => theory.TimeAt(progress),
        Lab08Readout.Step => progress,
        Lab08Readout.ExpectedPrice => theory.PriceMeanAt(progress),
        Lab08Readout.PriceVariance => theory.PriceVarianceAt(progress),
        Lab08Readout.ExpectedW => 0,
        Lab08Readout.WVariance => theory.BrownianVarianceAt(progress),
        Lab08Readout.NegativeProbability => theory.NegativeShareAt(progress),
        _ => null,
    };

    // An empirical readout's reason above the level: one that holds whatever the draws (no step at
    // k = 0, then a single path for the variances) before DEC-54's shared reason.
    private static string? AboveLevelReasonOf(Lab08Readout readout, Lab08Parameters parameters, int progress, bool computing, LabText text, Lab08Text lab08)
    {
        if (!IsEmpirical(readout))
        {
            return null;
        }

        if (progress == 0)
        {
            return lab08.NeedsOneStep;
        }

        if (IsVariance(readout) && parameters.Paths < 2)
        {
            return lab08.NeedsTwoPaths;
        }

        return computing ? text.Computing : text.AboveLevelReason;
    }

    private static void CheckAboveLevel(Lab08Parameters parameters, int progress)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (progress < 0 || progress > parameters.Steps)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Steps.");
        }
    }

    private static double? Value(Estimate estimate) => estimate.IsDefined ? estimate.Value : null;
}

/// <summary>
/// What one LAB08 readout shows: its value - null when undefined -, whether it is provisional and,
/// while undefined, why, taken together so a mark or a reason never changes in a different render
/// from its value.
/// </summary>
/// <param name="Value">The value shown; null when undefined.</param>
/// <param name="IsProvisional">Whether it is shown provisional ("≈", muted); never for an undefined value.</param>
/// <param name="Reason">Why it shows "—"; null while it has a value.</param>
public readonly record struct Lab08ReadoutValue(double? Value, bool IsProvisional, string? Reason);
