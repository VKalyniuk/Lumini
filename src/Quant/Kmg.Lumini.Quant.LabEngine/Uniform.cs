namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>Uniforms in the open interval (0, 1) (ENG-32 as amended, DEC-19).</summary>
public static class Uniform
{
    // 2^-52, exact.
    private const double Scale = 1.0 / (1UL << 52);

    /// <summary>
    /// <c>U = ((x &gt;&gt; 12) + 0.5) * 2^-52</c>: the top 52 bits of <paramref name="x"/> plus a
    /// half. Exact for every input (53 significant bits), in [2^-53, 1 - 2^-53].
    /// </summary>
    public static double FromBits(ulong x) => ((x >> 12) + 0.5) * Scale;
}
