namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>LAB12's interpolation in log strike between grid nodes; the value is the choice index of the <c>interp</c> parameter.</summary>
public enum Lab12Interpolation
{
    /// <summary><c>cubic</c>, index 0: the 4-point Lagrange polynomial over nodes <c>i-1..i+2</c>.</summary>
    Cubic = 0,

    /// <summary><c>linear</c>, index 1: linear over nodes <c>i, i+1</c>.</summary>
    Linear = 1,
}
