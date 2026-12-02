namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB09's axes (spec Q-031, *The per-lab contract*): the scatter's x and y ranges and the Security
/// Market Line's, held together, so a model drag holds both at its start (rule 4, DEC-218). Every
/// bound is a stored return, a fraction per month, except the SML's x, which is a beta.
/// </summary>
/// <param name="XMin">The scatter's lowest market return.</param>
/// <param name="XMax">The scatter's highest market return.</param>
/// <param name="YMin">The scatter's lowest asset return.</param>
/// <param name="YMax">The scatter's highest asset return.</param>
/// <param name="SmlXMin">The SML's lowest beta.</param>
/// <param name="SmlXMax">The SML's highest beta.</param>
/// <param name="SmlYMin">The SML's lowest mean return.</param>
/// <param name="SmlYMax">The SML's highest mean return.</param>
public readonly record struct Lab09Axes(
    double XMin,
    double XMax,
    double YMin,
    double YMax,
    double SmlXMin,
    double SmlXMax,
    double SmlYMin,
    double SmlYMax);
