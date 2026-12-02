using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One number of LAB11's readouts (spec Q-038, question 10; the copy's *Readouts* and *Heatmap,
/// slice and checks*): the invalid cells with their edge count, the largest error, the
/// at-the-money group on the slice, the repricing difference with its substitutions and the four
/// no-arbitrage checks with their total.
/// </summary>
public enum Lab11Readout
{
    /// <summary>The cells whose recovered status is not valid, edges included, of 2 550.</summary>
    InvalidCells,

    /// <summary>The invalid cells on the grid edge (the invalid cells' second line).</summary>
    EdgeCells,

    /// <summary>The largest absolute error over valid interior cells, as a fraction (shown in percent).</summary>
    LargestError,

    /// <summary>The true local volatility at T* and K = 101.5.</summary>
    TrueLocal,

    /// <summary>The implied volatility of the quote at T* and K = 101.5 (Q badge).</summary>
    Implied,

    /// <summary>The recovered local volatility at T* and K = 101.5.</summary>
    Recovered,

    /// <summary>The largest repricing difference over interior cells, in price units (Q badge).</summary>
    RepricingDifference,

    /// <summary>The cells the repricing took from the nearest valid cell (the repricing difference's second line).</summary>
    SubstitutedCells,

    /// <summary>The quotes outside the price bounds.</summary>
    BoundViolations,

    /// <summary>The strike-neighbour pairs that are not monotone.</summary>
    MonotonicityViolations,

    /// <summary>The strike triples that are not convex.</summary>
    ConvexityViolations,

    /// <summary>The maturity-neighbour pairs whose price falls.</summary>
    CalendarViolations,

    /// <summary>Every check's violations together (the phone strip and the announcement).</summary>
    Violations,
}

/// <summary>
/// One entry of LAB11's phone strip (the copy's *Phone strip*): its label and the readout it shows.
/// </summary>
/// <param name="Label">The strip's label: "Invalid", "Largest error", "Checks".</param>
/// <param name="Readout">The readout shown.</param>
public sealed record Lab11StripEntry(string Label, Lab11Readout Readout);

/// <summary>
/// One row of LAB11's no-arbitrage checks (the copy's *Checks*): its label, its formula tooltip and
/// the readout holding its violation count.
/// </summary>
/// <param name="Label">The row's label: "Within bounds", "Falls with strike", ...</param>
/// <param name="Formula">The formula its tooltip shows.</param>
/// <param name="Readout">The readout holding the row's violation count.</param>
public sealed record Lab11CheckRow(string Label, string Formula, Lab11Readout Readout);

/// <summary>
/// LAB11's readouts rolling together (spec Q-038, question 10; DEC-45), as
/// <see cref="Lab08ReadoutRoll"/>: one <see cref="ReadoutTween"/> per <see cref="Lab11Readout"/>,
/// each with its provisional mark and, while undefined, the reason its dash shows. Each readout
/// belongs to the run stage it is read from (<see cref="StageOf"/>): while a snapshot's stage is
/// not complete, <see cref="Set"/> keeps that readout's last value and mutes it, so a model drag
/// shows the held value as provisional until the stage completes (question 15). The
/// at-the-money group is read at the slice's quote maturity and the quote strike K = 101.5
/// (<see cref="AtTheMoneyQuoteStrikeIndex"/>), there being no grid node at K = 100. LAB11 is always
/// within its work level, so there is no above-level state. Plain C#: time comes in as the frame
/// timestamp.
/// </summary>
public sealed class Lab11ReadoutRoll
{
    /// <summary>The quote strike index of the at-the-money group, q = 17: K = 101.5, the quote strike nearest S0 = 100.</summary>
    public const int AtTheMoneyQuoteStrikeIndex = 17;

    private static readonly Lab11Readout[] Readouts = Enum.GetValues<Lab11Readout>();

    private static IReadOnlyList<Lab11StripEntry> StripOf(Lab11Text lab11) =>
    [
        new(lab11.StripInvalid, Lab11Readout.InvalidCells),
        new(lab11.StripLargestError, Lab11Readout.LargestError),
        new(lab11.StripChecks, Lab11Readout.Violations),
    ];

    private static IReadOnlyList<Lab11CheckRow> RowsOf(Lab11Text lab11) =>
    [
        new(lab11.WithinBounds, Lab11Text.WithinBoundsFormula, Lab11Readout.BoundViolations),
        new(lab11.FallsWithStrike, Lab11Text.FallsWithStrikeFormula, Lab11Readout.MonotonicityViolations),
        new(lab11.ConvexInStrike, Lab11Text.ConvexInStrikeFormula, Lab11Readout.ConvexityViolations),
        new(lab11.RisesWithMaturity, Lab11Text.RisesWithMaturityFormula, Lab11Readout.CalendarViolations),
    ];

    private readonly ReadoutTween[] _tweens;
    private readonly bool[] _provisional;
    private readonly string?[] _reasons;
    private readonly Lab11Text _lab11;

    /// <summary>
    /// Readouts showing <paramref name="snapshot"/> of <paramref name="parameters"/>, not rolling. A
    /// readout whose stage is not complete in it has no value yet, and no mark.
    /// </summary>
    public Lab11ReadoutRoll(Lab11Snapshot snapshot, Lab11Parameters parameters, Lab11Text lab11)
    {
        _lab11 = lab11 ?? throw new ArgumentNullException(nameof(lab11));
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        _tweens = Readouts.Select(readout => new ReadoutTween(
            IsComplete(readout, snapshot) ? TargetOf(readout, snapshot, parameters.SliceMaturity) : null)).ToArray();
        _provisional = new bool[Readouts.Length];
        _reasons = Readouts.Select(readout =>
            IsComplete(readout, snapshot) ? ReasonOf(readout, snapshot, parameters.SliceMaturity, _lab11) : null).ToArray();
        Remember(parameters);
    }

    /// <summary>The phone strip under 768 px, in order: "Invalid" n, "Largest error", "Checks" pass or the violation count.</summary>
    public static IReadOnlyList<Lab11StripEntry> PhoneStrip(Lab11Text lab11) => StripOf(lab11);

    /// <summary>The four no-arbitrage checks' rows, in the copy's order.</summary>
    public static IReadOnlyList<Lab11CheckRow> CheckRows(Lab11Text lab11) => RowsOf(lab11);

    /// <summary>The slice maturity T* of the shown state, in years.</summary>
    public double SliceMaturity { get; private set; }

    /// <summary>The smoothing bandwidth h of the shown state.</summary>
    public double Smoothing { get; private set; }

    /// <summary>The at-the-money group's heading at the shown T*: "At T* = 0.50, K = 101.5".</summary>
    public string GroupHeading => _lab11.AtTheMoneyGroup(SliceMaturity);

    /// <summary>The line under the checks (DEC-340): <see cref="Lab11Text.SmoothingCaption"/> when h &gt; 0, null at h = 0.</summary>
    public string? SmoothingCaption => _lab11.SmoothingCaptionFor(Smoothing);

    /// <summary>
    /// Moves every readout whose stage is complete in <paramref name="snapshot"/> to its value at
    /// <paramref name="timestampMs"/>, with its reason, and clears its mark; a readout whose stage
    /// is not complete keeps its target and its reason and is marked provisional while it has a
    /// value (DEC-45, question 15). A mark changes in the same call as its value, so the first
    /// complete snapshot clears every mark.
    /// </summary>
    public void Set(Lab11Snapshot snapshot, Lab11Parameters parameters, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        foreach (var readout in Readouts)
        {
            var i = (int)readout;
            if (!IsComplete(readout, snapshot))
            {
                _provisional[i] = _tweens[i].Target is not null;
                continue;
            }

            _tweens[i].Set(TargetOf(readout, snapshot, parameters.SliceMaturity), timestampMs, change, reducedMotion);
            _provisional[i] = false;
            _reasons[i] = ReasonOf(readout, snapshot, parameters.SliceMaturity, _lab11);
        }

        Remember(parameters);
    }

    /// <summary>The final value of <paramref name="readout"/>; null when undefined.</summary>
    public double? Target(Lab11Readout readout) => _tweens[(int)readout].Target;

    /// <summary>The value <paramref name="readout"/> shows at <paramref name="timestampMs"/>; null when undefined.</summary>
    public double? ValueAt(Lab11Readout readout, double timestampMs) => _tweens[(int)readout].ValueAt(timestampMs);

    /// <summary>
    /// Whether <paramref name="readout"/> is shown provisional (approximate mark, muted; DEC-45): its stage was
    /// not complete in the last snapshot set, so it holds an earlier value; never while undefined.
    /// </summary>
    public bool IsProvisional(Lab11Readout readout) => _provisional[(int)readout];

    /// <summary>Why <paramref name="readout"/> shows a dash, as its tooltip reads; null while it has a value.</summary>
    public string? Reason(Lab11Readout readout) => _reasons[(int)readout];

    /// <summary>
    /// What <paramref name="readout"/> shows at <paramref name="timestampMs"/>: its value, its
    /// provisional mark and its reason together, all from the same set.
    /// </summary>
    public Lab11ReadoutValue Shown(Lab11Readout readout, double timestampMs) =>
        new(ValueAt(readout, timestampMs), IsProvisional(readout), Reason(readout));

    /// <summary>Whether any readout still rolls at <paramref name="timestampMs"/>.</summary>
    public bool IsRolling(double timestampMs) => _tweens.Any(tween => tween.IsRolling(timestampMs));

    /// <summary>The invalid cells' value at <paramref name="timestampMs"/>: "{n} of 2 550"; null while unknown.</summary>
    public string? InvalidCellsLine(double timestampMs) =>
        Whole(Lab11Readout.InvalidCells, timestampMs) is { } n ? _lab11.InvalidCellsValue(n) : null;

    /// <summary>The invalid cells' second line at <paramref name="timestampMs"/>: "including {e} on the grid edge"; null while unknown.</summary>
    public string? EdgeCellsLine(double timestampMs) =>
        Whole(Lab11Readout.EdgeCells, timestampMs) is { } n ? _lab11.InvalidCellsOnEdge(n) : null;

    /// <summary>The repricing difference's second line at <paramref name="timestampMs"/>: "{n} cells substituted"; null while unknown.</summary>
    public string? SubstitutedCellsLine(double timestampMs) =>
        Whole(Lab11Readout.SubstitutedCells, timestampMs) is { } n ? _lab11.CellsSubstituted(n) : null;

    /// <summary>The value of check row <paramref name="readout"/> (or the total) at <paramref name="timestampMs"/>: "pass" or "{n} violations"; null while unknown.</summary>
    public string? CheckLine(Lab11Readout readout, double timestampMs) =>
        Whole(readout, timestampMs) is { } n ? _lab11.Violations(n) : null;

    /// <summary>The name of <paramref name="readout"/> (the copy's *Readouts* and *Checks*).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is a second line or the total, which have no name of their own.</exception>
    public static string Name(Lab11Readout readout, Lab11Text lab11) => readout switch
    {
        Lab11Readout.InvalidCells => lab11.InvalidCells,
        Lab11Readout.LargestError => lab11.LargestError,
        Lab11Readout.TrueLocal => lab11.TrueLocal,
        Lab11Readout.Implied => lab11.Implied,
        Lab11Readout.Recovered => lab11.Recovered,
        Lab11Readout.RepricingDifference => lab11.RepricingDifference,
        Lab11Readout.BoundViolations => lab11.WithinBounds,
        Lab11Readout.MonotonicityViolations => lab11.FallsWithStrike,
        Lab11Readout.ConvexityViolations => lab11.ConvexInStrike,
        Lab11Readout.CalendarViolations => lab11.RisesWithMaturity,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "A second line or the total has no name of its own."),
    };

    /// <summary>The tooltip of <paramref name="readout"/>: the copy's, or a check's formula.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is a second line or the total, which have no tooltip of their own.</exception>
    public static string Tooltip(Lab11Readout readout, Lab11Text lab11) => readout switch
    {
        Lab11Readout.InvalidCells => lab11.InvalidCellsTooltip,
        Lab11Readout.LargestError => lab11.LargestErrorTooltip,
        Lab11Readout.TrueLocal or Lab11Readout.Implied or Lab11Readout.Recovered => lab11.AtTheMoneyTooltip,
        Lab11Readout.RepricingDifference => lab11.RepricingDifferenceTooltip,
        Lab11Readout.BoundViolations => Lab11Text.WithinBoundsFormula,
        Lab11Readout.MonotonicityViolations => Lab11Text.FallsWithStrikeFormula,
        Lab11Readout.ConvexityViolations => Lab11Text.ConvexInStrikeFormula,
        Lab11Readout.CalendarViolations => Lab11Text.RisesWithMaturityFormula,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "A second line or the total has no tooltip of its own."),
    };

    /// <summary>
    /// The badge of <paramref name="readout"/> (FIN-03): Q on the implied volatility and the
    /// repricing difference, both read off the quotes' prices; none on the rest.
    /// </summary>
    public static LabMeasure? BadgeOf(Lab11Readout readout) =>
        readout is Lab11Readout.Implied or Lab11Readout.RepricingDifference ? LabMeasure.Q : null;

    /// <summary>
    /// The unit after the value of <paramref name="readout"/>: "%" for the largest error and the
    /// three volatilities, shown in percent; null for the rest.
    /// </summary>
    public static string? Unit(Lab11Readout readout) => IsPercent(readout) ? Lab11Controls.PercentUnit : null;

    /// <summary>
    /// <paramref name="value"/> of <paramref name="readout"/> as the card writes it: a whole number
    /// for the counts, the percent of a fraction for the largest error and the three volatilities,
    /// else 4 significant digits.
    /// </summary>
    public static string Format(Lab11Readout readout, double value) =>
        IsWhole(readout) ? NumberFormat.Integer((long)Math.Round(value))
        : IsPercent(readout) ? NumberFormat.Real(value * Lab11Controls.PercentScale)
        : NumberFormat.Real(value);

    /// <summary><see cref="Format"/> as assistive technology reads it (DEC-57: never an "e").</summary>
    public static string FormatSpoken(Lab11Readout readout, double value, Lab11Text lab11) =>
        IsWhole(readout) ? NumberFormat.Integer((long)Math.Round(value))
        : IsPercent(readout) ? NumberFormat.RealSpoken(value * Lab11Controls.PercentScale, lab11.Powers)
        : NumberFormat.RealSpoken(value, lab11.Powers);

    /// <summary>
    /// The run stage <paramref name="readout"/> is read from: the recovered stage for the invalid
    /// cells, the edge count, the largest error and the recovered value; the implied stage for the
    /// implied value; the repricing stage for the difference and the substitutions; the quote stage
    /// for the checks; <see cref="Lab11Stages.None"/> - always complete - for the true local
    /// volatility, which needs no stage.
    /// </summary>
    public static Lab11Stages StageOf(Lab11Readout readout) => readout switch
    {
        Lab11Readout.InvalidCells or Lab11Readout.EdgeCells or Lab11Readout.LargestError or Lab11Readout.Recovered =>
            Lab11Stages.Recovered,
        Lab11Readout.Implied => Lab11Stages.Implied,
        Lab11Readout.RepricingDifference or Lab11Readout.SubstitutedCells => Lab11Stages.Repriced,
        Lab11Readout.TrueLocal => Lab11Stages.None,
        _ => Lab11Stages.Quotes,
    };

    /// <summary>
    /// Whether <paramref name="readout"/> is provisional in <paramref name="snapshot"/> (question
    /// 15): its stage is not complete, so <see cref="Set"/> holds its last value.
    /// </summary>
    public static bool IsProvisionalIn(Lab11Readout readout, Lab11Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return !snapshot.CompleteStages.HasFlag(StageOf(readout));
    }

    /// <summary>
    /// The value of <paramref name="readout"/> in <paramref name="snapshot"/> at slice maturity
    /// <paramref name="sliceMaturity"/>; null when undefined: the largest error and the repricing
    /// difference with no valid cell, the implied value where the quote cannot be inverted, the
    /// recovered value on an invalid cell. The group is read at the quote maturity of T* and
    /// <see cref="AtTheMoneyQuoteStrikeIndex"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">The readout's stage is not complete in <paramref name="snapshot"/>.</exception>
    public static double? TargetOf(Lab11Readout readout, Lab11Snapshot snapshot, double sliceMaturity)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var m = Lab11Grid.QuoteMaturityIndexOf(sliceMaturity);
        const int q = AtTheMoneyQuoteStrikeIndex;
        return readout switch
        {
            Lab11Readout.InvalidCells => snapshot.InvalidCount,
            Lab11Readout.EdgeCells => EdgeCount(snapshot),
            Lab11Readout.LargestError => Value(snapshot.MaxInteriorError),
            Lab11Readout.TrueLocal => snapshot.TrueLocalVolatility(m, q),
            Lab11Readout.Implied => snapshot.TryImpliedVolatility(m, q, out var implied) ? implied : null,
            Lab11Readout.Recovered => snapshot.TryRecovered(m, q, out var recovered) ? recovered : null,
            Lab11Readout.RepricingDifference => Value(snapshot.MaxInteriorRepricingDifference),
            Lab11Readout.SubstitutedCells => snapshot.SubstitutedCount,
            Lab11Readout.BoundViolations => snapshot.Checks.BoundViolations,
            Lab11Readout.MonotonicityViolations => snapshot.Checks.MonotonicityViolations,
            Lab11Readout.ConvexityViolations => snapshot.Checks.ConvexityViolations,
            Lab11Readout.CalendarViolations => snapshot.Checks.CalendarViolations,
            Lab11Readout.Violations => TotalViolations(snapshot.Checks),
            _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, null),
        };
    }

    /// <summary>
    /// Why <paramref name="readout"/> is undefined in <paramref name="snapshot"/>, as its tooltip
    /// reads: "No valid cell." for the largest error and the repricing difference
    /// (<see cref="Lab11Text.ForUndefined"/>), "No implied volatility at this price." for the
    /// implied value, "Invalid: {reason}" for the recovered value on an invalid cell; null when it
    /// has a value.
    /// </summary>
    /// <exception cref="InvalidOperationException">The readout's stage is not complete in <paramref name="snapshot"/>.</exception>
    public static string? ReasonOf(Lab11Readout readout, Lab11Snapshot snapshot, double sliceMaturity, Lab11Text lab11)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var m = Lab11Grid.QuoteMaturityIndexOf(sliceMaturity);
        const int q = AtTheMoneyQuoteStrikeIndex;
        return readout switch
        {
            Lab11Readout.LargestError => Reason(snapshot.MaxInteriorError, lab11),
            Lab11Readout.RepricingDifference => Reason(snapshot.MaxInteriorRepricingDifference, lab11),
            Lab11Readout.Implied => snapshot.TryImpliedVolatility(m, q, out _) ? null : lab11.NoImpliedVolatilityReason,
            Lab11Readout.Recovered => snapshot.RecoveredStatus(m, q) is var status && status != Lab11CellStatus.Valid
                ? lab11.Invalid(status)
                : null,
            _ => null,
        };
    }

    /// <summary>
    /// Whether <paramref name="readout"/> can ever be shown provisional (DEC-45): the readouts
    /// reserve the width of its approximate mark (UX-41). Every readout read from a stage can.
    /// </summary>
    public static bool CanBeProvisional(Lab11Readout readout) => StageOf(readout) != Lab11Stages.None;

    private static bool IsComplete(Lab11Readout readout, Lab11Snapshot snapshot) => !IsProvisionalIn(readout, snapshot);

    private static bool IsWhole(Lab11Readout readout) => readout
        is Lab11Readout.InvalidCells
        or Lab11Readout.EdgeCells
        or Lab11Readout.SubstitutedCells
        or Lab11Readout.BoundViolations
        or Lab11Readout.MonotonicityViolations
        or Lab11Readout.ConvexityViolations
        or Lab11Readout.CalendarViolations
        or Lab11Readout.Violations;

    private static bool IsPercent(Lab11Readout readout) => readout
        is Lab11Readout.LargestError
        or Lab11Readout.TrueLocal
        or Lab11Readout.Implied
        or Lab11Readout.Recovered;

    // The invalid cells on the quote grid's edge: a cell's Edge status depends on its position only,
    // so they are the grid's border - both edge rows whole and both edge columns between them.
    private const int GridBorderCount =
        (2 * Lab11ChartModel.QuoteStrikeCount) + (2 * (Lab11ChartModel.QuoteMaturityCount - 2));

    // The edge cells once the recovered stage is complete; no scan.
    private static int EdgeCount(Lab11Snapshot snapshot)
    {
        if (!snapshot.CompleteStages.HasFlag(Lab11Stages.Recovered))
        {
            throw new InvalidOperationException($"The {Lab11Stages.Recovered} stage is not complete in this snapshot.");
        }

        return GridBorderCount;
    }

    private static int TotalViolations(Lab11ArbitrageChecks checks) =>
        checks.BoundViolations + checks.MonotonicityViolations + checks.ConvexityViolations + checks.CalendarViolations;

    private static double? Value(Estimate estimate) => estimate.IsDefined ? estimate.Value : null;

    private static string? Reason(Estimate estimate, Lab11Text lab11) => estimate.Reason is { } reason ? lab11.ForUndefined(reason) : null;

    private long? Whole(Lab11Readout readout, double timestampMs) =>
        ValueAt(readout, timestampMs) is { } value ? (long)Math.Round(value) : null;

    private void Remember(Lab11Parameters parameters)
    {
        SliceMaturity = parameters.SliceMaturity;
        Smoothing = parameters.Smoothing;
    }
}

/// <summary>
/// What one LAB11 readout shows: its value - null when undefined -, whether it is provisional and,
/// while undefined, why, taken together so a mark or a reason never changes in a different render
/// from its value.
/// </summary>
/// <param name="Value">The value shown; null when undefined.</param>
/// <param name="IsProvisional">Whether it is shown provisional (approximate mark, muted); never for an undefined value.</param>
/// <param name="Reason">Why it shows a dash; null while it has a value.</param>
public readonly record struct Lab11ReadoutValue(double? Value, bool IsProvisional, string? Reason);
