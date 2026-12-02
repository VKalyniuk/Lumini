using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One number of LAB10's readouts (spec Q-035 copy, *Readouts*): the Price tab's price, Greeks and
/// put-call parity, and the Monte Carlo tab's paths, estimate, standard error and error, each
/// against its theory; second lines are numbers of their own.
/// </summary>
public enum Lab10Readout
{
    /// <summary>The Black-Scholes price at S₀ (Price).</summary>
    Price,

    /// <summary>The delta Δ.</summary>
    Delta,

    /// <summary>The gamma Γ.</summary>
    Gamma,

    /// <summary>The vega per percentage point of σ.</summary>
    Vega,

    /// <summary>The theta Θ per year.</summary>
    Theta,

    /// <summary>The theta per calendar day, θ/365 (the theta's second line).</summary>
    ThetaPerDay,

    /// <summary>The parity's left side, C − P.</summary>
    ParityLeft,

    /// <summary>The parity's right side, S₀ − Ke⁻ʳᵀ.</summary>
    ParityRight,

    /// <summary>The parity's difference (its second line).</summary>
    ParityDifference,

    /// <summary>The paths k, shown as k / N (Monte Carlo).</summary>
    Paths,

    /// <summary>The Monte Carlo estimate.</summary>
    Estimate,

    /// <summary>The Black-Scholes price the estimate is set against, under Q.</summary>
    MonteCarloPrice,

    /// <summary>The expected discounted payoff under P; only under P.</summary>
    ExpectedUnderP,

    /// <summary>The estimate's standard error.</summary>
    StandardError,

    /// <summary>The theory standard error at k.</summary>
    TheoryStandardError,

    /// <summary>The error from the measure's target.</summary>
    Error,

    /// <summary>The error in standard errors (the error's second line).</summary>
    ErrorInStandardErrors,

    /// <summary>The time t in years at the progress, shown as t / T (Hedging).</summary>
    Time,

    /// <summary>The step k the time is taken at (the time's second line, "step k of n").</summary>
    Step,

    /// <summary>The rebalancing dates so far, the start included, shown as so far / total.</summary>
    Rebalances,

    /// <summary>The premium V₀, the model price at σₕ received for the option, under Q.</summary>
    Premium,

    /// <summary>The mean hedge error over all M paths.</summary>
    MeanHedgeError,

    /// <summary>The mean hedge error's standard error (its ± part).</summary>
    MeanHedgeErrorStandardError,

    /// <summary>The spread of the hedge error, its sample standard deviation over all M paths.</summary>
    HedgeErrorSpread,

    /// <summary>Kamal and Derman's approximate spread at maturity the spread is set against.</summary>
    ReferenceSpread,
}

/// <summary>
/// LAB10's readouts rolling together (spec Q-035 copy, *Readouts* and the post-wave-1 block; spec
/// Q-036 copy, *Readouts*), as <see cref="Lab08ReadoutRoll"/>: one <see cref="ReadoutTween"/> per
/// <see cref="Lab10Readout"/>, each with its provisional mark (DEC-45) and, while undefined, the
/// reason its "—" shows (<see cref="Lab10Text.ForUndefined"/>). The Price readouts come from the
/// snapshot's pricing on every tab and are never provisional; the Monte Carlo readouts are set only
/// on Monte Carlo, the paths and the theory at the snapshot's progress, the estimate, its standard
/// error and the error at its prefix; the Hedging readouts only on Hedging, the time, its step, the
/// rebalances, the premium and the reference at the progress, the mean hedge error, its standard
/// error and the spread at the prefix. Price carries the Q badge, Monte Carlo the measure's and
/// Hedging P, its premium Q (DEC-296), and each tab's table caption begins with its lead (DEC-315).
/// Set either from the shown snapshot or, above the session's work-warning level before anything
/// is computed, in the DEC-54 state (<see cref="AboveLevel"/>). Plain C#: time comes in as the
/// frame timestamp.
/// </summary>
public sealed class Lab10ReadoutRoll
{
    /// <summary>The theta per calendar day is the theta per year over 365 days.</summary>
    public const double DaysPerYear = 365;

    private static readonly Lab10Readout[] Readouts = Enum.GetValues<Lab10Readout>();

    private readonly ReadoutTween[] _tweens;
    private readonly bool[] _provisional;
    private readonly string?[] _reasons;
    private readonly Lab10Text _lab10;

    /// <summary>Readouts showing <paramref name="snapshot"/> of <paramref name="parameters"/>, not rolling.</summary>
    public Lab10ReadoutRoll(Lab10Snapshot snapshot, Lab10Parameters parameters, Lab10Text lab10)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        _lab10 = lab10 ?? throw new ArgumentNullException(nameof(lab10));
        _tweens = Readouts.Select(readout => new ReadoutTween(TargetOf(readout, snapshot, parameters.Measure))).ToArray();
        _provisional = Readouts.Select(readout => IsProvisionalIn(readout, snapshot)).ToArray();
        _reasons = Readouts.Select(readout => ReasonOf(readout, snapshot, _lab10)).ToArray();
        Remember(parameters, snapshot.Hedge?.Theory);
    }

    private Lab10ReadoutRoll(Lab10Parameters parameters, Lab10HedgeTheory? hedge, int progress, bool computing, LabText text, Lab10Text lab10)
    {
        _lab10 = lab10 ?? throw new ArgumentNullException(nameof(lab10));
        var pricing = Lab10Pricing.For(parameters);
        var theory = Lab10MonteCarloTheory.For(parameters);
        _tweens = Readouts
            .Select(readout => new ReadoutTween(AboveLevelTargetOf(readout, parameters, pricing, theory, hedge, progress)))
            .ToArray();
        _provisional = new bool[Readouts.Length];
        _reasons = Readouts.Select(readout => AboveLevelReasonOf(readout, parameters, pricing, hedge, progress, computing, text, _lab10))
            .ToArray();
        Remember(parameters, hedge);
    }

    /// <summary>The tab of the shown state.</summary>
    public Lab10Tab Tab { get; private set; }

    /// <summary>The measure of the shown state.</summary>
    public Lab10Measure Measure { get; private set; }

    /// <summary>The number of paths N of the shown state, the paths readout's total.</summary>
    public int TotalPaths { get; private set; }

    /// <summary>The maturity T of the shown state, in years, the Hedging time readout's total.</summary>
    public double Maturity { get; private set; }

    /// <summary>The Hedging step count n of the shown state, the step line's total; 0 on another tab or when disabled.</summary>
    public int TotalSteps { get; private set; }

    /// <summary>The selected frequency's rebalancing dates over the run, the rebalances readout's total; 0 as <see cref="TotalSteps"/>.</summary>
    public int TotalRebalances { get; private set; }

    /// <summary>The badge of the shown tab: Q on Price, the measure's on Monte Carlo, P on Hedging (DEC-296).</summary>
    public LabMeasure Badge => BadgeOf(Tab, Measure);

    /// <summary>The readouts table's caption of the shown tab (DEC-315).</summary>
    public string Caption => CaptionOf(Tab, Measure, _lab10);

    /// <summary>
    /// Readouts in the DEC-54 state for <paramref name="parameters"/> at <paramref name="progress"/>,
    /// with no run and nothing computed, not rolling: the Price readouts, the paths, the time, its
    /// step, the rebalances and every theory value show their values; the estimate, its standard
    /// error and the error, and the mean hedge error, its standard error and the spread, show "—"
    /// with "Too many draws to compute in advance.", or "Computing…" when
    /// <paramref name="computing"/>. A reason that holds whatever the draws - no path at k = 0, a
    /// single path for a standard error, a spread or the error in standard errors, a disabled
    /// Hedging tab - is shown in its place. Nothing is marked provisional.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..N</c>, or <c>0..n</c> on Hedging.</exception>
    public static Lab10ReadoutRoll AboveLevel(Lab10Parameters parameters, int progress, LabText text, Lab10Text lab10, bool computing = false)
    {
        var hedge = CheckAboveLevel(parameters, progress);
        return new Lab10ReadoutRoll(parameters, hedge, progress, computing, text, lab10);
    }

    /// <summary>
    /// Moves every readout to <paramref name="snapshot"/>'s value at <paramref name="timestampMs"/>
    /// and sets its provisional mark and its reason in the same call (DEC-45).
    /// </summary>
    public void Set(
        Lab10Snapshot snapshot, Lab10Parameters parameters, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(TargetOf(readout, snapshot, parameters.Measure), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = IsProvisionalIn(readout, snapshot);
            _reasons[(int)readout] = ReasonOf(readout, snapshot, _lab10);
        }

        Remember(parameters, snapshot.Hedge?.Theory);
    }

    /// <summary>
    /// Moves every readout to the DEC-54 state of <see cref="AboveLevel"/> for
    /// <paramref name="parameters"/> at <paramref name="progress"/>, at <paramref name="timestampMs"/>;
    /// every mark clears.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..N</c>, or <c>0..n</c> on Hedging.</exception>
    public void SetAboveLevel(
        Lab10Parameters parameters, int progress, bool computing, LabText text, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        var hedge = CheckAboveLevel(parameters, progress);
        var pricing = Lab10Pricing.For(parameters);
        var theory = Lab10MonteCarloTheory.For(parameters);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(
                AboveLevelTargetOf(readout, parameters, pricing, theory, hedge, progress), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = false;
            _reasons[(int)readout] = AboveLevelReasonOf(readout, parameters, pricing, hedge, progress, computing, text, _lab10);
        }

        Remember(parameters, hedge);
    }

    /// <summary>The final value of <paramref name="readout"/>; null when undefined or not shown.</summary>
    public double? Target(Lab10Readout readout) => _tweens[(int)readout].Target;

    /// <summary>The value <paramref name="readout"/> shows at <paramref name="timestampMs"/>; null when undefined.</summary>
    public double? ValueAt(Lab10Readout readout, double timestampMs) => _tweens[(int)readout].ValueAt(timestampMs);

    /// <summary>
    /// Whether <paramref name="readout"/> is shown provisional ("≈", muted; DEC-45): set with its
    /// value; never while it is undefined, never for a Price readout, the paths or a theory value.
    /// </summary>
    public bool IsProvisional(Lab10Readout readout) => _provisional[(int)readout];

    /// <summary>Why <paramref name="readout"/> shows "—", as its tooltip reads; null while it has a value.</summary>
    public string? Reason(Lab10Readout readout) => _reasons[(int)readout];

    /// <summary>
    /// What <paramref name="readout"/> shows at <paramref name="timestampMs"/>: its value, its
    /// provisional mark and its reason together, all from the same set.
    /// </summary>
    public Lab10ReadoutValue Shown(Lab10Readout readout, double timestampMs) =>
        new(ValueAt(readout, timestampMs), IsProvisional(readout), Reason(readout));

    /// <summary>Whether any readout still rolls at <paramref name="timestampMs"/>.</summary>
    public bool IsRolling(double timestampMs) => _tweens.Any(tween => tween.IsRolling(timestampMs));

    /// <summary>The paths readout at <paramref name="timestampMs"/>: "12 345 / 20 000".</summary>
    public string PathsLine(double timestampMs) =>
        NumberFormat.Progress((long)Math.Round(ValueAt(Lab10Readout.Paths, timestampMs) ?? 0), TotalPaths);

    /// <summary>The theta's second line at <paramref name="timestampMs"/>, "{θ/365} per calendar day"; null while undefined.</summary>
    public string? ThetaPerDayLine(double timestampMs) =>
        ValueAt(Lab10Readout.ThetaPerDay, timestampMs) is { } perDay
            ? _lab10.ThetaPerCalendarDay(Format(Lab10Readout.ThetaPerDay, perDay))
            : null;

    /// <summary>The parity's second line at <paramref name="timestampMs"/>: "difference {d}".</summary>
    public string? ParityDifferenceLine(double timestampMs) =>
        ValueAt(Lab10Readout.ParityDifference, timestampMs) is { } difference
            ? _lab10.ParityDifference(Format(Lab10Readout.ParityDifference, difference))
            : null;

    /// <summary>The error's second line at <paramref name="timestampMs"/>, "{z} standard errors"; null while z is undefined.</summary>
    public string? StandardErrorsLine(double timestampMs) =>
        ValueAt(Lab10Readout.ErrorInStandardErrors, timestampMs) is { } z
            ? _lab10.StandardErrors(Format(Lab10Readout.ErrorInStandardErrors, z))
            : null;

    /// <summary>The Hedging time readout at <paramref name="timestampMs"/>: "0.500 / 1.000 years"; null while undefined.</summary>
    public string? TimeLine(double timestampMs) =>
        ValueAt(Lab10Readout.Time, timestampMs) is { } t ? _lab10.TimeProgress(t, Maturity) : null;

    /// <summary>The time's second line at <paramref name="timestampMs"/>: "step 126 of 252"; null while undefined.</summary>
    public string? StepLine(double timestampMs) =>
        ValueAt(Lab10Readout.Step, timestampMs) is { } k ? _lab10.StepOfSteps((long)Math.Round(k), TotalSteps) : null;

    /// <summary>The rebalances readout at <paramref name="timestampMs"/>: "26 / 51"; null while undefined.</summary>
    public string? RebalancesLine(double timestampMs) =>
        ValueAt(Lab10Readout.Rebalances, timestampMs) is { } r ? NumberFormat.Progress((long)Math.Round(r), TotalRebalances) : null;

    /// <summary>
    /// The readouts <paramref name="tab"/> shows under <paramref name="measure"/>, in the card's
    /// order, second lines left out: Price, Delta, Gamma, Vega, Theta and the parity on Price; the
    /// paths, the estimate, the price, under P the expected value, the standard errors and the
    /// error on Monte Carlo; the time, the rebalances, the premium, the mean hedge error and its
    /// spread on Hedging, whatever the measure.
    /// </summary>
    public static IReadOnlyList<Lab10Readout> ReadoutsOf(Lab10Tab tab, Lab10Measure measure) => tab switch
    {
        Lab10Tab.Price =>
        [
            Lab10Readout.Price, Lab10Readout.Delta, Lab10Readout.Gamma, Lab10Readout.Vega, Lab10Readout.Theta,
            Lab10Readout.ParityLeft,
        ],
        Lab10Tab.MonteCarlo when measure == Lab10Measure.P =>
        [
            Lab10Readout.Paths, Lab10Readout.Estimate, Lab10Readout.MonteCarloPrice, Lab10Readout.ExpectedUnderP,
            Lab10Readout.StandardError, Lab10Readout.TheoryStandardError, Lab10Readout.Error,
        ],
        Lab10Tab.MonteCarlo =>
        [
            Lab10Readout.Paths, Lab10Readout.Estimate, Lab10Readout.MonteCarloPrice, Lab10Readout.StandardError,
            Lab10Readout.TheoryStandardError, Lab10Readout.Error,
        ],
        _ =>
        [
            Lab10Readout.Time, Lab10Readout.Rebalances, Lab10Readout.Premium, Lab10Readout.MeanHedgeError,
            Lab10Readout.HedgeErrorSpread,
        ],
    };

    /// <summary>
    /// The badge of <paramref name="tab"/> (DEC-296): Q on Price, <paramref name="measure"/>'s on
    /// Monte Carlo, P on Hedging, whose paths are under P whatever <paramref name="measure"/>.
    /// </summary>
    public static LabMeasure BadgeOf(Lab10Tab tab, Lab10Measure measure) => tab switch
    {
        Lab10Tab.MonteCarlo => measure.ToLabMeasure(),
        Lab10Tab.Hedging => LabMeasure.P,
        _ => LabMeasure.Q,
    };

    /// <summary>
    /// The badge of <paramref name="readout"/> (DEC-296): Q on the Price readouts and on the
    /// Hedging premium, the model price; <paramref name="measure"/>'s on the Monte Carlo readouts;
    /// P on the other Hedging readouts, taken over the paths and their hedge errors.
    /// </summary>
    public static LabMeasure BadgeOf(Lab10Readout readout, Lab10Measure measure) => readout switch
    {
        Lab10Readout.Premium => LabMeasure.Q,
        >= Lab10Readout.Time => LabMeasure.P,
        >= Lab10Readout.Paths => measure.ToLabMeasure(),
        _ => LabMeasure.Q,
    };

    /// <summary>
    /// The readouts table's caption of <paramref name="tab"/> (DEC-315): <see cref="Lab10Text.PriceReadoutCaption"/>,
    /// under Q, on Price; <see cref="Lab10Text.MonteCarloReadoutCaption"/> under <paramref name="measure"/> on Monte Carlo;
    /// <see cref="Lab10Text.HedgingReadoutCaption"/>, under P, on Hedging.
    /// </summary>
    public static string CaptionOf(Lab10Tab tab, Lab10Measure measure, Lab10Text lab10) => tab switch
    {
        Lab10Tab.Price => lab10.PriceReadoutCaption,
        Lab10Tab.MonteCarlo => lab10.MonteCarloReadoutCaption(measure),
        _ => lab10.HedgingReadoutCaption,
    };

    /// <summary>The name of <paramref name="readout"/> (the copy's *Readouts*).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is a second line, which has no name of its own.</exception>
    public static string Name(Lab10Readout readout, Lab10Text lab10) => readout switch
    {
        Lab10Readout.Price or Lab10Readout.MonteCarloPrice => lab10.Price,
        Lab10Readout.Delta => lab10.Delta,
        Lab10Readout.Gamma => lab10.Gamma,
        Lab10Readout.Vega => lab10.Vega,
        Lab10Readout.Theta => lab10.Theta,
        Lab10Readout.ParityLeft => lab10.Parity,
        Lab10Readout.Paths => lab10.Paths,
        Lab10Readout.Estimate => lab10.Estimate,
        Lab10Readout.ExpectedUnderP => lab10.ExpectedUnderP,
        Lab10Readout.StandardError => lab10.StandardError,
        Lab10Readout.TheoryStandardError => lab10.TheoryStandardError,
        Lab10Readout.Error => lab10.Error,
        Lab10Readout.Time => lab10.Time,
        Lab10Readout.Rebalances => lab10.Rebalances,
        Lab10Readout.Premium => lab10.Premium,
        Lab10Readout.MeanHedgeError => lab10.MeanHedgeError,
        Lab10Readout.HedgeErrorSpread => lab10.HedgeErrorSpread,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "A second line has no name of its own."),
    };

    /// <summary>
    /// The tooltip of <paramref name="readout"/>: the price's "Black–Scholes value at S₀." and the
    /// premium's "The model price at σₕ received for the option."; null for the rest, which the
    /// copy gives none.
    /// </summary>
    public static string? Tooltip(Lab10Readout readout, Lab10Text lab10) => readout switch
    {
        Lab10Readout.Price => lab10.PriceTooltip,
        Lab10Readout.Premium => lab10.PremiumTooltip,
        _ => null,
    };

    /// <summary>
    /// <paramref name="value"/> of <paramref name="readout"/> as the card writes it: a whole number
    /// for the paths, the step and the rebalances, years ("0.500") for the time, else 4
    /// significant digits.
    /// </summary>
    public static string Format(Lab10Readout readout, double value) =>
        IsWhole(readout) ? NumberFormat.Integer((long)Math.Round(value))
        : readout == Lab10Readout.Time ? Lab08Text.Years(value)
        : NumberFormat.Real(value);

    /// <summary><see cref="Format"/> as assistive technology reads it (DEC-57: never an "e").</summary>
    public static string FormatSpoken(Lab10Readout readout, double value, Lab10Text lab10) =>
        IsWhole(readout) ? NumberFormat.Integer((long)Math.Round(value))
        : readout == Lab10Readout.Time ? Lab08Text.Years(value)
        : NumberFormat.RealSpoken(value, lab10.Powers);

    /// <summary>
    /// The value of <paramref name="readout"/> in <paramref name="snapshot"/> under
    /// <paramref name="measure"/>; null when undefined or not shown. The Price readouts are the
    /// snapshot's pricing, vega per percentage point of σ and theta also per calendar day; the
    /// Monte Carlo readouts are null on another tab, the expected value null under Q, the theory
    /// standard error taken at the progress and null at k = 0. The Hedging readouts are null on
    /// another tab: the time, its step and the rebalances at the progress (null when disabled), the
    /// premium V₀, the reference spread at maturity, and the mean hedge error, its standard error
    /// and the spread at the prefix.
    /// </summary>
    public static double? TargetOf(Lab10Readout readout, Lab10Snapshot snapshot, Lab10Measure measure)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (TryPricingTarget(readout, snapshot.Pricing, out var priced))
        {
            return priced;
        }

        if (snapshot.Hedge is { } hedge)
        {
            return HedgeTargetOf(readout, hedge.Theory, hedge.Rebalancing, hedge.Progress, hedge);
        }

        if (snapshot.MonteCarlo is not { } monteCarlo)
        {
            return null;
        }

        var theory = monteCarlo.Theory;
        var k = monteCarlo.Progress;
        return readout switch
        {
            Lab10Readout.Paths => k,
            Lab10Readout.Estimate => Value(monteCarlo.Estimate),
            Lab10Readout.MonteCarloPrice => theory.Price,
            Lab10Readout.ExpectedUnderP => measure == Lab10Measure.P ? theory.Expected : null,
            Lab10Readout.StandardError => Value(monteCarlo.StandardError),
            Lab10Readout.TheoryStandardError => k >= 1 ? theory.StandardErrorAt(k) : null,
            Lab10Readout.Error => Value(monteCarlo.Error),
            Lab10Readout.ErrorInStandardErrors => Value(monteCarlo.ErrorInStandardErrors),
            _ => null,
        };
    }

    /// <summary>
    /// Why <paramref name="readout"/> is undefined in <paramref name="snapshot"/>, as its tooltip
    /// reads (<see cref="Lab10Text.ForUndefined"/>): "Needs T &gt; 0 and σ &gt; 0." for the Greeks at
    /// T = 0 or σ = 0; "Needs at least 1 path." for the estimate, the error and the theory
    /// standard error at k = 0; "Needs at least 2 paths." for the standard error and the error in
    /// standard errors below 2, and the payoffs' no-spread sentence for the latter when every path
    /// pays the same. On Hedging, "Needs T &gt; 0 and σ &gt; 0." for every readout but the premium
    /// when the tab is disabled, and "Needs at least 2 paths." for the standard error and the
    /// spread at M = 1. Null when it has a value or is not shown.
    /// </summary>
    public static string? ReasonOf(Lab10Readout readout, Lab10Snapshot snapshot, Lab10Text lab10)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (PricingEstimateOf(readout, snapshot.Pricing) is { } greek)
        {
            return Why(greek, lab10);
        }

        if (snapshot.Hedge is { } hedge)
        {
            return readout switch
            {
                Lab10Readout.Time or Lab10Readout.Step or Lab10Readout.Rebalances =>
                    hedge.IsDisabled ? lab10.HedgingDisabledReason : null,
                Lab10Readout.MeanHedgeError => Why(hedge.MeanError, lab10),
                Lab10Readout.MeanHedgeErrorStandardError => Why(hedge.ErrorStandardError, lab10),
                Lab10Readout.HedgeErrorSpread => Why(hedge.ErrorStandardDeviation, lab10),
                Lab10Readout.ReferenceSpread => Why(hedge.Theory.ReferenceStandardDeviation(hedge.Rebalancing), lab10),
                _ => null,
            };
        }

        if (snapshot.MonteCarlo is not { } monteCarlo)
        {
            return null;
        }

        return readout switch
        {
            Lab10Readout.Estimate => Why(monteCarlo.Estimate, lab10),
            Lab10Readout.StandardError => Why(monteCarlo.StandardError, lab10),
            Lab10Readout.TheoryStandardError => monteCarlo.Progress >= 1 ? null : lab10.NeedsOnePath,
            Lab10Readout.Error => Why(monteCarlo.Error, lab10),
            Lab10Readout.ErrorInStandardErrors => Why(monteCarlo.ErrorInStandardErrors, lab10),
            _ => null,
        };
    }

    /// <summary>
    /// Whether <paramref name="readout"/> is provisional in <paramref name="snapshot"/> (DEC-45): the
    /// estimate, its standard error, the error and the error in standard errors, and the mean hedge
    /// error, its standard error and the spread, while the values are taken at fewer paths or steps
    /// than the progress, and only when defined (DEC-317).
    /// </summary>
    public static bool IsProvisionalIn(Lab10Readout readout, Lab10Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return IsEmpirical(readout) && snapshot.IsProvisional
            && TargetOf(readout, snapshot, Lab10Measure.Q) is not null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> can ever be shown provisional (DEC-45): the readouts
    /// reserve the width of its "≈" (UX-41). These are also the readouts that depend on the draws
    /// (DEC-54).
    /// </summary>
    public static bool CanBeProvisional(Lab10Readout readout) => IsEmpirical(readout);

    private static bool IsEmpirical(Lab10Readout readout) => readout
        is Lab10Readout.Estimate
        or Lab10Readout.StandardError
        or Lab10Readout.Error
        or Lab10Readout.ErrorInStandardErrors
        or Lab10Readout.MeanHedgeError
        or Lab10Readout.MeanHedgeErrorStandardError
        or Lab10Readout.HedgeErrorSpread;

    private static bool IsWhole(Lab10Readout readout) =>
        readout is Lab10Readout.Paths or Lab10Readout.Step or Lab10Readout.Rebalances;

    // A Hedging readout's value at progress k under theory, the empirical ones from hedge (null
    // above the level, where nothing is computed); null for every other readout. The time, its
    // step and the rebalances are null when the tab is disabled.
    private static double? HedgeTargetOf(
        Lab10Readout readout, Lab10HedgeTheory theory, Lab10Rebalancing rebalancing, int k, Lab10HedgeSnapshot? hedge) =>
        readout switch
        {
            Lab10Readout.Time when !theory.IsDisabled => hedge is { IsProvisional: false } ? hedge.Time : k * theory.TimeStep,
            Lab10Readout.Step when !theory.IsDisabled => k,
            Lab10Readout.Rebalances when !theory.IsDisabled =>
                Math.Min((k / Lab10.StepsBetween(rebalancing)) + 1, theory.RebalancesOf(rebalancing)),
            Lab10Readout.Premium => theory.InitialValue,
            Lab10Readout.ReferenceSpread => Value(theory.ReferenceStandardDeviation(rebalancing)),
            Lab10Readout.MeanHedgeError when hedge is not null => Value(hedge.MeanError),
            Lab10Readout.MeanHedgeErrorStandardError when hedge is not null => Value(hedge.ErrorStandardError),
            Lab10Readout.HedgeErrorSpread when hedge is not null => Value(hedge.ErrorStandardDeviation),
            _ => null,
        };

    // A Price readout's value from the pricing (null while undefined); false for every other readout.
    private static bool TryPricingTarget(Lab10Readout readout, Lab10Pricing pricing, out double? value)
    {
        value = readout switch
        {
            Lab10Readout.Price => pricing.Price,
            Lab10Readout.Delta => Value(pricing.Delta),
            Lab10Readout.Gamma => Value(pricing.Gamma),
            Lab10Readout.Vega => Value(pricing.Vega) / Lab10Controls.PercentScale,
            Lab10Readout.Theta => Value(pricing.Theta),
            Lab10Readout.ThetaPerDay => Value(pricing.Theta) / DaysPerYear,
            Lab10Readout.ParityLeft => pricing.ParityLeft,
            Lab10Readout.ParityRight => pricing.ParityRight,
            Lab10Readout.ParityDifference => pricing.ParityDifference,
            _ => null,
        };

        return readout <= Lab10Readout.ParityDifference;
    }

    // The Greek a Price readout shows; null for every other readout.
    private static Estimate? PricingEstimateOf(Lab10Readout readout, Lab10Pricing pricing) => readout switch
    {
        Lab10Readout.Delta => pricing.Delta,
        Lab10Readout.Gamma => pricing.Gamma,
        Lab10Readout.Vega => pricing.Vega,
        Lab10Readout.Theta or Lab10Readout.ThetaPerDay => pricing.Theta,
        _ => null,
    };

    private static double? AboveLevelTargetOf(
        Lab10Readout readout,
        Lab10Parameters parameters,
        Lab10Pricing pricing,
        Lab10MonteCarloTheory theory,
        Lab10HedgeTheory? hedge,
        int progress)
    {
        if (TryPricingTarget(readout, pricing, out var priced))
        {
            return priced;
        }

        if (hedge is not null)
        {
            return HedgeTargetOf(readout, hedge, parameters.Rebalancing, progress, null);
        }

        if (parameters.Tab != Lab10Tab.MonteCarlo)
        {
            return null;
        }

        return readout switch
        {
            Lab10Readout.Paths => progress,
            Lab10Readout.MonteCarloPrice => theory.Price,
            Lab10Readout.ExpectedUnderP => parameters.Measure == Lab10Measure.P ? theory.Expected : null,
            Lab10Readout.TheoryStandardError => progress >= 1 ? theory.StandardErrorAt(progress) : null,
            _ => null,
        };
    }

    // An empirical readout's reason above the level: one that holds whatever the draws (no path at
    // k = 0, then a single path for the standard error and z; on Hedging a disabled tab, then a
    // single path for the standard error and the spread) before DEC-54's shared reason.
    private static string? AboveLevelReasonOf(
        Lab10Readout readout,
        Lab10Parameters parameters,
        Lab10Pricing pricing,
        Lab10HedgeTheory? hedge,
        int progress,
        bool computing, LabText text, Lab10Text lab10)
    {
        if (PricingEstimateOf(readout, pricing) is { } greek)
        {
            return Why(greek, lab10);
        }

        if (hedge is not null)
        {
            var empirical = IsEmpirical(readout);
            if (!empirical && readout is not (Lab10Readout.Time or Lab10Readout.Step or Lab10Readout.Rebalances
                    or Lab10Readout.ReferenceSpread))
            {
                return null;
            }

            if (hedge.IsDisabled || !empirical)
            {
                return hedge.IsDisabled ? lab10.HedgingDisabledReason : null;
            }

            if (readout != Lab10Readout.MeanHedgeError && parameters.HedgePaths < 2)
            {
                return lab10.NeedsTwoPaths;
            }

            return computing ? text.Computing : text.AboveLevelReason;
        }

        if (parameters.Tab != Lab10Tab.MonteCarlo)
        {
            return null;
        }

        if (readout == Lab10Readout.TheoryStandardError)
        {
            return progress >= 1 ? null : lab10.NeedsOnePath;
        }

        if (!IsEmpirical(readout))
        {
            return null;
        }

        var needsTwo = readout is Lab10Readout.StandardError or Lab10Readout.ErrorInStandardErrors;
        if (progress == 0)
        {
            return needsTwo ? lab10.NeedsTwoPaths : lab10.NeedsOnePath;
        }

        if (needsTwo && progress < 2)
        {
            return lab10.NeedsTwoPaths;
        }

        return computing ? text.Computing : text.AboveLevelReason;
    }

    // Checks the progress against the tab's maximum - N on Monte Carlo, n on Hedging (0 when
    // disabled), 1 on Price - and returns the Hedging theory on Hedging, null on the other tabs.
    private static Lab10HedgeTheory? CheckAboveLevel(Lab10Parameters parameters, int progress)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var hedge = parameters.Tab == Lab10Tab.Hedging ? Lab10HedgeTheory.For(parameters) : null;
        var max = parameters.Tab switch
        {
            Lab10Tab.MonteCarlo => parameters.Paths,
            Lab10Tab.Hedging => hedge!.Steps,
            _ => 1,
        };

        if (progress < 0 || progress > max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..N, or 0..n on Hedging.");
        }

        return hedge;
    }

    private void Remember(Lab10Parameters parameters, Lab10HedgeTheory? hedge)
    {
        Tab = parameters.Tab;
        Measure = parameters.Measure;
        TotalPaths = parameters.Paths;
        Maturity = parameters.Maturity;
        TotalSteps = hedge?.Steps ?? 0;
        TotalRebalances = hedge?.RebalancesOf(parameters.Rebalancing) ?? 0;
    }

    private static string? Why(Estimate estimate, Lab10Text lab10) => estimate.Reason is { } reason ? lab10.ForUndefined(reason) : null;

    private static double? Value(Estimate estimate) => estimate.IsDefined ? estimate.Value : null;
}

/// <summary>
/// What one LAB10 readout shows: its value - null when undefined -, whether it is provisional and,
/// while undefined, why, taken together so a mark or a reason never changes in a different render
/// from its value.
/// </summary>
/// <param name="Value">The value shown; null when undefined.</param>
/// <param name="IsProvisional">Whether it is shown provisional ("≈", muted); never for an undefined value.</param>
/// <param name="Reason">Why it shows "—"; null while it has a value.</param>
public readonly record struct Lab10ReadoutValue(double? Value, bool IsProvisional, string? Reason);
