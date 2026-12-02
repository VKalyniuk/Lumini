using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// Doubles are checked at relative 1e-12 (or absolute 1e-12 near zero); LAB13-3 entrywise at
// 1e-12 sqrt(Sigma_ii Sigma_jj) (spec Q-063 Acceptance).
public class Lab13TheoryTests
{
    private static readonly Lab13Parameters Defaults = Lab13Parameters.From(Lab13.Definition.Defaults());

    [Theory]
    [InlineData(-0.99)]
    [InlineData(-0.6)]
    [InlineData(0.0)]
    [InlineData(0.6)]
    [InlineData(0.99)]
    public void Families_TheoryCorrelationIsRhoAndZeroForParabola(double rho)
    {
        foreach (var family in Enum.GetValues<Lab13Family>())
        {
            var theory = Lab13Theory.For(Defaults with { Family = family, Correlation = rho });

            theory.Correlation.ShouldBe(family == Lab13Family.Parabola ? 0 : rho, family.ToString());
        }
    }

    [Theory]
    [InlineData(Lab13Family.Normal, 0.6, 1.0, 1.0, 0.6)]
    [InlineData(Lab13Family.Normal, -0.99, 2.0, 0.5, -0.99)]
    [InlineData(Lab13Family.StudentT, 0.3, 1.5, 2.0, 0.9)]
    [InlineData(Lab13Family.Mixture, -0.6, 0.5, 0.5, -0.15)]
    [InlineData(Lab13Family.Parabola, 0.8, 2.0, 2.0, 0.0)]
    public void Covariance_IsRhoSigmaXSigmaY(Lab13Family family, double rho, double scaleX, double scaleY, double covariance)
    {
        var theory = Lab13Theory.For(Defaults with { Family = family, Correlation = rho, ScaleX = scaleX, ScaleY = scaleY });

        Close(theory.Covariance, covariance);
        theory.Covariance.ShouldBe(theory.Correlation * scaleX * scaleY);
        theory.VarianceX.ShouldBe(scaleX * scaleX);
        theory.VarianceY.ShouldBe(scaleY * scaleY);
        (theory.Sigma11, theory.Sigma12, theory.Sigma22).ShouldBe((theory.VarianceX, theory.Covariance, theory.VarianceY));
    }

    [Theory]
    [InlineData(Lab13Family.Normal, -0.99, 1.0, 1.0)]
    [InlineData(Lab13Family.Normal, 0.0, 2.0, 0.5)]
    [InlineData(Lab13Family.Normal, 0.6, 1.0, 1.0)]
    [InlineData(Lab13Family.Normal, 0.99, 0.5, 2.0)]
    [InlineData(Lab13Family.StudentT, 0.99, 2.0, 2.0)]
    [InlineData(Lab13Family.Mixture, -0.99, 1.3, 0.7)]
    [InlineData(Lab13Family.Parabola, 0.99, 2.0, 0.5)]
    public void Cholesky_LTimesLTransposeIsSigma(Lab13Family family, double rho, double scaleX, double scaleY)
    {
        // LAB13-3: L is lower triangular, so L L^T is (L11^2, L11 L21; L11 L21, L21^2 + L22^2).
        var theory = Lab13Theory.For(Defaults with { Family = family, Correlation = rho, ScaleX = scaleX, ScaleY = scaleY });
        var tolerance11 = 1e-12 * theory.Sigma11;
        var tolerance12 = 1e-12 * Math.Sqrt(theory.Sigma11 * theory.Sigma22);
        var tolerance22 = 1e-12 * theory.Sigma22;

        Math.Abs((theory.L11 * theory.L11) - theory.Sigma11).ShouldBeLessThanOrEqualTo(tolerance11);
        Math.Abs((theory.L11 * theory.L21) - theory.Sigma12).ShouldBeLessThanOrEqualTo(tolerance12);
        Math.Abs((theory.L21 * theory.L21) + (theory.L22 * theory.L22) - theory.Sigma22).ShouldBeLessThanOrEqualTo(tolerance22);

        // Domain 6: L11 = sigma_x, L21 = rho sigma_y, L22 = sigma_y sqrt(1 - rho^2), rho the theory correlation.
        theory.L11.ShouldBe(scaleX);
        theory.L21.ShouldBe(theory.Correlation * scaleY);
        theory.L22.ShouldBe(scaleY * Math.Sqrt(1 - (theory.Correlation * theory.Correlation)));
        theory.L22.ShouldBeGreaterThan(0);
    }

    [Theory]
    [InlineData(-0.99)]
    [InlineData(-0.6)]
    [InlineData(-0.01)]
    [InlineData(0.0)]
    [InlineData(0.3)]
    [InlineData(0.6)]
    [InlineData(0.99)]
    public void MixtureDistance_SolvesCorrelationRho(double rho)
    {
        // The raw pair (Z1 + d I, Z2 + s d I), I ~ Bernoulli(p): Var = 1 + B d^2, Cov = s B d^2, so
        // its correlation is s B d^2 / (1 + B d^2) = rho.
        const double p = Lab13.MixtureWeight;
        const double b = p * (1 - p);
        var theory = Lab13Theory.For(Defaults with { Family = Lab13Family.Mixture, Correlation = rho });
        var d = theory.MixtureDistance;
        var sign = rho < 0 ? -1.0 : 1.0;

        d.ShouldBeGreaterThanOrEqualTo(0);
        Close(sign * b * d * d / (1 + (b * d * d)), rho);
        if (rho == 0)
        {
            d.ShouldBe(0);
        }

        foreach (var family in new[] { Lab13Family.Normal, Lab13Family.StudentT, Lab13Family.Parabola })
        {
            Lab13Theory.For(Defaults with { Family = family, Correlation = rho }).MixtureDistance.ShouldBe(0, family.ToString());
        }
    }

    [Fact]
    public void MixtureClusterCentre_IsInsideAxisRangeAtTheRhoCorners()
    {
        // The standardised cluster centre (1 - p) d / sqrt(1 + B d^2) is below sqrt((1 - p) / p),
        // about 4.36, inside AxisRange (spec Q-063 Domain 3).
        const double p = Lab13.MixtureWeight;
        const double b = p * (1 - p);
        var bound = Math.Sqrt((1 - p) / p);
        bound.ShouldBeLessThan(Lab13.AxisRange);

        foreach (var rho in new[] { -0.99, 0.99 })
        {
            var d = Lab13Theory.For(Defaults with { Family = Lab13Family.Mixture, Correlation = rho }).MixtureDistance;
            var centre = (1 - p) * d / Math.Sqrt(1 + (b * d * d));

            centre.ShouldBeLessThan(bound, rho.ToString(System.Globalization.CultureInfo.InvariantCulture));
            centre.ShouldBeLessThan(Lab13.AxisRange);
        }

        var atDefault = Lab13Theory.For(Defaults with { Family = Lab13Family.Mixture }).MixtureDistance;
        ((1 - p) * atDefault / Math.Sqrt(1 + (b * atDefault * atDefault))).ShouldBe(3.38, 0.005);
    }

    [Theory]
    [InlineData(0.6, 1.0, 1.0, 0.6, 0.8)]
    [InlineData(-0.8, 2.0, -2.5, 4.0, 1.2)]
    [InlineData(0.0, 0.5, 2.0, 0.0, 0.5)]
    [InlineData(0.28, 1.0, -1.0, -0.28, 0.96)]
    public void Slice_IsBandCentreForNormalAndAbsentOtherwise(
        double rho, double scaleY, double sliceCentre, double mean, double standardDeviation)
    {
        var parameters = Defaults with { Correlation = rho, ScaleY = scaleY, SliceCentre = sliceCentre };

        var normal = Lab13Theory.For(parameters);

        normal.HasSliceTheory.ShouldBeTrue();
        Close(normal.SliceMean.ShouldNotBeNull(), mean);
        Close(normal.SliceStandardDeviation.ShouldNotBeNull(), standardDeviation);

        foreach (var family in new[] { Lab13Family.StudentT, Lab13Family.Mixture, Lab13Family.Parabola })
        {
            Lab13Theory.For(parameters with { Family = family }).HasSliceTheory.ShouldBeFalse(family.ToString());
        }
    }

    [Theory]
    [InlineData(Lab13Family.StudentT, false)]
    [InlineData(Lab13Family.Mixture, false)]
    [InlineData(Lab13Family.Parabola, false)]
    [InlineData(Lab13Family.StudentT, true)]
    [InlineData(Lab13Family.Parabola, true)]
    public void Slice_WithoutTheory_IsNull(Lab13Family family, bool showsIndependent)
    {
        var theory = Lab13Theory.For(Defaults with { Family = family, ShowsIndependent = showsIndependent });

        theory.HasSliceTheory.ShouldBeFalse();
        theory.SliceMean.ShouldBeNull();
        theory.SliceStandardDeviation.ShouldBeNull();

        // A record's ToString reads every property: an absent slice does not throw.
        theory.ToString().ShouldNotBeNullOrEmpty();
    }

    [Theory]
    [InlineData(0.6, 1.0, 1.0)]
    [InlineData(-0.99, 2.0, -2.5)]
    [InlineData(0.8, 0.5, 2.0)]
    public void Slice_ShowsIndependent_IsZeroMeanSigmaY(double rho, double scaleY, double sliceCentre)
    {
        var theory = Lab13Theory.For(
            Defaults with { Correlation = rho, ScaleY = scaleY, SliceCentre = sliceCentre, ShowsIndependent = true });

        theory.HasSliceTheory.ShouldBeTrue();
        theory.SliceMean.ShouldBe(0);
        theory.SliceStandardDeviation.ShouldBe(scaleY);

        // The model values are those of the correlated pair: z is a view.
        theory.Correlation.ShouldBe(rho);
        theory.L22.ShouldBe(scaleY * Math.Sqrt(1 - (rho * rho)));
    }

    [Fact]
    public void For_InvalidParameters_Throws()
    {
        Should.Throw<ArgumentNullException>(() => Lab13Theory.For(null!));
        Should.Throw<ArgumentException>(() => Lab13Theory.For(Defaults with { Correlation = 0.991 }));
        Should.Throw<ArgumentException>(() => Lab13Theory.For(Defaults with { Correlation = -1 }));
        Should.Throw<ArgumentException>(() => Lab13Theory.For(Defaults with { Correlation = double.NaN }));
        Should.Throw<ArgumentException>(() =>
            Lab13Theory.For(Defaults with { Family = Lab13Family.Mixture, Correlation = 1 }));
        Should.Throw<ArgumentException>(() => Lab13Theory.For(Defaults with { ScaleX = 0.49 }));
        Should.Throw<ArgumentException>(() => Lab13Theory.For(Defaults with { ScaleY = double.PositiveInfinity }));
        Should.Throw<ArgumentException>(() => Lab13Theory.For(Defaults with { Points = 1 }));
        Should.Throw<ArgumentException>(() => Lab13Theory.For(Defaults with { Points = 5_001 }));
        Should.Throw<ArgumentException>(() => Lab13Theory.For(Defaults with { SliceCentre = -2.51 }));
        Should.Throw<ArgumentException>(() => Lab13Theory.For(Defaults with { Family = (Lab13Family)4 }));

        // rho does not apply to the parabola: it is carried, not checked (DEC-29).
        Lab13Theory.For(Defaults with { Family = Lab13Family.Parabola, Correlation = 1 }).Correlation.ShouldBe(0);
    }

    [Theory]
    [InlineData(Lab13Family.Normal, 0.6, 1.0, 1.0, 500, 1.0, false)]
    [InlineData(Lab13Family.Normal, -0.99, 2.0, 0.5, 2, -2.5, true)]
    [InlineData(Lab13Family.StudentT, 0.3, 1.5, 2.0, 37, 0.0, true)]
    [InlineData(Lab13Family.Mixture, -0.6, 0.5, 0.5, 100, 2.5, false)]
    [InlineData(Lab13Family.Mixture, 0.0, 1.0, 2.0, 20, 1.0, false)]
    [InlineData(Lab13Family.Parabola, 0.8, 2.0, 2.0, 50, -1.0, true)]
    public void For_EqualsSnapshotTheory(
        Lab13Family family,
        double rho,
        double scaleX,
        double scaleY,
        int points,
        double sliceCentre,
        bool showsIndependent)
    {
        var parameters = Defaults with
        {
            Family = family,
            Correlation = rho,
            ScaleX = scaleX,
            ScaleY = scaleY,
            Points = points,
            SliceCentre = sliceCentre,
            ShowsIndependent = showsIndependent,
        };
        var expected = Lab13Theory.For(parameters);

        // A snapshot at 0 of an unfilled run, and at n and below of a complete one.
        var complete = new Lab13Run(parameters, Seed.Default);
        var snapshots = new[]
        {
            Lab13Run.Unfilled(parameters, Seed.Default).Snapshot(0),
            Lab13Run.Unfilled(parameters, Seed.Default).Provisional(points),
            complete.Snapshot(1),
            complete.Snapshot(points),
        };

        foreach (var snapshot in snapshots)
        {
            snapshot.Theory.ShouldBe(expected);
        }
    }

    private static void Close(double actual, double expected, double relative = 1e-12)
    {
        var tolerance = Math.Abs(expected) < 1 ? relative : relative * Math.Abs(expected);
        actual.ShouldBe(expected, tolerance);
    }
}
