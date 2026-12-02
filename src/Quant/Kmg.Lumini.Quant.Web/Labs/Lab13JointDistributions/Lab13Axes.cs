namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB13's axes (spec Q-064, *The joint chart*; Q-063 R4): the scatter's x and y ranges,
/// <c>+-AxisRange sigma</c> each, from the parameters only, held together during a model drag
/// (DEC-218) and never moved by progress (DS-19). The slice plot's x axis is the held y range.
/// </summary>
/// <param name="XMin">The scatter's lowest x.</param>
/// <param name="XMax">The scatter's highest x.</param>
/// <param name="YMin">The scatter's lowest y, also the slice plot's lowest x.</param>
/// <param name="YMax">The scatter's highest y, also the slice plot's highest x.</param>
public readonly record struct Lab13Axes(double XMin, double XMax, double YMin, double YMax);
