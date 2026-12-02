namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB10's axes (spec Q-035, *The per-lab contract*): tab A's spot and value ranges, tab B's
/// paths, estimate and terminal-price ranges and tab C's group (spec Q-036: the price and value
/// rows' y, the hedge error histogram's x and density y, the spread chart's y), held together in
/// one struct, so a model drag holds every group at its start and a K drag moves the strike line on
/// a fixed axis. <see cref="Lab10ChartModel.AxesFor"/> computes tabs A and B from the parameters
/// alone; tab C's group needs path 1's computed prefix and comes from
/// <see cref="Lab10HedgeChartModel.AxesFor"/>, NaN where it is not set. <see cref="ErrorYMax"/>
/// NaN is read as not held (spec Q-036, Open questions 30).
/// </summary>
/// <param name="SpotMin">The Price chart's lowest spot, <c>0.25 K</c>.</param>
/// <param name="SpotMax">The Price chart's highest spot, <c>2 K</c>.</param>
/// <param name="ValueMax">The Price chart's highest option value (its lowest is 0).</param>
/// <param name="PathsXMax">The convergence chart's highest path count, <c>max(N, 10)</c> (its lowest is 1).</param>
/// <param name="EstimateMin">The convergence chart's lowest option value.</param>
/// <param name="EstimateMax">The convergence chart's highest option value.</param>
/// <param name="TerminalMin">The distribution of S_T's lowest price at maturity.</param>
/// <param name="TerminalMax">The distribution of S_T's highest price at maturity.</param>
/// <param name="PriceYMin">The Hedging price row's lowest price.</param>
/// <param name="PriceYMax">The Hedging price row's highest price.</param>
/// <param name="ValueYMin">The Hedging value row's lowest value.</param>
/// <param name="ValueYMax">The Hedging value row's highest value.</param>
/// <param name="ErrorXMin">The hedge error histogram's lowest error.</param>
/// <param name="ErrorXMax">The hedge error histogram's highest error.</param>
/// <param name="ErrorYMax">The hedge error histogram's highest density; NaN when not held.</param>
/// <param name="SpreadYMin">The spread chart's lowest spread (a log axis).</param>
/// <param name="SpreadYMax">The spread chart's highest spread (a log axis).</param>
public readonly record struct Lab10Axes(
    double SpotMin,
    double SpotMax,
    double ValueMax,
    double PathsXMax,
    double EstimateMin,
    double EstimateMax,
    double TerminalMin,
    double TerminalMax,
    double PriceYMin = double.NaN,
    double PriceYMax = double.NaN,
    double ValueYMin = double.NaN,
    double ValueYMax = double.NaN,
    double ErrorXMin = double.NaN,
    double ErrorXMax = double.NaN,
    double ErrorYMax = double.NaN,
    double SpreadYMin = double.NaN,
    double SpreadYMax = double.NaN);
