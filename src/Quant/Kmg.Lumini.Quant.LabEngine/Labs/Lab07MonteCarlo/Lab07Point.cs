namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// One LAB07 point on the unit square (engine v1 LAB07 item 3): its two uniforms, whether it falls
/// under the quarter circle (<c>U1 * U1 + U2 * U2 &lt;= 1</c>) and its mean-value height
/// <c>4 sqrt(1 - U1^2)</c>.
/// </summary>
/// <param name="U1">The first uniform, the x coordinate.</param>
/// <param name="U2">The second uniform, the y coordinate.</param>
/// <param name="Hit">Whether <c>U1 * U1 + U2 * U2 &lt;= 1.0</c>, two products and one sum, each rounded to double.</param>
/// <param name="Height">The mean-value height <c>4 * Math.Sqrt(1 - U1 * U1)</c>.</param>
public readonly record struct Lab07Point(double U1, double U2, bool Hit, double Height)
{
    // The point of two uniforms (item 3): every run computes its points through this one
    // expression, plain IEEE products and sums with no fused multiply-add, and the correctly
    // rounded Math.Sqrt.
    internal static Lab07Point Of(double u1, double u2)
    {
        var u1Squared = u1 * u1;
        var u2Squared = u2 * u2;
        var hit = u1Squared + u2Squared <= 1.0;
        var height = 4 * Math.Sqrt(1 - u1Squared);
        return new Lab07Point(u1, u2, hit, height);
    }
}
