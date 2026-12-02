using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One number of LAB12's readouts (spec Q-040 copy, *Readouts*): the largest node error with its
/// strike count, the largest interpolated error, the K* group and the Monte Carlo price at the
/// money against the formula; second lines and the ± part are numbers of their own.
/// </summary>
public enum Lab12Readout
{
    /// <summary>The largest |FFT - formula| over the grid strikes in the accuracy window.</summary>
    MaxNodeError,

    /// <summary>The grid strikes in the accuracy window <c>[0.7 S0, 1.4 S0]</c> (the node error's second line).</summary>
    AccuracyStrikes,

    /// <summary>The largest |interpolated FFT - formula| over the 141 accuracy strikes.</summary>
    MaxInterpolatedError,

    /// <summary>The Black-Scholes price at K*.</summary>
    KStarFormula,

    /// <summary>The interpolated FFT price at K*.</summary>
    KStarFft,

    /// <summary>The absolute difference |FFT - formula| at K*.</summary>
    KStarDifference,

    /// <summary>The Monte Carlo price at K = S0 (Q badge).</summary>
    MonteCarloAtMoney,

    /// <summary>The Monte Carlo price's 95 % half width, 1.96 standard errors (its ± part).</summary>
    MonteCarloHalfWidth,

    /// <summary>The Black-Scholes price at K = S0 the Monte Carlo price is set against.</summary>
    MonteCarloFormula,
}

/// <summary>
/// One of LAB12's four timing readouts (spec Q-043 copy, *Readouts*), after the others and without
/// the Q badge: a time measured on this device (<see cref="Lab12Timings"/>), in nanoseconds.
/// </summary>
public enum Lab12TimingReadout
{
    /// <summary>"Formula, per strike": the analytic formula per strike.</summary>
    FormulaPerStrike,

    /// <summary>"FFT, whole strip ({N} strikes)": the whole FFT strip, net of its analytic checks.</summary>
    FftStrip,

    /// <summary>"FFT, per strike": the strip over N.</summary>
    FftPerStrike,

    /// <summary>"Monte Carlo, per strike": the draw and the payoffs at seven strikes, over seven.</summary>
    MonteCarloPerStrike,
}

/// <summary>
/// One entry of LAB12's phone strip (the copy's *Phone strip*): its label, the readout it shows and
/// the readout shown after it ("FFT | formula"), if any.
/// </summary>
/// <param name="Label">The strip's label: "Max node error", "At K*: FFT | formula", "MC at S₀ | formula".</param>
/// <param name="Readout">The readout shown first.</param>
/// <param name="Against">The readout shown after a bar; null for a single value.</param>
public sealed record Lab12StripEntry(string Label, Lab12Readout Readout, Lab12Readout? Against);

/// <summary>
/// LAB12's readouts rolling together (spec Q-040 copy, *Readouts*; DEC-45), as
/// <see cref="Lab10ReadoutRoll"/>: one <see cref="ReadoutTween"/> per <see cref="Lab12Readout"/>,
/// each with its provisional mark and, while undefined, the reason its "—" shows
/// (<see cref="Lab12Text.ForUndefined"/>). The errors and the K* group come from the snapshot's
/// strip and theory and are never provisional; the Monte Carlo price and its half width come from
/// the snapshot's prefix and are provisional while it is shorter than the paths. An error value at
/// or below <see cref="ErrorFloor"/> is written "&lt; 10⁻¹²", the error chart floor's rule. The
/// block carries the Q badge (rule 4). Set either from the shown snapshot or, above the session's
/// work-warning level before anything is computed, in the DEC-54 state (<see cref="AboveLevel"/>):
/// the deterministic readouts shown, the Monte Carlo price "—" with its reason. The four timing
/// readouts (spec Q-043) are no <see cref="ReadoutTween"/>: a measured value replaces the dash at
/// once, never rolled (DEC-378), and they carry no badge; until <see cref="SetTimings"/> - in the
/// prerender and without script - each is "—" with the browser reason, then "—" with the settle
/// reason until measured. Plain C#: time comes in as the frame timestamp.
/// </summary>
public sealed class Lab12ReadoutRoll
{
    /// <summary>The error floor, 1e-12 (Q-003's absolute tolerance): an error at or below it is written "&lt; 10⁻¹²".</summary>
    public const double ErrorFloor = 1e-12;

    /// <summary>The Monte Carlo half width is 1.96 standard errors (a 95 % interval).</summary>
    public const double HalfWidthZ = 1.96;

    /// <summary>The index of K = S0 in <see cref="Lab12Theory.McStrikes"/>: <c>S0 2^((3 - 3) / 3)</c>.</summary>
    public const int AtMoneyStrikeIndex = 3;

    /// <summary>The badge of the readouts block (FIN-03, rule 4): risk-neutral pricing.</summary>
    public const LabMeasure Badge = LabMeasure.Q;

    private static readonly Lab12Readout[] Readouts = Enum.GetValues<Lab12Readout>();

    private static readonly Lab12TimingReadout[] TimingReadouts = Enum.GetValues<Lab12TimingReadout>();

    private static IReadOnlyList<Lab12StripEntry> StripOf(Lab12Text lab12) =>
    [
        new(lab12.StripMaxNodeError, Lab12Readout.MaxNodeError, null),
        new(lab12.StripKStar, Lab12Readout.KStarFft, Lab12Readout.KStarFormula),
        new(lab12.StripMonteCarlo, Lab12Readout.MonteCarloAtMoney, Lab12Readout.MonteCarloFormula),
    ];

    private readonly ReadoutTween[] _tweens;
    private readonly bool[] _provisional;
    private readonly string?[] _reasons;
    private readonly Lab12Text _lab12;

    // The timings shown, in nanoseconds, and the reason a missing one shows "—".
    private readonly double?[] _timings = new double?[TimingReadouts.Length];
    private string _timingReason;

    /// <summary>Readouts showing <paramref name="snapshot"/> of <paramref name="parameters"/>, not rolling.</summary>
    public Lab12ReadoutRoll(Lab12Snapshot snapshot, Lab12Parameters parameters, Lab12Text lab12)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        _lab12 = lab12 ?? throw new ArgumentNullException(nameof(lab12));
        _timingReason = _lab12.TimingBrowserReason;
        var strike = _lab12.IntegrandStrike(parameters);
        _tweens = Readouts.Select(readout => new ReadoutTween(TargetOf(readout, snapshot, strike))).ToArray();
        _provisional = Readouts.Select(readout => IsProvisionalIn(readout, snapshot, strike)).ToArray();
        _reasons = Readouts.Select(readout => ReasonOf(readout, snapshot, strike, _lab12)).ToArray();
        IntegrandStrike = strike;
    }

    private Lab12ReadoutRoll(Lab12Parameters parameters, Lab12Strip strip, bool computing, LabText text, Lab12Text lab12)
    {
        _lab12 = lab12 ?? throw new ArgumentNullException(nameof(lab12));
        _timingReason = _lab12.TimingBrowserReason;
        var theory = Lab12Theory.For(parameters);
        var strike = _lab12.IntegrandStrike(parameters);
        _tweens = Readouts.Select(readout => new ReadoutTween(DeterministicTargetOf(readout, strip, theory, strike))).ToArray();
        _provisional = new bool[Readouts.Length];
        _reasons = Readouts.Select(readout => AboveLevelReasonOf(readout, strip, strike, computing, text, _lab12)).ToArray();
        IntegrandStrike = strike;
    }

    /// <summary>The phone strip under 768 px, in order: the node error, K*'s FFT against the formula, the Monte Carlo at S₀ against the formula.</summary>
    public static IReadOnlyList<Lab12StripEntry> PhoneStrip(Lab12Text lab12) => StripOf(lab12);

    /// <summary>The strike K* of the shown state, the K* group's strike.</summary>
    public double IntegrandStrike { get; private set; }

    /// <summary>The K* group's heading of the shown state: "At K* = 100".</summary>
    public string KStarHeading => _lab12.AtKStar(IntegrandStrike);

    /// <summary>
    /// Readouts in the DEC-54 state for <paramref name="parameters"/> and its
    /// <paramref name="strip"/>, with no run and nothing computed, not rolling: the errors, the K*
    /// group and the formula at the money show their values; the Monte Carlo price and its half
    /// width show "—" with "Too many draws to compute in advance.", or "Computing…" when
    /// <paramref name="computing"/>. Nothing is marked provisional.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> or <paramref name="strip"/> is null.</exception>
    public static Lab12ReadoutRoll AboveLevel(Lab12Parameters parameters, Lab12Strip strip, LabText text, Lab12Text lab12, bool computing = false)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(strip);
        return new Lab12ReadoutRoll(parameters, strip, computing, text, lab12);
    }

    /// <summary>
    /// Moves every readout to <paramref name="snapshot"/>'s value at <paramref name="timestampMs"/>
    /// and sets its provisional mark and its reason in the same call (DEC-45).
    /// </summary>
    public void Set(
        Lab12Snapshot snapshot, Lab12Parameters parameters, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        var strike = _lab12.IntegrandStrike(parameters);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(TargetOf(readout, snapshot, strike), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = IsProvisionalIn(readout, snapshot, strike);
            _reasons[(int)readout] = ReasonOf(readout, snapshot, strike, _lab12);
        }

        IntegrandStrike = strike;
    }

    /// <summary>
    /// Moves every readout to the DEC-54 state of <see cref="AboveLevel"/> for
    /// <paramref name="parameters"/> and <paramref name="strip"/> at <paramref name="timestampMs"/>;
    /// every mark clears.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> or <paramref name="strip"/> is null.</exception>
    public void SetAboveLevel(
        Lab12Parameters parameters, Lab12Strip strip, bool computing, LabText text, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(strip);
        var theory = Lab12Theory.For(parameters);
        var strike = _lab12.IntegrandStrike(parameters);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(DeterministicTargetOf(readout, strip, theory, strike), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = false;
            _reasons[(int)readout] = AboveLevelReasonOf(readout, strip, strike, computing, text, _lab12);
        }

        IntegrandStrike = strike;
    }

    /// <summary>
    /// Shows <paramref name="timings"/>' four values at once, never rolled (DEC-378): in the
    /// browser, a timing not yet measured for the shown inputs shows "—" with "Measured when the
    /// view settles.".
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="timings"/> is null.</exception>
    public void SetTimings(Lab12Timings timings)
    {
        ArgumentNullException.ThrowIfNull(timings);
        _timings[(int)Lab12TimingReadout.FormulaPerStrike] = timings.FormulaPerStrike;
        _timings[(int)Lab12TimingReadout.FftStrip] = timings.FftStrip;
        _timings[(int)Lab12TimingReadout.FftPerStrike] = timings.FftPerStrike;
        _timings[(int)Lab12TimingReadout.MonteCarloPerStrike] = timings.MonteCarloPerStrike;
        _timingReason = _lab12.TimingSettleReason;
    }

    /// <summary>The time <paramref name="readout"/> shows, in nanoseconds; null while it shows "—".</summary>
    public double? Timing(Lab12TimingReadout readout) => _timings[(int)readout];

    /// <summary>
    /// Why <paramref name="readout"/> shows "—", as its tooltip reads: "Measured in your browser."
    /// before <see cref="SetTimings"/>, "Measured when the view settles." after it; null while it
    /// has a value.
    /// </summary>
    public string? TimingReason(Lab12TimingReadout readout) => _timings[(int)readout] is null ? _timingReason : null;

    /// <summary>The name of <paramref name="readout"/> for a grid of <paramref name="gridSize"/> strikes (the copy's *Readouts*).</summary>
    public static string TimingName(Lab12TimingReadout readout, long gridSize, Lab12Text lab12) => readout switch
    {
        Lab12TimingReadout.FormulaPerStrike => lab12.FormulaPerStrike,
        Lab12TimingReadout.FftStrip => lab12.FftWholeStrip(gridSize),
        Lab12TimingReadout.FftPerStrike => lab12.FftPerStrike,
        _ => lab12.MonteCarloPerStrike,
    };

    /// <summary>The tooltip of <paramref name="readout"/>: the copy's; null for a timing the copy gives none.</summary>
    public static string? TimingTooltip(Lab12TimingReadout readout, Lab12Text lab12) =>
        readout == Lab12TimingReadout.MonteCarloPerStrike ? lab12.MonteCarloPerStrikeTooltip : null;

    /// <summary>The final value of <paramref name="readout"/>; null when undefined.</summary>
    public double? Target(Lab12Readout readout) => _tweens[(int)readout].Target;

    /// <summary>The value <paramref name="readout"/> shows at <paramref name="timestampMs"/>; null when undefined.</summary>
    public double? ValueAt(Lab12Readout readout, double timestampMs) => _tweens[(int)readout].ValueAt(timestampMs);

    /// <summary>
    /// Whether <paramref name="readout"/> is shown provisional ("≈", muted; DEC-45): set with its
    /// value; only the Monte Carlo price and its half width, never while undefined.
    /// </summary>
    public bool IsProvisional(Lab12Readout readout) => _provisional[(int)readout];

    /// <summary>Why <paramref name="readout"/> shows "—", as its tooltip reads; null while it has a value.</summary>
    public string? Reason(Lab12Readout readout) => _reasons[(int)readout];

    /// <summary>
    /// What <paramref name="readout"/> shows at <paramref name="timestampMs"/>: its value, its
    /// provisional mark and its reason together, all from the same set.
    /// </summary>
    public Lab12ReadoutValue Shown(Lab12Readout readout, double timestampMs) =>
        new(ValueAt(readout, timestampMs), IsProvisional(readout), Reason(readout));

    /// <summary>Whether any readout still rolls at <paramref name="timestampMs"/>.</summary>
    public bool IsRolling(double timestampMs) => _tweens.Any(tween => tween.IsRolling(timestampMs));

    /// <summary>The node error's second line at <paramref name="timestampMs"/>: "57 strikes in 0.7–1.4 × S₀"; null while unknown.</summary>
    public string? AccuracyStrikesLine(double timestampMs) =>
        ValueAt(Lab12Readout.AccuracyStrikes, timestampMs) is { } n ? _lab12.MaxNodeErrorStrikes((long)Math.Round(n)) : null;

    /// <summary>
    /// The Monte Carlo value at <paramref name="timestampMs"/>: "{price} ± {1.96 SE}"; the price
    /// alone while the half width is undefined; null while the price is.
    /// </summary>
    public string? MonteCarloLine(double timestampMs)
    {
        if (ValueAt(Lab12Readout.MonteCarloAtMoney, timestampMs) is not { } price)
        {
            return null;
        }

        var text = Format(Lab12Readout.MonteCarloAtMoney, price);
        return ValueAt(Lab12Readout.MonteCarloHalfWidth, timestampMs) is { } halfWidth
            ? _lab12.MonteCarloValue(text, Format(Lab12Readout.MonteCarloHalfWidth, halfWidth))
            : text;
    }

    /// <summary>The name of <paramref name="readout"/> (the copy's *Readouts*).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is a second line or a ± part, which have no name of their own.</exception>
    public static string Name(Lab12Readout readout, Lab12Text lab12) => readout switch
    {
        Lab12Readout.MaxNodeError => lab12.MaxNodeError,
        Lab12Readout.MaxInterpolatedError => lab12.MaxInterpolatedError,
        Lab12Readout.KStarFormula or Lab12Readout.MonteCarloFormula => lab12.Formula,
        Lab12Readout.KStarFft => lab12.FftInterpolated,
        Lab12Readout.KStarDifference => lab12.Difference,
        Lab12Readout.MonteCarloAtMoney => lab12.MonteCarloAtMoney,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "A second line or a ± part has no name of its own."),
    };

    /// <summary>The tooltip of <paramref name="readout"/>: the copy's; null for a readout the copy gives none.</summary>
    public static string? Tooltip(Lab12Readout readout, Lab12Text lab12) => readout switch
    {
        Lab12Readout.MaxNodeError => lab12.MaxNodeErrorTooltip,
        Lab12Readout.MaxInterpolatedError => lab12.MaxInterpolatedErrorTooltip,
        Lab12Readout.MonteCarloAtMoney => lab12.MonteCarloAtMoneyTooltip,
        _ => null,
    };

    /// <summary>
    /// <paramref name="value"/> of <paramref name="readout"/> as the card writes it: a whole number
    /// for the strike count, "&lt; 10⁻¹²" for an error at or below <see cref="ErrorFloor"/>, else 4
    /// significant digits.
    /// </summary>
    public static string Format(Lab12Readout readout, double value) =>
        readout == Lab12Readout.AccuracyStrikes ? NumberFormat.Integer((long)Math.Round(value))
        : IsBelowFloor(readout, value) ? Lab12Text.BelowFloor
        : NumberFormat.Real(value);

    /// <summary><see cref="Format"/> as assistive technology reads it (DEC-57: never an "e").</summary>
    public static string FormatSpoken(Lab12Readout readout, double value, Lab12Text lab12) =>
        readout == Lab12Readout.AccuracyStrikes ? NumberFormat.Integer((long)Math.Round(value))
        : IsBelowFloor(readout, value) ? Lab12Text.BelowFloor
        : NumberFormat.RealSpoken(value, lab12.Powers);

    /// <summary>
    /// The value of <paramref name="readout"/> in <paramref name="snapshot"/> with the integrand
    /// strike <paramref name="strike"/>; null when undefined. The errors and the K* group from the
    /// strip and the theory; the Monte Carlo price at K = S0 and 1.96 times its standard error from
    /// the snapshot's prefix.
    /// </summary>
    public static double? TargetOf(Lab12Readout readout, Lab12Snapshot snapshot, double strike)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return readout switch
        {
            Lab12Readout.MonteCarloAtMoney => Value(snapshot.McPrices[AtMoneyStrikeIndex]),
            Lab12Readout.MonteCarloHalfWidth => Value(snapshot.McStandardErrors[AtMoneyStrikeIndex]) * HalfWidthZ,
            _ => DeterministicTargetOf(readout, snapshot.Strip, snapshot.Theory, strike),
        };
    }

    /// <summary>
    /// Why <paramref name="readout"/> is undefined in <paramref name="snapshot"/>, as its tooltip
    /// reads (<see cref="Lab12Text.ForUndefined"/>): "A grid price around this strike is not
    /// finite." for an error or the FFT price at K*, "Needs at least 1 path." for the Monte Carlo
    /// price at 0 paths and "Needs at least 2 paths." for its half width below 2. Null when it has
    /// a value.
    /// </summary>
    public static string? ReasonOf(Lab12Readout readout, Lab12Snapshot snapshot, double strike, Lab12Text lab12)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return readout switch
        {
            Lab12Readout.MonteCarloAtMoney => Why(snapshot.McPrices[AtMoneyStrikeIndex], lab12),
            Lab12Readout.MonteCarloHalfWidth => Why(snapshot.McStandardErrors[AtMoneyStrikeIndex], lab12),
            _ => DeterministicReasonOf(readout, snapshot.Strip, strike, lab12),
        };
    }

    /// <summary>
    /// Whether <paramref name="readout"/> is provisional in <paramref name="snapshot"/> (DEC-45): the
    /// Monte Carlo price and its half width while the values are taken at fewer paths than the
    /// paths, and only when defined.
    /// </summary>
    public static bool IsProvisionalIn(Lab12Readout readout, Lab12Snapshot snapshot, double strike)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return CanBeProvisional(readout) && snapshot.IsProvisional && TargetOf(readout, snapshot, strike) is not null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> can ever be shown provisional (DEC-45), so the readouts
    /// reserve the width of its "≈" (UX-41): the readouts that depend on the draws (DEC-54).
    /// </summary>
    public static bool CanBeProvisional(Lab12Readout readout) =>
        readout is Lab12Readout.MonteCarloAtMoney or Lab12Readout.MonteCarloHalfWidth;

    private static bool IsBelowFloor(Lab12Readout readout, double value) =>
        readout is Lab12Readout.MaxNodeError or Lab12Readout.MaxInterpolatedError or Lab12Readout.KStarDifference
        && value <= ErrorFloor;

    // A readout that does not depend on the draws, from the strip and the theory; null for the Monte
    // Carlo price and its half width.
    private static double? DeterministicTargetOf(Lab12Readout readout, Lab12Strip strip, Lab12Theory theory, double strike) =>
        readout switch
        {
            Lab12Readout.MaxNodeError => Value(strip.MaxNodeError),
            Lab12Readout.AccuracyStrikes => AccuracyStrikeCount(strip, theory.Spot),
            Lab12Readout.MaxInterpolatedError => Value(strip.MaxInterpolatedError),
            Lab12Readout.KStarFormula => theory.CallPrice(strike),
            Lab12Readout.KStarFft => Value(strip.PriceAt(strike)),
            Lab12Readout.KStarDifference => Value(strip.PriceAt(strike)) is { } fft
                ? Math.Abs(fft - theory.CallPrice(strike))
                : null,
            Lab12Readout.MonteCarloFormula => theory.CallPrice(theory.Spot),
            _ => null,
        };

    private static string? DeterministicReasonOf(Lab12Readout readout, Lab12Strip strip, double strike, Lab12Text lab12) => readout switch
    {
        Lab12Readout.MaxNodeError => Why(strip.MaxNodeError, lab12),
        Lab12Readout.MaxInterpolatedError => Why(strip.MaxInterpolatedError, lab12),
        Lab12Readout.KStarFft or Lab12Readout.KStarDifference => Why(strip.PriceAt(strike), lab12),
        _ => null,
    };

    // A readout's reason above the level: the Monte Carlo price and its half width wait for the
    // draws (the paths are at least 1 000, so no path-count reason holds in advance).
    private static string? AboveLevelReasonOf(Lab12Readout readout, Lab12Strip strip, double strike, bool computing, LabText text, Lab12Text lab12) =>
        CanBeProvisional(readout)
            ? computing ? text.Computing : text.AboveLevelReason
            : DeterministicReasonOf(readout, strip, strike, lab12);

    // The grid strikes in the accuracy window [0.7 S0, 1.4 S0], as the strip's node error counts them.
    private static int AccuracyStrikeCount(Lab12Strip strip, double spot)
    {
        var low = Lab12.AccuracyLow * spot;
        var high = Lab12.AccuracyHigh * spot;
        var count = 0;
        for (var u = strip.FirstWindowNode; u <= strip.LastWindowNode; u++)
        {
            var strike = strip.Strike(u);
            if (strike >= low && strike <= high)
            {
                count++;
            }
        }

        return count;
    }

    private static string? Why(Estimate estimate, Lab12Text lab12) => estimate.Reason is { } reason ? lab12.ForUndefined(reason) : null;

    private static double? Value(Estimate estimate) => estimate.IsDefined ? estimate.Value : null;
}

/// <summary>
/// What one LAB12 readout shows: its value - null when undefined -, whether it is provisional and,
/// while undefined, why, taken together so a mark or a reason never changes in a different render
/// from its value.
/// </summary>
/// <param name="Value">The value shown; null when undefined.</param>
/// <param name="IsProvisional">Whether it is shown provisional ("≈", muted); never for an undefined value.</param>
/// <param name="Reason">Why it shows "—"; null while it has a value.</param>
public readonly record struct Lab12ReadoutValue(double? Value, bool IsProvisional, string? Reason);
