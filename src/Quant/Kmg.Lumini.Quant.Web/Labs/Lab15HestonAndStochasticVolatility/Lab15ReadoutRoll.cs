using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One number of LAB15's readouts: on Smile (spec Q-069 copy, *Readouts*; rule 7) the at-the-money
/// implied volatility at T, the skew at T, and the two sides of the Feller condition; on Paths
/// (spec Q-070 copy, *Paths readouts*) the Monte Carlo check price at K with its standard error, the
/// semi-closed-form price at K, the error in standard errors and the share of paths whose variance
/// reached 0, then the same Feller sides.
/// </summary>
public enum Lab15Readout
{
    /// <summary>The implied volatility at K = S0 and T, shown in percent.</summary>
    AtmVolatility,

    /// <summary>The skew at T, IV(0.9 S0) - IV(1.1 S0), shown in signed percentage points.</summary>
    Skew,

    /// <summary>The left side of the Feller condition, 2 kappa theta.</summary>
    FellerLeft,

    /// <summary>The right side of the Feller condition, xi^2.</summary>
    FellerRight,

    /// <summary>The Monte Carlo price of the check call at K (Paths), shown with its standard error.</summary>
    MonteCarloPrice,

    /// <summary>The standard error of the Monte Carlo price (Paths), shown after "± SE".</summary>
    StandardError,

    /// <summary>The semi-closed-form price of the check call at K (Paths), with no error bar (FIN-05).</summary>
    SemiClosedPrice,

    /// <summary>The unsigned error of the Monte Carlo price in standard errors (Paths).</summary>
    ErrorInStandardErrors,

    /// <summary>The share of the paths whose variance reached 0 (Paths), shown in percent.</summary>
    ZeroShare,
}

/// <summary>
/// One entry of LAB15's phone strip (Smile, rule 7: ATM, skew, Feller; Paths: Monte Carlo ± SE,
/// semi-closed form, zero share): its label and the readout it shows. The Feller entry has no
/// label: its value is the Feller line, which names itself.
/// </summary>
/// <param name="Label">The strip's label, the readout's name; null for the Feller entry.</param>
/// <param name="Readout">The readout shown; for the Feller entry <see cref="Lab15Readout.FellerLeft"/>, standing for the Feller line.</param>
public sealed record Lab15StripEntry(string? Label, Lab15Readout Readout);

/// <summary>
/// LAB15's readouts rolling together (spec Q-069 copy, *Readouts*; spec Q-070 copy, *Paths
/// readouts*; rules 5 and 7; DEC-45), as <see cref="Lab12ReadoutRoll"/>: one
/// <see cref="ReadoutTween"/> per <see cref="Lab15Readout"/>, each with its provisional mark and,
/// while undefined, the reason its "—" shows (<see cref="Lab15Text.ForUndefined"/>). The Feller
/// condition and the semi-closed-form price come from the snapshot's theory, so they are current at
/// every progress; the skew comes from the snapshot's smile and, as LAB11's staged readouts, keeps
/// its last value marked provisional while the smile of a Smile snapshot is not complete (rule 1).
/// The at-the-money volatility comes from the theory and holds on the skew's condition (spec Q-071,
/// rule 14; DEC-590): while a Smile snapshot has no smile it keeps its last value, marked
/// provisional, and reads nothing from the theory. The Paths readouts are set only on Paths: the Monte
/// Carlo price, its standard error, the error in standard errors and the zero share at the
/// snapshot's prefix, provisional while it is below the progress (DEC-317), as LAB10's Monte Carlo
/// readouts; the semi-closed form carries no error bar and, when its truncation bound shows at the
/// price's precision, a muted quadrature line (DEC-588). Above the work-warning level before
/// anything is computed (DEC-54, <see cref="AboveLevel"/>) the draw-dependent Paths readouts show
/// "—" while the semi-closed form and the Feller readout are shown. The Feller readout is never a
/// warning and clamps nothing (rule 5). The block carries the Q badge on both tabs, the Feller
/// readout none of its own (rule 4; Q-069 P4). Plain C#: time comes in as the frame timestamp.
/// </summary>
public sealed class Lab15ReadoutRoll
{
    /// <summary>The badge of the readouts block on both tabs (FIN-03, rule 4): risk-neutral pricing.</summary>
    public const LabMeasure Badge = LabMeasure.Q;

    private static readonly Lab15Readout[] Readouts = Enum.GetValues<Lab15Readout>();

    private static readonly Lab15Readout[] SmileReadouts =
        [Lab15Readout.AtmVolatility, Lab15Readout.Skew, Lab15Readout.FellerLeft, Lab15Readout.FellerRight];

    private static readonly Lab15Readout[] PathsReadouts =
    [
        Lab15Readout.MonteCarloPrice, Lab15Readout.StandardError, Lab15Readout.SemiClosedPrice,
        Lab15Readout.ErrorInStandardErrors, Lab15Readout.ZeroShare, Lab15Readout.FellerLeft, Lab15Readout.FellerRight,
    ];

    private readonly ReadoutTween[] _tweens;
    private readonly bool[] _provisional;
    private readonly string?[] _reasons;
    private readonly Lab15Text _lab15;

    /// <summary>
    /// Readouts showing <paramref name="snapshot"/>, not rolling. A readout held while the smile is
    /// not ready (the skew and the at-the-money volatility) has no value yet, no mark and no reason
    /// while a Smile snapshot has no smile.
    /// </summary>
    public Lab15ReadoutRoll(Lab15Snapshot snapshot, Lab15Text lab15)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _lab15 = lab15 ?? throw new ArgumentNullException(nameof(lab15));
        _tweens = Readouts.Select(readout => new ReadoutTween(TargetOf(readout, snapshot))).ToArray();
        _provisional = Readouts.Select(readout => !IsHeldWithSmile(readout) && IsProvisionalIn(readout, snapshot)).ToArray();
        _reasons = Readouts.Select(readout => ReasonOf(readout, snapshot, _lab15)).ToArray();
        Remember(snapshot.Tab, snapshot.Theory);
    }

    private Lab15ReadoutRoll(Lab15Parameters parameters, Lab15Theory theory, bool computing, LabText text, Lab15Text lab15)
    {
        _lab15 = lab15 ?? throw new ArgumentNullException(nameof(lab15));
        _tweens = Readouts.Select(readout => new ReadoutTween(AboveLevelTargetOf(readout, theory))).ToArray();
        _provisional = new bool[Readouts.Length];
        _reasons = Readouts.Select(readout => AboveLevelReasonOf(readout, theory, computing, text, _lab15)).ToArray();
        Remember(parameters.Tab, theory);
    }

    /// <summary>
    /// Readouts on Paths in the DEC-54 state for <paramref name="parameters"/>, with no run and no
    /// path computed, not rolling: the semi-closed-form price, its quadrature line and the Feller
    /// readout show their values; the Monte Carlo price, its standard error, the error in standard
    /// errors and the zero share show "—" with "Too many draws to compute in advance.", or
    /// "Computing…" when <paramref name="computing"/>. Nothing is marked provisional.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="parameters"/> are not on Paths, the only tab with a work-warning level.</exception>
    public static Lab15ReadoutRoll AboveLevel(Lab15Parameters parameters, LabText text, Lab15Text lab15, bool computing = false)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new Lab15ReadoutRoll(parameters, CheckAboveLevel(parameters), computing, text, lab15);
    }

    /// <summary>
    /// The phone strip under 768 px on <paramref name="tab"/>, in order: on Smile the at-the-money
    /// volatility, the skew and the Feller line; on Paths the Monte Carlo price (shown ± SE), the
    /// semi-closed-form price and the zero share. The quadrature line is not in it (DEC-588).
    /// </summary>
    public static IReadOnlyList<Lab15StripEntry> PhoneStrip(Lab15Tab tab, Lab15Text lab15)
    {
        ArgumentNullException.ThrowIfNull(lab15);
        return tab == Lab15Tab.Paths
            ?
            [
                new(lab15.MonteCarloPrice, Lab15Readout.MonteCarloPrice),
                new(lab15.SemiClosedPrice, Lab15Readout.SemiClosedPrice),
                new(lab15.ZeroShare, Lab15Readout.ZeroShare),
            ]
            :
            [
                new(lab15.AtmVolatility, Lab15Readout.AtmVolatility),
                new(lab15.Skew, Lab15Readout.Skew),
                new(null, Lab15Readout.FellerLeft),
            ];
    }

    /// <summary>
    /// The readouts <paramref name="tab"/> shows, in order: on Smile the at-the-money volatility,
    /// the skew and the Feller sides; on Paths the Monte Carlo price and its standard error, the
    /// semi-closed-form price, the error in standard errors, the zero share and the Feller sides,
    /// all in the one block under <see cref="Badge"/>.
    /// </summary>
    public static IReadOnlyList<Lab15Readout> ReadoutsOf(Lab15Tab tab) => tab == Lab15Tab.Paths ? PathsReadouts : SmileReadouts;

    /// <summary>The tab of the shown state.</summary>
    public Lab15Tab Tab { get; private set; }

    /// <summary>Whether the Feller condition 2κθ ≥ ξ² holds in the shown state.</summary>
    public bool FellerHolds { get; private set; }

    /// <summary>The Feller readout's line of the shown state: "Feller condition holds" or "Feller condition violated: variance can reach 0".</summary>
    public string FellerLine => _lab15.FellerLine(FellerHolds);

    /// <summary>
    /// The muted line under the semi-closed-form price of the shown state, "Quadrature error at most
    /// {E}" (DEC-588); null on Smile and while the bound does not show at the price's precision.
    /// </summary>
    public string? QuadratureLine { get; private set; }

    /// <summary>
    /// Moves every readout to <paramref name="snapshot"/>'s value at <paramref name="timestampMs"/>
    /// and sets its provisional mark and its reason in the same call (DEC-45). While a Smile
    /// snapshot has no smile the skew and the at-the-money volatility keep their targets and their
    /// reasons, reading nothing from the snapshot, and are marked provisional while they have a
    /// value (spec Q-071, rule 14); the first snapshot with a smile clears the mark. A Paths readout
    /// is marked while the snapshot's prefix is below its progress and the readout has a value.
    /// </summary>
    public void Set(Lab15Snapshot snapshot, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        foreach (var readout in Readouts)
        {
            var i = (int)readout;
            if (IsHeldWithSmile(readout) && IsProvisionalIn(readout, snapshot))
            {
                _provisional[i] = _tweens[i].Target is not null;
                continue;
            }

            _tweens[i].Set(TargetOf(readout, snapshot), timestampMs, change, reducedMotion);
            _provisional[i] = IsProvisionalIn(readout, snapshot);
            _reasons[i] = ReasonOf(readout, snapshot, _lab15);
        }

        Remember(snapshot.Tab, snapshot.Theory);
    }

    /// <summary>
    /// Moves every readout to the DEC-54 state of <see cref="AboveLevel"/> for
    /// <paramref name="parameters"/> at <paramref name="timestampMs"/>; every mark clears.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="parameters"/> are not on Paths.</exception>
    public void SetAboveLevel(
        Lab15Parameters parameters, bool computing, LabText text, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(text);
        var theory = CheckAboveLevel(parameters);
        foreach (var readout in Readouts)
        {
            var i = (int)readout;
            _tweens[i].Set(AboveLevelTargetOf(readout, theory), timestampMs, change, reducedMotion);
            _provisional[i] = false;
            _reasons[i] = AboveLevelReasonOf(readout, theory, computing, text, _lab15);
        }

        Remember(parameters.Tab, theory);
    }

    /// <summary>The final value of <paramref name="readout"/>, as the engine gives it (a fraction for the volatilities and the zero share); null when undefined or not shown.</summary>
    public double? Target(Lab15Readout readout) => _tweens[(int)readout].Target;

    /// <summary>The value <paramref name="readout"/> shows at <paramref name="timestampMs"/>; null when undefined.</summary>
    public double? ValueAt(Lab15Readout readout, double timestampMs) => _tweens[(int)readout].ValueAt(timestampMs);

    /// <summary>
    /// Whether <paramref name="readout"/> is shown provisional ("≈", muted; DEC-45): the skew and
    /// the at-the-money volatility while the smile is held, a draw-dependent Paths readout while taken at fewer paths than the
    /// progress; never while undefined.
    /// </summary>
    public bool IsProvisional(Lab15Readout readout) => _provisional[(int)readout];

    /// <summary>Why <paramref name="readout"/> shows "—", as its tooltip reads; null while it has a value.</summary>
    public string? Reason(Lab15Readout readout) => _reasons[(int)readout];

    /// <summary>
    /// What <paramref name="readout"/> shows at <paramref name="timestampMs"/>: its value, its
    /// provisional mark and its reason together, all from the same set.
    /// </summary>
    public Lab15ReadoutValue Shown(Lab15Readout readout, double timestampMs) =>
        new(ValueAt(readout, timestampMs), IsProvisional(readout), Reason(readout));

    /// <summary>Whether any readout still rolls at <paramref name="timestampMs"/>.</summary>
    public bool IsRolling(double timestampMs) => _tweens.Any(tween => tween.IsRolling(timestampMs));

    /// <summary>The Feller comparison at <paramref name="timestampMs"/>: "2κθ = {a} vs ξ² = {b}".</summary>
    public string FellerComparison(double timestampMs) => _lab15.FellerComparison(
        Format(Lab15Readout.FellerLeft, ValueAt(Lab15Readout.FellerLeft, timestampMs) ?? double.NaN),
        Format(Lab15Readout.FellerRight, ValueAt(Lab15Readout.FellerRight, timestampMs) ?? double.NaN));

    /// <summary>The Feller comparison with its final values as assistive technology reads them (DEC-57).</summary>
    public string FellerComparisonSpoken => _lab15.FellerComparison(
        FormatSpoken(Lab15Readout.FellerLeft, Target(Lab15Readout.FellerLeft) ?? double.NaN, _lab15),
        FormatSpoken(Lab15Readout.FellerRight, Target(Lab15Readout.FellerRight) ?? double.NaN, _lab15));

    /// <summary>The name of <paramref name="readout"/> (the copies' *Readouts* and *Paths readouts*); the standard error's is "± SE".</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is a side of the Feller condition, shown in its comparison.</exception>
    public static string Name(Lab15Readout readout, Lab15Text lab15)
    {
        ArgumentNullException.ThrowIfNull(lab15);
        return readout switch
        {
            Lab15Readout.AtmVolatility => lab15.AtmVolatility,
            Lab15Readout.Skew => lab15.Skew,
            Lab15Readout.MonteCarloPrice => lab15.MonteCarloPrice,
            Lab15Readout.StandardError => lab15.PlusMinusStandardError,
            Lab15Readout.SemiClosedPrice => lab15.SemiClosedPrice,
            Lab15Readout.ErrorInStandardErrors => lab15.ErrorInStandardErrors,
            Lab15Readout.ZeroShare => lab15.ZeroShare,
            _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "A side of the Feller condition has no name of its own."),
        };
    }

    /// <summary>
    /// The tooltip of <paramref name="readout"/>'s name (the copy's *Readout tooltips*): the four
    /// Paths readouts' own; null for the standard error, which the Monte Carlo price's covers, and
    /// for the Smile readouts, which the copy gives none.
    /// </summary>
    public static string? Tooltip(Lab15Readout readout, Lab15Text lab15)
    {
        ArgumentNullException.ThrowIfNull(lab15);
        return readout switch
        {
            Lab15Readout.MonteCarloPrice => lab15.MonteCarloPriceTooltip,
            Lab15Readout.SemiClosedPrice => lab15.SemiClosedPriceTooltip,
            Lab15Readout.ErrorInStandardErrors => lab15.ErrorInStandardErrorsTooltip,
            Lab15Readout.ZeroShare => lab15.ZeroShareTooltip,
            _ => null,
        };
    }

    /// <summary>The unit after the value of <paramref name="readout"/>: "%" for the volatility and the zero share, "pp" for the skew; null for the rest.</summary>
    public static string? Unit(Lab15Readout readout, Lab15Text lab15) => readout switch
    {
        Lab15Readout.AtmVolatility or Lab15Readout.ZeroShare => Lab15Controls.PercentUnit,
        Lab15Readout.Skew => lab15.SkewUnit,
        _ => null,
    };

    /// <summary>
    /// <paramref name="value"/> of <paramref name="readout"/> as the card writes it, 4 significant
    /// digits: the volatility and the zero share in percent, the skew in percentage points with its
    /// sign ("−" when negative), the rest as they are.
    /// </summary>
    public static string Format(Lab15Readout readout, double value) => NumberFormat.Real(Displayed(readout, value));

    /// <summary><see cref="Format"/> as assistive technology reads it (DEC-57: never an "e").</summary>
    public static string FormatSpoken(Lab15Readout readout, double value, Lab15Text lab15)
    {
        ArgumentNullException.ThrowIfNull(lab15);
        return NumberFormat.RealSpoken(Displayed(readout, value), lab15.Powers);
    }

    /// <summary>
    /// The quadrature line under a semi-closed-form price of <paramref name="price"/> whose
    /// truncation bound is <paramref name="bound"/> (DEC-588): "Quadrature error at most {E}", E in
    /// the price readout's format; null when the bound is 0 or rounds to 0 at the last digit the
    /// price readout shows.
    /// </summary>
    public static string? QuadratureLineOf(double price, double bound, Lab15Text lab15)
    {
        ArgumentNullException.ThrowIfNull(lab15);
        if (!(bound > 0))
        {
            return null;
        }

        var resolution = ResolutionOf(price);
        if (resolution > 0 && Math.Round(bound / resolution, MidpointRounding.AwayFromZero) < 1)
        {
            return null;
        }

        return lab15.QuadratureBound(Format(Lab15Readout.SemiClosedPrice, bound));
    }

    /// <summary>
    /// The value of <paramref name="readout"/> in <paramref name="snapshot"/>; null when undefined,
    /// for the skew while the snapshot has no smile, for the at-the-money volatility while a Smile
    /// snapshot has no smile (read nothing from the theory then; spec Q-071, rule 14), and for a
    /// Paths readout on Smile. The at-the-money volatility, the Feller sides and the
    /// semi-closed-form price from the theory; the skew from the smile; the Monte Carlo price, its
    /// standard error, the error in standard errors and the zero share from the Paths values at the
    /// prefix.
    /// </summary>
    public static double? TargetOf(Lab15Readout readout, Lab15Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var paths = snapshot.Paths;
        return readout switch
        {
            Lab15Readout.AtmVolatility => IsSmileHeld(snapshot) ? null : Value(snapshot.Theory.AtmVolatility),
            Lab15Readout.Skew => snapshot.Smile is { } smile ? Value(smile.Skew) : null,
            Lab15Readout.FellerLeft => snapshot.Theory.FellerLeft,
            Lab15Readout.FellerRight => snapshot.Theory.FellerRight,
            Lab15Readout.MonteCarloPrice => paths is null ? null : Value(paths.CheckEstimate),
            Lab15Readout.StandardError => paths is null ? null : Value(paths.CheckStandardError),
            Lab15Readout.SemiClosedPrice => paths is null ? null : snapshot.Theory.CheckPrice,
            Lab15Readout.ErrorInStandardErrors => paths is null ? null : Value(paths.CheckErrorInStandardErrors),
            Lab15Readout.ZeroShare => paths is null ? null : Value(paths.ZeroVarianceShare),
            _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, null),
        };
    }

    /// <summary>
    /// Why <paramref name="readout"/> is undefined in <paramref name="snapshot"/>, as its tooltip
    /// reads: "No implied volatility for this price." for an undefined volatility or skew; on Paths
    /// "Needs at least 1 path." for the Monte Carlo price and the zero share at 0 paths, "Needs at
    /// least 2 paths." for the standard error and the error in standard errors below 2, and the
    /// payoffs' no-spread sentence for the latter when every path pays the same. Null when it has a
    /// value, for the skew while the snapshot has no smile, for the at-the-money volatility while a
    /// Smile snapshot has no smile, and for a Paths readout on Smile.
    /// </summary>
    public static string? ReasonOf(Lab15Readout readout, Lab15Snapshot snapshot, Lab15Text lab15)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(lab15);
        var paths = snapshot.Paths;
        return readout switch
        {
            Lab15Readout.AtmVolatility => IsSmileHeld(snapshot) ? null : Why(snapshot.Theory.AtmVolatility, lab15),
            Lab15Readout.Skew => snapshot.Smile is { } smile ? Why(smile.Skew, lab15) : null,
            Lab15Readout.MonteCarloPrice => paths is null ? null : Why(paths.CheckEstimate, lab15),
            Lab15Readout.StandardError => paths is null ? null : Why(paths.CheckStandardError, lab15),
            Lab15Readout.ErrorInStandardErrors => paths is null ? null : Why(paths.CheckErrorInStandardErrors, lab15),
            Lab15Readout.ZeroShare => paths is null ? null : Why(paths.ZeroVarianceShare, lab15),
            _ => null,
        };
    }

    /// <summary>
    /// Whether <paramref name="readout"/> is provisional in <paramref name="snapshot"/>: the skew
    /// and the at-the-money volatility while a Smile snapshot has no smile, when <see cref="Set"/>
    /// holds their last values (rule 1; spec Q-071, rule 14); a draw-dependent Paths readout while
    /// the snapshot's prefix is below its progress and the readout has a value (DEC-317).
    /// </summary>
    public static bool IsProvisionalIn(Lab15Readout readout, Lab15Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (IsHeldWithSmile(readout))
        {
            return IsSmileHeld(snapshot);
        }

        return IsDrawDependent(readout) && snapshot.IsProvisional && TargetOf(readout, snapshot) is not null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> can ever be shown provisional (DEC-45), so the readouts
    /// and the phone strip reserve the width of its "≈" (UX-41): the skew and the at-the-money
    /// volatility, held while the smile is not ready, and the Paths readouts that depend on the draws.
    /// </summary>
    public static bool CanBeProvisional(Lab15Readout readout) => IsHeldWithSmile(readout) || IsDrawDependent(readout);

    // The Smile readouts that keep their last value while the smile is not ready (spec Q-071, rule 14).
    private static bool IsHeldWithSmile(Lab15Readout readout) => readout is Lab15Readout.Skew or Lab15Readout.AtmVolatility;

    // A Smile snapshot whose smile is not computed yet: the held readouts keep their last values.
    private static bool IsSmileHeld(Lab15Snapshot snapshot) => snapshot.Tab == Lab15Tab.Smile && snapshot.Smile is null;

    // The Paths readouts taken over the paths, as opposed to the theory's.
    private static bool IsDrawDependent(Lab15Readout readout) => readout
        is Lab15Readout.MonteCarloPrice
        or Lab15Readout.StandardError
        or Lab15Readout.ErrorInStandardErrors
        or Lab15Readout.ZeroShare;

    // The DEC-54 state on Paths: the theory's readouts, nothing taken over the paths.
    private static double? AboveLevelTargetOf(Lab15Readout readout, Lab15Theory theory) => readout switch
    {
        Lab15Readout.AtmVolatility => Value(theory.AtmVolatility),
        Lab15Readout.FellerLeft => theory.FellerLeft,
        Lab15Readout.FellerRight => theory.FellerRight,
        Lab15Readout.SemiClosedPrice => theory.CheckPrice,
        _ => null,
    };

    private static string? AboveLevelReasonOf(Lab15Readout readout, Lab15Theory theory, bool computing, LabText text, Lab15Text lab15) =>
        readout == Lab15Readout.AtmVolatility ? Why(theory.AtmVolatility, lab15)
        : IsDrawDependent(readout) ? (computing ? text.Computing : text.AboveLevelReason)
        : null;

    private static Lab15Theory CheckAboveLevel(Lab15Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (parameters.Tab != Lab15Tab.Paths)
        {
            throw new ArgumentException("Only the Paths tab has a work-warning level (DEC-54).", nameof(parameters));
        }

        return Lab15Theory.For(parameters);
    }

    private void Remember(Lab15Tab tab, Lab15Theory theory)
    {
        Tab = tab;
        FellerHolds = theory.FellerHolds;
        QuadratureLine = tab == Lab15Tab.Paths ? QuadratureLineOf(theory.CheckPrice, theory.CheckTruncationBound, _lab15) : null;
    }

    // The place value of the last of the 4 significant digits the price readout shows; 0 for a
    // price of 0 or not finite, where every positive bound shows.
    private static double ResolutionOf(double price)
    {
        var magnitude = Math.Abs(price);
        if (magnitude == 0 || !double.IsFinite(magnitude))
        {
            return 0;
        }

        var resolution = Math.Pow(10, Math.Floor(Math.Log10(magnitude)) - (NumberFormat.DefaultSignificantDigits - 1));

        // A price that rounds up to the next power of ten (9.9996 to 10.00) shows one digit fewer.
        return Math.Round(magnitude / resolution, MidpointRounding.AwayFromZero) >= Math.Pow(10, NumberFormat.DefaultSignificantDigits)
            ? resolution * 10
            : resolution;
    }

    // The value as the card shows it: the volatilities and the zero share in percent and percentage points.
    private static double Displayed(Lab15Readout readout, double value) =>
        readout is Lab15Readout.AtmVolatility or Lab15Readout.Skew or Lab15Readout.ZeroShare ? value * Lab15Controls.PercentScale : value;

    private static string? Why(Estimate estimate, Lab15Text lab15) => estimate.Reason is { } reason ? lab15.ForUndefined(reason) : null;

    private static double? Value(Estimate estimate) => estimate.IsDefined ? estimate.Value : null;
}

/// <summary>
/// What one LAB15 readout shows: its value - null when undefined -, whether it is provisional and,
/// while undefined, why, taken together so a mark or a reason never changes in a different render
/// from its value.
/// </summary>
/// <param name="Value">The value shown; null when undefined.</param>
/// <param name="IsProvisional">Whether it is shown provisional ("≈", muted); never for an undefined value.</param>
/// <param name="Reason">Why it shows "—"; null while it has a value.</param>
public readonly record struct Lab15ReadoutValue(double? Value, bool IsProvisional, string? Reason);
