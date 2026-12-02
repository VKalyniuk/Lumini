namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// The time steps of LAB11's forward Dupire equation <c>dC/dT = 0.5 sigma^2 K^2 d2C/dK2</c> on the
/// fine strike grid (spec Q-037 Domain item 3). A row holds <c>C(K_i)</c> for all 201 strikes; the
/// 199 interior nodes are the unknowns and the boundaries are <c>C(T, 25) = 75</c> and
/// <c>C(T, 250) = 0</c>. With <c>a_i = 0.5 sigma_i^2 K_i^2 / dK^2</c>,
/// <c>(L C)_i = a_i (C_(i-1) - 2 C_i + C_(i+1))</c>; every system is
/// <c>(I - (dT/2) L) C_new = rhs</c>, diagonal <c>1 + dT a_i</c> and off-diagonals
/// <c>-(dT/2) a_i</c>, strictly diagonally dominant, with the boundary values moved to the
/// right-hand side.
/// </summary>
internal static class Lab11DupireSolver
{
    /// <summary>The number of unknowns, the interior nodes <c>i = 1..199</c>.</summary>
    internal const int Unknowns = Lab11Grid.StrikeCount - 2;

    /// <summary>The length a step's work span must have at least.</summary>
    internal const int WorkLength = 5 * Unknowns;

    /// <summary>The call price at the lowest strike, <c>S0 - 25</c> (no rates).</summary>
    internal const double LowerBoundary = Lab11.InitialPrice - Lab11Grid.StrikeMin;

    /// <summary>The call price at the highest strike.</summary>
    internal const double UpperBoundary = 0;

    private const double HalfStep = Lab11Grid.MaturityStep / 2;
    private const double StrikeStepSquared = Lab11Grid.StrikeStep * Lab11Grid.StrikeStep;

    /// <summary>The coefficient <c>a = 0.5 sigma^2 K^2 / dK^2</c>, left to right.</summary>
    internal static double Coefficient(double volatility, double strike) =>
        0.5 * volatility * volatility * strike * strike / StrikeStepSquared;

    /// <summary>
    /// One implicit half step <c>(I - (dT/2) L(t_new)) C_new = C_old</c> (Rannacher's start).
    /// <paramref name="coefficients"/> holds <c>a_i(t_new)</c> at index <c>i</c> (201 entries, 1..199 read).
    /// </summary>
    internal static void HalfStepImplicit(
        ReadOnlySpan<double> coefficients, ReadOnlySpan<double> previous, Span<double> next, Span<double> work)
    {
        var rhs = work.Slice(3 * Unknowns, Unknowns);
        for (var k = 0; k < Unknowns; k++)
        {
            rhs[k] = previous[k + 1];
        }

        Solve(coefficients, next, work);
    }

    /// <summary>
    /// One Crank-Nicolson step <c>(I - (dT/2) L(T_j)) C_j = (I + (dT/2) L(T_(j-1))) C_(j-1)</c>.
    /// <paramref name="previousCoefficients"/> holds <c>a_i(T_(j-1))</c> and
    /// <paramref name="coefficients"/> <c>a_i(T_j)</c>, at index <c>i</c>.
    /// </summary>
    internal static void Step(
        ReadOnlySpan<double> previousCoefficients,
        ReadOnlySpan<double> coefficients,
        ReadOnlySpan<double> previous,
        Span<double> next,
        Span<double> work)
    {
        var rhs = work.Slice(3 * Unknowns, Unknowns);
        for (var k = 0; k < Unknowns; k++)
        {
            var i = k + 1;
            var c = previous[i];
            rhs[k] = c + HalfStep * previousCoefficients[i] * (previous[i - 1] - 2 * c + previous[i + 1]);
        }

        Solve(coefficients, next, work);
    }

    /// <summary>
    /// Solves a tridiagonal system by the Thomas algorithm, without pivoting: row <c>k</c> is
    /// <c>lower[k] x_(k-1) + diagonal[k] x_k + upper[k] x_(k+1) = values[k]</c> (<c>lower[0]</c> and
    /// <c>upper[n-1]</c> unread). <paramref name="values"/> holds the right-hand side on entry and
    /// the solution on return; <paramref name="scratch"/> needs <c>n</c> entries.
    /// </summary>
    internal static void SolveTridiagonal(
        ReadOnlySpan<double> lower,
        ReadOnlySpan<double> diagonal,
        ReadOnlySpan<double> upper,
        Span<double> values,
        Span<double> scratch)
    {
        var n = diagonal.Length;
        scratch[0] = upper[0] / diagonal[0];
        values[0] = values[0] / diagonal[0];
        for (var k = 1; k < n; k++)
        {
            var pivot = diagonal[k] - lower[k] * scratch[k - 1];
            scratch[k] = k < n - 1 ? upper[k] / pivot : 0;
            values[k] = (values[k] - lower[k] * values[k - 1]) / pivot;
        }

        for (var k = n - 2; k >= 0; k--)
        {
            values[k] = values[k] - scratch[k] * values[k + 1];
        }
    }

    // Builds the implicit matrix of a_i(t_new), moves the boundaries to the right-hand side
    // (already in work's fourth slice), solves and writes the new row with its boundaries.
    private static void Solve(ReadOnlySpan<double> coefficients, Span<double> next, Span<double> work)
    {
        var lower = work.Slice(0, Unknowns);
        var diagonal = work.Slice(Unknowns, Unknowns);
        var upper = work.Slice(2 * Unknowns, Unknowns);
        var rhs = work.Slice(3 * Unknowns, Unknowns);
        var scratch = work.Slice(4 * Unknowns, Unknowns);
        for (var k = 0; k < Unknowns; k++)
        {
            var a = coefficients[k + 1];
            var off = -(HalfStep * a);
            lower[k] = off;
            diagonal[k] = 1 + Lab11Grid.MaturityStep * a;
            upper[k] = off;
        }

        // The upper boundary is 0, so only the lower one moves to the right-hand side.
        rhs[0] = rhs[0] + HalfStep * coefficients[1] * LowerBoundary;

        SolveTridiagonal(lower, diagonal, upper, rhs, scratch);

        next[0] = LowerBoundary;
        for (var k = 0; k < Unknowns; k++)
        {
            next[k + 1] = rhs[k];
        }

        next[Unknowns + 1] = UpperBoundary;
    }
}
