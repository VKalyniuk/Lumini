namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>LAB12's quadrature rule for the damped transform; the value is the choice index of the <c>quad</c> parameter.</summary>
public enum Lab12Quadrature
{
    /// <summary><c>simpson</c>, index 0: Simpson's weights <c>(eta / 3) (3 + (-1)^(j+1) - delta_j0)</c>.</summary>
    Simpson = 0,

    /// <summary><c>trapezoid</c>, index 1: <c>eta / 2</c> at <c>j = 0</c>, <c>eta</c> elsewhere.</summary>
    Trapezoid = 1,
}
