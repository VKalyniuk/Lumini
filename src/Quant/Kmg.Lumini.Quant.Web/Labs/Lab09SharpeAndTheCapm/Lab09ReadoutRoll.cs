using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One number of LAB09's readouts (spec Q-031 copy, *LAB09 copy*, Readouts; Q-030 item 4): each
/// estimate next to its theory, the estimates' standard errors, and the alpha's t and p.
/// </summary>
public enum Lab09Readout
{
    /// <summary>The periods simulated, k (shown as k / n months).</summary>
    Periods,

    /// <summary>The OLS slope β̂.</summary>
    BetaEstimate,

    /// <summary>The standard error of β̂ (the β̂ readout's "(SE …)").</summary>
    BetaStandardError,

    /// <summary>The true beta β.</summary>
    TrueBeta,

    /// <summary>The OLS intercept α̂, a return.</summary>
    AlphaEstimate,

    /// <summary>The standard error of α̂ (the α̂ readout's "(SE …)"), a return.</summary>
    AlphaStandardError,

    /// <summary>The t statistic of α̂ (the α̂ readout's second line).</summary>
    AlphaT,

    /// <summary>The two-sided p-value of α̂ (the α̂ readout's second line).</summary>
    AlphaPValue,

    /// <summary>The true alpha α, a return.</summary>
    TrueAlpha,

    /// <summary>The sample R², the market's share of the sample variance.</summary>
    RSquared,

    /// <summary>The theory R², β²sₓ²/(β²sₓ² + s_ε²).</summary>
    TheoryRSquared,
}

/// <summary>
/// One entry of LAB09's phone strip (spec Q-031 copy, *Phone strip*): its label and the readout it
/// shows, with the theory readout it is set against, or none.
/// </summary>
/// <param name="Label">The strip's label: "Periods", "β̂ | β", "α̂ t".</param>
/// <param name="Readout">The readout shown first.</param>
/// <param name="Theory">The theory readout after the bar; null for Periods and the alpha's t.</param>
public sealed record Lab09StripEntry(string Label, Lab09Readout Readout, Lab09Readout? Theory);

/// <summary>
/// LAB09's readouts rolling together (spec Q-031; DEC-45, DEC-54), as <see cref="Lab08ReadoutRoll"/>:
/// one <see cref="ReadoutTween"/> per <see cref="Lab09Readout"/>, each with its provisional mark
/// (DEC-45) and, while undefined, the reason its "—" shows (<see cref="Lab09Text.ForUndefined"/>,
/// with the no-spread case the readout knows; Q-030 question 13, F6), and LAB09-2's label under
/// the alpha (rule 5). The periods and the theory values are taken at the snapshot's progress, the
/// estimates at its prefix, so in a provisional snapshot only the estimates carry the mark.
/// Readouts always use excess returns, so the raw view changes none (R4). Set either from the
/// shown snapshot or, above the session's work-warning level before any period is computed, in the
/// DEC-54 state (<see cref="AboveLevel"/>). Plain C#: time comes in as the frame timestamp.
/// </summary>
public sealed class Lab09ReadoutRoll
{
    private static readonly Lab09Readout[] Readouts = Enum.GetValues<Lab09Readout>();

    private static IReadOnlyList<Lab09StripEntry> StripOf(Lab09Text lab09) =>
    [
        new(lab09.StripPeriods, Lab09Readout.Periods, null),
        new(Lab09Text.StripBeta, Lab09Readout.BetaEstimate, Lab09Readout.TrueBeta),
        new(Lab09Text.StripAlphaT, Lab09Readout.AlphaT, null),
    ];

    private readonly ReadoutTween[] _tweens;
    private readonly bool[] _provisional;
    private readonly string?[] _reasons;
    private readonly Lab09Text _lab09;

    /// <summary>Readouts showing <paramref name="snapshot"/>, not rolling.</summary>
    public Lab09ReadoutRoll(Lab09Snapshot snapshot, Lab09Text lab09)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _lab09 = lab09 ?? throw new ArgumentNullException(nameof(lab09));
        _tweens = Readouts.Select(readout => new ReadoutTween(TargetOf(readout, snapshot))).ToArray();
        _provisional = Readouts.Select(readout => IsProvisionalIn(readout, snapshot)).ToArray();
        _reasons = Readouts.Select(readout => ReasonOf(readout, snapshot, _lab09)).ToArray();
        TotalPeriods = snapshot.Periods;
        AlphaLabel = _lab09.AlphaLabel(snapshot.AlphaSignificant, snapshot.Theory.Alpha);
    }

    private Lab09ReadoutRoll(Lab09Parameters parameters, int progress, bool computing, LabText text, Lab09Text lab09)
    {
        _lab09 = lab09 ?? throw new ArgumentNullException(nameof(lab09));
        var theory = Lab09Theory.For(parameters);
        _tweens = Readouts.Select(readout => new ReadoutTween(AboveLevelTargetOf(readout, theory, progress))).ToArray();
        _provisional = new bool[Readouts.Length];
        _reasons = Readouts.Select(readout => AboveLevelReasonOf(readout, parameters, theory, progress, computing, text, _lab09)).ToArray();
        TotalPeriods = parameters.Periods;
        AlphaLabel = null;
    }

    /// <summary>
    /// The phone strip under 768 px, in order: Periods k / n, then "β̂ | β", then "α̂ t"; the
    /// standard errors, the p-value, the label and R² stay in the full card.
    /// </summary>
    public static IReadOnlyList<Lab09StripEntry> PhoneStrip(Lab09Text lab09) => StripOf(lab09);

    /// <summary>The number of periods n of the shown state, the Periods readout's total.</summary>
    public int TotalPeriods { get; private set; }

    /// <summary>
    /// LAB09-2's label (rule 5), the α̂ readout's third line: one of the copy's four cases by the
    /// snapshot's <c>AlphaSignificant</c> and whether the true α is 0
    /// (<see cref="Lab09Text.AlphaLabel"/>); null when the significance is undefined, where the
    /// alpha's t shows its reason instead, and in the DEC-54 state. Set with the values, so it
    /// changes in the same render as they do.
    /// </summary>
    public string? AlphaLabel { get; private set; }

    /// <summary>
    /// Readouts in the DEC-54 state for <paramref name="parameters"/> at <paramref name="progress"/>,
    /// with no run and no period computed, not rolling: the periods and every theory value show
    /// their values; the estimates show "—" with "Too many draws to compute in advance.", or
    /// "Computing…" when <paramref name="computing"/> (the live island before its first complete
    /// frame). A reason that holds whatever the draws - too few months, residuals with no spread
    /// at s_ε = 0, an asset with no variance at β = 0 and s_ε = 0 - is shown in its place (LAB02's
    /// rule). Nothing is marked provisional, and there is no label.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Periods</c>.</exception>
    public static Lab09ReadoutRoll AboveLevel(Lab09Parameters parameters, int progress, LabText text, Lab09Text lab09, bool computing = false)
    {
        CheckAboveLevel(parameters, progress);
        return new Lab09ReadoutRoll(parameters, progress, computing, text, lab09);
    }

    /// <summary>
    /// Moves every readout to <paramref name="snapshot"/>'s value at <paramref name="timestampMs"/>
    /// and sets its provisional mark, its reason and the alpha's label in the same call, so a mark
    /// changes in the same render as its value (DEC-45): the first complete snapshot clears every
    /// mark.
    /// </summary>
    public void Set(Lab09Snapshot snapshot, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(TargetOf(readout, snapshot), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = IsProvisionalIn(readout, snapshot);
            _reasons[(int)readout] = ReasonOf(readout, snapshot, _lab09);
        }

        TotalPeriods = snapshot.Periods;
        AlphaLabel = _lab09.AlphaLabel(snapshot.AlphaSignificant, snapshot.Theory.Alpha);
    }

    /// <summary>
    /// Moves every readout to the DEC-54 state of <see cref="AboveLevel"/> for
    /// <paramref name="parameters"/> at <paramref name="progress"/>, at <paramref name="timestampMs"/>;
    /// every mark and the label clear.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Periods</c>.</exception>
    public void SetAboveLevel(
        Lab09Parameters parameters, int progress, bool computing, LabText text, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        CheckAboveLevel(parameters, progress);
        var theory = Lab09Theory.For(parameters);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(AboveLevelTargetOf(readout, theory, progress), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = false;
            _reasons[(int)readout] = AboveLevelReasonOf(readout, parameters, theory, progress, computing, text, _lab09);
        }

        TotalPeriods = parameters.Periods;
        AlphaLabel = null;
    }

    /// <summary>The final value of <paramref name="readout"/>; null when undefined.</summary>
    public double? Target(Lab09Readout readout) => _tweens[(int)readout].Target;

    /// <summary>The value <paramref name="readout"/> shows at <paramref name="timestampMs"/>; null when undefined.</summary>
    public double? ValueAt(Lab09Readout readout, double timestampMs) => _tweens[(int)readout].ValueAt(timestampMs);

    /// <summary>
    /// Whether <paramref name="readout"/> is shown provisional ("≈", muted; DEC-45): set with its
    /// value; never while it is undefined, never for the periods or a theory value.
    /// </summary>
    public bool IsProvisional(Lab09Readout readout) => _provisional[(int)readout];

    /// <summary>Why <paramref name="readout"/> shows "—", as its tooltip reads; null while it has a value.</summary>
    public string? Reason(Lab09Readout readout) => _reasons[(int)readout];

    /// <summary>
    /// What <paramref name="readout"/> shows at <paramref name="timestampMs"/>: its value, its
    /// provisional mark and its reason together, all from the same set.
    /// </summary>
    public Lab09ReadoutValue Shown(Lab09Readout readout, double timestampMs) =>
        new(ValueAt(readout, timestampMs), IsProvisional(readout), Reason(readout));

    /// <summary>Whether any readout still rolls at <paramref name="timestampMs"/>.</summary>
    public bool IsRolling(double timestampMs) => _tweens.Any(tween => tween.IsRolling(timestampMs));

    /// <summary>The Periods readout at <paramref name="timestampMs"/>: "60 / 120 months".</summary>
    public string PeriodsLine(double timestampMs) =>
        _lab09.PeriodsProgress((long)Math.Round(ValueAt(Lab09Readout.Periods, timestampMs) ?? 0), TotalPeriods);

    /// <summary>
    /// The α̂ readout's second line at <paramref name="timestampMs"/>, "t = 0.42, p = 0.68"; null
    /// while the t or the p is undefined, where the alpha's t shows its reason.
    /// </summary>
    public string? AlphaTestLine(double timestampMs) =>
        ValueAt(Lab09Readout.AlphaT, timestampMs) is { } t && ValueAt(Lab09Readout.AlphaPValue, timestampMs) is { } p
            ? _lab09.AlphaTest(Format(Lab09Readout.AlphaT, t), Format(Lab09Readout.AlphaPValue, p))
            : null;

    /// <summary>The name of <paramref name="readout"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is a standard error, the t or the p, which have no name of their own.</exception>
    public static string Name(Lab09Readout readout, Lab09Text lab09) => readout switch
    {
        Lab09Readout.Periods => lab09.Periods,
        Lab09Readout.BetaEstimate => Lab09Text.BetaEstimate,
        Lab09Readout.TrueBeta => Lab09Text.TrueBeta,
        Lab09Readout.AlphaEstimate => Lab09Text.AlphaEstimate,
        Lab09Readout.TrueAlpha => Lab09Text.TrueAlpha,
        Lab09Readout.RSquared => lab09.RSquared,
        Lab09Readout.TheoryRSquared => Lab09Text.TheoryRSquared,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "A part of a readout has no name of its own."),
    };

    /// <summary>The tooltip of <paramref name="readout"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is a standard error, the t or the p, which have no tooltip of their own.</exception>
    public static string Tooltip(Lab09Readout readout, Lab09Text lab09) => readout switch
    {
        Lab09Readout.Periods => lab09.PeriodsTooltip,
        Lab09Readout.BetaEstimate => lab09.BetaEstimateTooltip,
        Lab09Readout.TrueBeta => lab09.TrueBetaTooltip,
        Lab09Readout.AlphaEstimate => lab09.AlphaEstimateTooltip,
        Lab09Readout.TrueAlpha => lab09.TrueAlphaTooltip,
        Lab09Readout.RSquared => lab09.RSquaredTooltip,
        Lab09Readout.TheoryRSquared => Lab09Text.TheoryRSquaredTooltip,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "A part of a readout has no tooltip of its own."),
    };

    /// <summary>
    /// The unit after the value of <paramref name="readout"/>: "%" for the alphas and the alpha's
    /// standard error, returns shown in percent (DEC-240); null for every other readout.
    /// </summary>
    public static string? Unit(Lab09Readout readout) =>
        IsPercent(readout) ? Lab09Controls.PercentUnit : null;

    /// <summary>
    /// <paramref name="value"/> of <paramref name="readout"/> as the card writes it: a whole number
    /// for the periods; a return - the alphas and the alpha's standard error, stored as fractions -
    /// in percent, without its unit (<see cref="Unit"/>); else 4 significant digits.
    /// </summary>
    public static string Format(Lab09Readout readout, double value) =>
        readout == Lab09Readout.Periods ? NumberFormat.Integer((long)Math.Round(value))
        : NumberFormat.Real(Displayed(readout, value));

    /// <summary><see cref="Format"/> as assistive technology reads it (DEC-57: never an "e").</summary>
    public static string FormatSpoken(Lab09Readout readout, double value, Lab09Text lab09) =>
        readout == Lab09Readout.Periods ? NumberFormat.Integer((long)Math.Round(value))
        : NumberFormat.RealSpoken(Displayed(readout, value), lab09.Powers);

    /// <summary>
    /// The value of <paramref name="readout"/> in <paramref name="snapshot"/>, in stored units; null
    /// when undefined. The periods and the theory values are taken at the snapshot's progress; the
    /// estimates, their standard errors, the t, the p and the sample R² are the snapshot's own,
    /// taken at its prefix.
    /// </summary>
    public static double? TargetOf(Lab09Readout readout, Lab09Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        return readout switch
        {
            Lab09Readout.Periods => snapshot.Progress,
            Lab09Readout.TrueBeta => theory.Beta,
            Lab09Readout.TrueAlpha => theory.Alpha,
            Lab09Readout.TheoryRSquared => Value(theory.RSquared),
            _ => Value(EstimateOf(readout, snapshot)!),
        };
    }

    /// <summary>
    /// Why <paramref name="readout"/> is undefined in <paramref name="snapshot"/>, as its tooltip
    /// reads (<see cref="Lab09Text.ForUndefined"/>; LAB09-3): "Needs at least 2 months." below
    /// k = 2, "Needs at least 3 months." for the standard errors, t and p at k = 2; a no-spread
    /// value names its cause (F6): the market's for the regression and, when the market has no
    /// spread, for every part of it; the residuals' for the alpha's t and p; the sample asset's
    /// for the sample R²; the theory asset's (β = 0 and s_ε = 0) for the theory R². Null when it
    /// has a value.
    /// </summary>
    public static string? ReasonOf(Lab09Readout readout, Lab09Snapshot snapshot, Lab09Text lab09)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (readout == Lab09Readout.TheoryRSquared)
        {
            return snapshot.Theory.RSquared.Reason is { } theoryReason
                ? lab09.ForUndefined(theoryReason, Lab09NoSpread.Theory)
                : null;
        }

        if (EstimateOf(readout, snapshot)?.Reason is not { } reason)
        {
            return null;
        }

        var marketFlat = snapshot.Beta.Reason is NoSpread;
        var noSpread = readout switch
        {
            _ when marketFlat => Lab09NoSpread.Market,
            Lab09Readout.AlphaT or Lab09Readout.AlphaPValue => Lab09NoSpread.Residuals,
            Lab09Readout.RSquared => Lab09NoSpread.Asset,
            _ => Lab09NoSpread.Market,
        };

        return lab09.ForUndefined(reason, noSpread);
    }

    /// <summary>
    /// Whether <paramref name="readout"/> is provisional in <paramref name="snapshot"/> (DEC-45): an
    /// estimate while the snapshot's values are taken at fewer periods than its progress, and only
    /// when it is defined. The periods and the theory values never are.
    /// </summary>
    public static bool IsProvisionalIn(Lab09Readout readout, Lab09Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return IsEmpirical(readout) && snapshot.IsProvisional && TargetOf(readout, snapshot) is not null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> can ever be shown provisional (DEC-45): the readouts
    /// reserve the width of its "≈" (UX-41). These are also the readouts that depend on the draws
    /// (DEC-54).
    /// </summary>
    public static bool CanBeProvisional(Lab09Readout readout) => IsEmpirical(readout);

    private static bool IsEmpirical(Lab09Readout readout) =>
        readout is not (Lab09Readout.Periods or Lab09Readout.TrueBeta or Lab09Readout.TrueAlpha or Lab09Readout.TheoryRSquared);

    private static bool IsPercent(Lab09Readout readout) =>
        readout is Lab09Readout.AlphaEstimate or Lab09Readout.AlphaStandardError or Lab09Readout.TrueAlpha;

    private static bool NeedsThree(Lab09Readout readout) =>
        readout is Lab09Readout.BetaStandardError or Lab09Readout.AlphaStandardError
            or Lab09Readout.AlphaT or Lab09Readout.AlphaPValue;

    // A return in percent, as its control shows it (decimal maths, so 0.0025 is 0.25).
    private static double Displayed(Lab09Readout readout, double value) =>
        IsPercent(readout) ? Lab09Controls.Spec(Lab09.AlphaId).ToDisplay(value) : value;

    private static Estimate? EstimateOf(Lab09Readout readout, Lab09Snapshot snapshot) => readout switch
    {
        Lab09Readout.BetaEstimate => snapshot.Beta,
        Lab09Readout.BetaStandardError => snapshot.BetaStandardError,
        Lab09Readout.AlphaEstimate => snapshot.Alpha,
        Lab09Readout.AlphaStandardError => snapshot.AlphaStandardError,
        Lab09Readout.AlphaT => snapshot.AlphaT,
        Lab09Readout.AlphaPValue => snapshot.AlphaPValue,
        Lab09Readout.RSquared => snapshot.RSquared,
        _ => null,
    };

    private static double? AboveLevelTargetOf(Lab09Readout readout, Lab09Theory theory, int progress) => readout switch
    {
        Lab09Readout.Periods => progress,
        Lab09Readout.TrueBeta => theory.Beta,
        Lab09Readout.TrueAlpha => theory.Alpha,
        Lab09Readout.TheoryRSquared => Value(theory.RSquared),
        _ => null,
    };

    // A readout's reason above the level: the theory R²'s own when it has none; for an estimate,
    // one that holds whatever the draws (too few months, then no residual spread at s_eps = 0 for
    // the t and p, no asset variance at beta = 0 and s_eps = 0 for the sample R²) before DEC-54's
    // shared reason.
    private static string? AboveLevelReasonOf(
        Lab09Readout readout, Lab09Parameters parameters, Lab09Theory theory, int progress, bool computing, LabText text, Lab09Text lab09)
    {
        if (readout == Lab09Readout.TheoryRSquared)
        {
            return theory.RSquared.Reason is { } theoryReason
                ? lab09.ForUndefined(theoryReason, Lab09NoSpread.Theory)
                : null;
        }

        if (!IsEmpirical(readout))
        {
            return null;
        }

        if (progress < 2)
        {
            return lab09.NeedsTwoMonths;
        }

        if (NeedsThree(readout) && progress < 3)
        {
            return lab09.NeedsThreeMonths;
        }

        var noIdiosyncratic = parameters.IdiosyncraticVolatility == 0;
        if (readout is Lab09Readout.AlphaT or Lab09Readout.AlphaPValue && noIdiosyncratic)
        {
            return lab09.ResidualsNoSpread;
        }

        if (readout == Lab09Readout.RSquared && noIdiosyncratic && parameters.Beta == 0)
        {
            return lab09.AssetNoSpread;
        }

        return computing ? text.Computing : text.AboveLevelReason;
    }

    private static void CheckAboveLevel(Lab09Parameters parameters, int progress)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (progress < 0 || progress > parameters.Periods)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Periods.");
        }
    }

    private static double? Value(Estimate estimate) => estimate.IsDefined ? estimate.Value : null;
}

/// <summary>
/// What one LAB09 readout shows: its value - null when undefined -, whether it is provisional and,
/// while undefined, why, taken together so a mark or a reason never changes in a different render
/// from its value.
/// </summary>
/// <param name="Value">The value shown; null when undefined.</param>
/// <param name="IsProvisional">Whether it is shown provisional ("≈", muted); never for an undefined value.</param>
/// <param name="Reason">Why it shows "—"; null while it has a value.</param>
public readonly record struct Lab09ReadoutValue(double? Value, bool IsProvisional, string? Reason);
