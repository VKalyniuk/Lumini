namespace Kmg.Lumini.Quant.LabEngine.Distributions;

/// <summary>
/// Cauchy(location, scale), the LAB02 counter-example. Engine v1:
/// <c>X = location + scale * Math.Tan(Math.PI * (u - 0.5))</c>. It has no mean, no variance and
/// no bin range, so it is not a <see cref="ContinuousDistribution"/>, and it has no density. At the
/// extreme uniforms <c>2^-53</c> and <c>1 - 2^-53</c> the result is finite and
/// <c>|x - location| &lt; 1e16 * scale</c>.
/// </summary>
public sealed class CauchyDistribution
{
    /// <param name="location">The location, finite.</param>
    /// <param name="scale">The scale, finite and greater than 0.</param>
    /// <exception cref="ArgumentOutOfRangeException">An argument is outside its range.</exception>
    public CauchyDistribution(double location, double scale)
    {
        if (!double.IsFinite(location))
        {
            throw new ArgumentOutOfRangeException(nameof(location), location, "Must be finite.");
        }

        if (!(scale > 0.0 && double.IsFinite(scale)))
        {
            throw new ArgumentOutOfRangeException(nameof(scale), scale, "Must be finite and greater than 0.");
        }

        Location = location;
        Scale = scale;
    }

    /// <summary>The location, the median.</summary>
    public double Location { get; }

    /// <summary>The scale, the half-width at half-maximum.</summary>
    public double Scale { get; }

    /// <summary>Transforms a uniform in (0, 1) into a Cauchy variate.</summary>
    /// <param name="u">A uniform in the open interval (0, 1).</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="u"/> is outside (0, 1).</exception>
    public double FromUniform(double u)
    {
        DiscreteCdf.EnsureOpenUnit(u, nameof(u));
        return Location + Scale * Math.Tan(Math.PI * (u - 0.5));
    }
}
