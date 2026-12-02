using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// Values the run computes by the same IEEE operations as a test's reference are compared
// bitwise; values checked against an independent formula (a two-pass sample moment, L L^T) at
// relative 1e-12, or absolute 1e-12 near zero, and LAB13-3 entrywise at 1e-12 sqrt(S_ii S_jj)
// (spec Q-063 Acceptance).
public class Lab13RunTests
{
    private static readonly Lab13Parameters Defaults = Lab13Parameters.From(Lab13.Definition.Defaults());

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    // The size rule (spec Q-063, Acceptance): n <= 500 apart from the corner and range tests.
    private static readonly Lab13Parameters Small = Defaults with { Points = 100 };

    private static readonly Lab13Family[] Families = Enum.GetValues<Lab13Family>();

    // ---- Draws and families ----

    [Fact]
    public void Points_UseTheLab13PointStreamItemIInTheStatedDrawOrder()
    {
        foreach (var seed in new[] { Seed.Default, new Seed(0), new Seed(0xffffffff) })
        {
            foreach (var family in Families)
            {
                var parameters = Small with { Family = family };
                var run = new Lab13Run(parameters, seed);
                for (var i = 0; i < parameters.Points; i++)
                {
                    var variates = Variates(seed, i);
                    var (u, v) = Pair(parameters, variates);
                    var what = $"seed {seed}, {family}, point {i}";
                    Bits(run.IndependentX(i)).ShouldBe(Bits(variates.Z1), what);
                    Bits(run.IndependentY(i)).ShouldBe(Bits(variates.Z2), what);

                    // W is the sum of the 3rd to 5th normals' squares (t) and M the 6th draw (mixture).
                    Bits(run.X(i)).ShouldBe(Bits(u), what);
                    Bits(run.Y(i)).ShouldBe(Bits(v), what);
                }
            }

            // Prefix-stable in n (ENG-13): a smaller run has the same leading points.
            var small = new Lab13Run(Small with { Points = 7 }, seed);
            var large = new Lab13Run(Small, seed);
            for (var i = 0; i < 7; i++)
            {
                Bits(small.X(i)).ShouldBe(Bits(large.X(i)));
                Bits(small.Y(i)).ShouldBe(Bits(large.Y(i)));
            }
        }

        // The mixture's cluster is drawn by M: about a share p of the points, by the sixth draw.
        var clustered = Enumerable.Range(0, 500).Count(i => Variates(Seed.Default, i).M < Lab13.MixtureWeight);
        clustered.ShouldBeInRange(10, 45);
    }

    [Fact]
    public void Families_AreTheStatedTransformsOfTheStoredVariates()
    {
        foreach (var family in Families)
        {
            foreach (var rho in new[] { -0.99, -0.6, 0.0, 0.6, 0.99 })
            {
                foreach (var (scaleX, scaleY) in new[] { (1.0, 1.0), (2.0, 0.5), (0.5, 1.7) })
                {
                    var parameters = Small with { Family = family, Correlation = rho, ScaleX = scaleX, ScaleY = scaleY };
                    var run = new Lab13Run(parameters, Seed.Default);
                    for (var i = 0; i < parameters.Points; i++)
                    {
                        var (u, v) = Pair(parameters, Variates(Seed.Default, i));
                        var what = $"{family}, rho {rho}, sx {scaleX}, sy {scaleY}, point {i}";
                        Bits(run.X(i)).ShouldBe(Bits(scaleX * u), what);
                        Bits(run.Y(i)).ShouldBe(Bits(scaleY * v), what);
                    }
                }
            }
        }
    }

    [Fact]
    public void Mixture_AtRhoZero_EqualsNormalFamily()
    {
        var normal = new Lab13Run(Defaults with { Correlation = 0 }, Seed.Default);
        var mixture = new Lab13Run(Defaults with { Family = Lab13Family.Mixture, Correlation = 0 }, Seed.Default);

        for (var i = 0; i < Defaults.Points; i++)
        {
            Bits(mixture.X(i)).ShouldBe(Bits(normal.X(i)), $"x {i}");
            Bits(mixture.Y(i)).ShouldBe(Bits(normal.Y(i)), $"y {i}");
            mixture.InSlice(i).ShouldBe(normal.InSlice(i), $"slice {i}");
        }

        foreach (var k in new[] { 0, 1, 2, 20, Defaults.Points })
        {
            AssertValuesEqual(normal.Snapshot(k), mixture.Snapshot(k), compareTheory: false);
        }
    }

    [Fact]
    public void IndependentPair_IsSigmaTimesZ1AndZ2()
    {
        foreach (var family in Families)
        {
            foreach (var showsIndependent in new[] { false, true })
            {
                var parameters = Small with { Family = family, ScaleX = 2, ScaleY = 0.5, ShowsIndependent = showsIndependent };
                var run = new Lab13Run(parameters, Seed.Default);
                for (var i = 0; i < parameters.Points; i++)
                {
                    var variates = Variates(Seed.Default, i);
                    Bits(run.IndependentX(i)).ShouldBe(Bits(2 * variates.Z1), $"{family}, x {i}");
                    Bits(run.IndependentY(i)).ShouldBe(Bits(0.5 * variates.Z2), $"{family}, y {i}");
                }
            }
        }
    }

    [Fact]
    public void Mixture_StandardisedMeanAndVarianceAreZeroAndOne()
    {
        // An exact quadrature of the mixture: 80 points, 4 of them (the share p) in the cluster,
        // each group with Z1 and Z2 at every sign pair of +-1, so each group has mean 0 and
        // variance 1 per coordinate and no correlation, and W is unused.
        const int n = 80;
        var z1 = new double[n];
        var z2 = new double[n];
        var w = new double[n];
        var m = new double[n];
        for (var i = 0; i < n; i++)
        {
            z1[i] = (i & 1) == 0 ? 1 : -1;
            z2[i] = (i & 2) == 0 ? 1 : -1;
            w[i] = 3;
            m[i] = i < 4 ? 0 : 0.5;
        }

        foreach (var rho in new[] { -0.99, -0.6, -0.1, 0.1, 0.6, 0.99 })
        {
            var parameters = Defaults with { Family = Lab13Family.Mixture, Correlation = rho, Points = n };
            var run = Lab13Run.FromVariates(parameters, z1, z2, w, m);
            var u = Enumerable.Range(0, n).Select(run.X).ToArray();
            var v = Enumerable.Range(0, n).Select(run.Y).ToArray();

            // The population moments of the standardised pair: mean 0, variance 1, correlation rho.
            var what = $"rho {rho}";
            Math.Abs(u.Average()).ShouldBeLessThanOrEqualTo(1e-12, what);
            Math.Abs(v.Average()).ShouldBeLessThanOrEqualTo(1e-12, what);
            Close(u.Sum(x => x * x) / n, 1, what: what);
            Close(v.Sum(x => x * x) / n, 1, what: what);
            Close(u.Zip(v, (x, y) => x * y).Sum() / n, rho, what: what);

            // The snapshot's sample values (divisor k - 1) of the same points.
            var snapshot = run.Snapshot(n);
            Close(snapshot.VarianceX.Value, n / (n - 1.0), what: what);
            Close(snapshot.VarianceY.Value, n / (n - 1.0), what: what);
            Close(snapshot.Covariance.Value, rho * n / (n - 1.0), what: what);
            Close(snapshot.Correlation.Value, rho, what: what);
        }
    }

    // ---- Sample moments and Cholesky ----

    [Fact]
    public void Snapshot_IndependentOnWithOtherFamily_UsesTheCorrelatedPair()
    {
        foreach (var family in new[] { Lab13Family.StudentT, Lab13Family.Mixture, Lab13Family.Parabola })
        {
            var off = new Lab13Run(Small with { Family = family }, Seed.Default);
            var on = new Lab13Run(Small with { Family = family, ShowsIndependent = true }, Seed.Default);
            on.Parameters.IndependentView.ShouldBeFalse();

            for (var i = 0; i < Small.Points; i++)
            {
                on.InSlice(i).ShouldBe(off.InSlice(i), $"{family}, slice {i}");
            }

            foreach (var k in new[] { 0, 1, 2, 50, Small.Points })
            {
                AssertValuesEqual(off.Snapshot(k), on.Snapshot(k));
            }
        }
    }

    [Fact]
    public void Snapshot_TwoPoints_CorrelationIsWithinMinusOneAndOne()
    {
        foreach (var family in Families)
        {
            foreach (var rho in new[] { -0.99, 0.0, 0.6, 0.99 })
            {
                var parameters = Defaults with { Family = family, Correlation = rho, Points = 2 };
                var run = Lab13Run.Unfilled(parameters, new Seed(0));
                for (uint s = 0; s < 200; s++)
                {
                    run.Update(parameters, new Seed(s));
                    var correlation = run.Snapshot(2).Correlation;
                    correlation.IsDefined.ShouldBeTrue();
                    correlation.Value.ShouldBeInRange(-1, 1, $"{family}, rho {rho}, seed {s}");

                    // Two points lie on a line: r is +-1 up to rounding.
                    Math.Abs(correlation.Value).ShouldBeGreaterThan(1 - 1e-12, $"{family}, rho {rho}, seed {s}");
                }
            }
        }
    }

    [Fact]
    public void Snapshot_ExtremeVariates_AreFiniteOrCountedOutside()
    {
        // The extremes of valid draws: the largest normal and the smallest |normal|, so W, the sum
        // of three squares, at its smallest and the t factor at its largest (about 2e15).
        var largest = Normal.InverseCdf(Uniform.FromBits(ulong.MaxValue));
        var smallest = Math.Abs(Normal.InverseCdf(Uniform.FromBits(1UL << 63)));
        var wMin = 3 * smallest * smallest;
        var wMax = 3 * largest * largest;
        double[] z1 = [largest, -largest, smallest, -smallest, largest, -largest, 0.3, -0.2];
        double[] z2 = [largest, largest, -smallest, smallest, -largest, -largest, -0.7, 0.4];
        double[] w = [wMin, wMin, wMin, wMax, wMax, wMin, 3, wMin];
        double[] m = [0, 0.01, 0.5, 0.04, 0.99, 0, 0.2, 1 - 1e-16];

        foreach (var family in Families)
        {
            foreach (var rho in new[] { -0.99, 0.0, 0.99 })
            {
                foreach (var scale in new[] { 0.5, 2.0 })
                {
                    foreach (var (sliceCentre, showsIndependent) in new[] { (-2.5, false), (2.5, true), (0.0, false) })
                    {
                        var parameters = Defaults with
                        {
                            Family = family, Correlation = rho, ScaleX = scale, ScaleY = 2.5 - scale, Points = z1.Length,
                            SliceCentre = sliceCentre, ShowsIndependent = showsIndependent,
                        };
                        var run = Lab13Run.FromVariates(parameters, z1, z2, w, m);
                        var what = $"{family}, rho {rho}, s {scale}, x0 {sliceCentre}, z {showsIndependent}";
                        for (var i = 0; i < z1.Length; i++)
                        {
                            double.IsFinite(run.X(i)).ShouldBeTrue($"{what} x {i}");
                            double.IsFinite(run.Y(i)).ShouldBeTrue($"{what} y {i}");
                        }

                        foreach (var k in new[] { 0, 1, 2, 5, z1.Length })
                        {
                            var snapshot = run.Snapshot(k);
                            AssertAllFiniteOrUndefined(snapshot, $"{what} k {k}");
                            snapshot.MarginalX.Total.ShouldBe(k, what);
                            snapshot.MarginalY.Total.ShouldBe(k, what);
                            snapshot.SliceHistogram.Total.ShouldBe(snapshot.SliceCount, what);
                        }

                        // The extreme points lie beyond the axis range and are counted, not dropped.
                        var all = run.Snapshot(z1.Length);
                        (all.MarginalX.Below + all.MarginalX.Above).ShouldBeGreaterThan(0, what);
                    }
                }
            }
        }
    }

    [Fact]
    public void Snapshot_ScaleChange_LeavesRBitIdenticalAndScalesCovariance()
    {
        foreach (var family in Families)
        {
            var parameters = Defaults with { Family = family };
            var run = new Lab13Run(parameters, Seed.Default);
            var unit = run.Snapshot(parameters.Points);
            var items = run.ItemsComputed;

            foreach (var (scaleX, scaleY) in new[] { (2.0, 0.5), (0.5, 0.5), (1.3, 2.0) })
            {
                run.Update(parameters with { ScaleX = scaleX, ScaleY = scaleY }, Seed.Default);
                run.ItemsComputed.ShouldBe(items);
                var scaled = run.Snapshot(parameters.Points);
                var what = $"{family}, sx {scaleX}, sy {scaleY}";

                // LAB13-2: r is a function of the standardised pair only.
                Bits(scaled.Correlation.Value).ShouldBe(Bits(unit.Correlation.Value), what);
                Close(scaled.Covariance.Value, scaleX * scaleY * unit.Covariance.Value, what: what);
                Close(scaled.VarianceX.Value, scaleX * scaleX * unit.VarianceX.Value, what: what);
                Close(scaled.VarianceY.Value, scaleY * scaleY * unit.VarianceY.Value, what: what);
                Close(scaled.SampleL11.Value, scaleX * unit.SampleL11.Value, what: what);
                Close(scaled.SampleL21.Value, scaleY * unit.SampleL21.Value, what: what);
                Close(scaled.SampleL22.Value, scaleY * unit.SampleL22.Value, what: what);
            }
        }
    }

    [Fact]
    public void Snapshot_SampleCholesky_LTimesLTransposeIsSampleSigma()
    {
        foreach (var family in Families)
        {
            foreach (var rho in new[] { -0.99, 0.0, 0.6, 0.99 })
            {
                foreach (var (scaleX, scaleY) in new[] { (1.0, 1.0), (2.0, 0.5) })
                {
                    var parameters = Defaults with { Family = family, Correlation = rho, ScaleX = scaleX, ScaleY = scaleY };
                    var run = new Lab13Run(parameters, Seed.Default);
                    foreach (var k in new[] { 3, 20, parameters.Points })
                    {
                        var snapshot = run.Snapshot(k);
                        var what = $"{family}, rho {rho}, sx {scaleX}, sy {scaleY}, k {k}";
                        var s11 = snapshot.VarianceX.Value;
                        var s12 = snapshot.Covariance.Value;
                        var s22 = snapshot.VarianceY.Value;
                        var l11 = snapshot.SampleL11.Value;
                        var l21 = snapshot.SampleL21.Value;
                        var l22 = snapshot.SampleL22.Value;

                        // LAB13-3, entrywise; L is lower triangular with a positive diagonal.
                        Math.Abs((l11 * l11) - s11).ShouldBeLessThanOrEqualTo(1e-12 * s11, what);
                        Math.Abs((l21 * l11) - s12).ShouldBeLessThanOrEqualTo(1e-12 * Math.Sqrt(s11 * s22), what);
                        Math.Abs((l21 * l21) + (l22 * l22) - s22).ShouldBeLessThanOrEqualTo(1e-12 * s22, what);
                        l11.ShouldBeGreaterThan(0, what);
                        l22.ShouldBeGreaterThan(0, what);

                        // The sample matrix against direct two-pass moments.
                        var x = Enumerable.Range(0, k).Select(run.X).ToArray();
                        var y = Enumerable.Range(0, k).Select(run.Y).ToArray();
                        var (vx, vy, cxy) = TwoPassMoments(x, y);
                        Close(s11, vx, what: what);
                        Close(s22, vy, what: what);
                        Math.Abs(s12 - cxy).ShouldBeLessThanOrEqualTo(1e-12 * Math.Sqrt(vx * vy), what);
                    }
                }
            }
        }
    }

    [Fact]
    public void Snapshot_TwoPoints_SampleCholeskyIsSingular()
    {
        foreach (var family in Families)
        {
            foreach (var rho in new[] { -0.99, 0.0, 0.6 })
            {
                var parameters = Defaults with { Family = family, Correlation = rho, Points = 20 };
                var run = Lab13Run.Unfilled(parameters, new Seed(0));
                for (uint s = 0; s < 50; s++)
                {
                    run.Update(parameters, new Seed(s * 7919));
                    var snapshot = run.Snapshot(2);
                    var what = $"{family}, rho {rho}, seed {s * 7919}";
                    snapshot.Covariance.IsDefined.ShouldBeTrue(what);
                    snapshot.SampleL11.Reason.ShouldBe(new SingularCovariance(), what);
                    snapshot.SampleL21.Reason.ShouldBe(new SingularCovariance(), what);
                    snapshot.SampleL22.Reason.ShouldBe(new SingularCovariance(), what);

                    // Three points are not singular.
                    run.Snapshot(3).SampleL22.IsDefined.ShouldBeTrue(what);
                }
            }
        }
    }

    [Fact]
    public void Snapshot_BelowTwoPoints_IsUndefinedWithReason()
    {
        foreach (var family in Families)
        {
            var run = new Lab13Run(Small with { Family = family, SliceCentre = Variates(Seed.Default, 0).Z1 }, Seed.Default);
            foreach (var k in new[] { 0, 1 })
            {
                var snapshot = run.Snapshot(k);
                var what = $"{family}, k {k}";
                foreach (var estimate in new[]
                {
                    snapshot.Covariance, snapshot.Correlation, snapshot.VarianceX, snapshot.VarianceY,
                    snapshot.SampleL11, snapshot.SampleL21, snapshot.SampleL22,
                })
                {
                    estimate.Reason.ShouldBe(new NeedsAtLeastObservations(2), what);
                }

                snapshot.SliceStandardDeviation.Reason.ShouldBe(new NeedsAtLeastObservations(2), what);
            }

            // At 0 the slice is empty; at 1 the first point is in it (x0 is its Z1, the normal's U).
            run.Snapshot(0).SliceMean.Reason.ShouldBe(new NeedsAtLeastObservations(1));
            run.Snapshot(0).SliceCount.ShouldBe(0);
            if (family == Lab13Family.Normal)
            {
                run.Snapshot(1).SliceCount.ShouldBe(1);
                run.Snapshot(1).SliceMean.IsDefined.ShouldBeTrue();
            }
        }
    }

    [Fact]
    public void Snapshot_NoSpread_CorrelationNoSpreadAndLSingular()
    {
        const int n = 6;
        double[] same = [0.4, 0.4, 0.4, 0.4, 0.4, 0.4];
        double[] varied = [0.1, -1.2, 0.7, 2.0, -0.3, 0.5];
        double[] w = [3, 3, 3, 3, 3, 3];
        double[] m = [0.5, 0.5, 0.5, 0.5, 0.5, 0.5];

        // U constant (Z1 equal), then V constant (rho 0, Z2 equal).
        var cases = new (Lab13Parameters Parameters, double[] Z1, double[] Z2)[]
        {
            (Defaults with { Points = n }, same, varied),
            (Defaults with { Points = n, Family = Lab13Family.StudentT, Correlation = -0.5 }, same, varied),
            (Defaults with { Points = n, Correlation = 0, ScaleY = 2 }, varied, same),
        };

        foreach (var (parameters, z1, z2) in cases)
        {
            var run = Lab13Run.FromVariates(parameters, z1, z2, w, m);
            foreach (var k in new[] { 2, n })
            {
                var snapshot = run.Snapshot(k);
                var what = $"{parameters.Family}, rho {parameters.Correlation}, k {k}";
                snapshot.Correlation.Reason.ShouldBe(new NoSpread(), what);
                snapshot.SampleL11.Reason.ShouldBe(new SingularCovariance(), what);
                snapshot.SampleL21.Reason.ShouldBe(new SingularCovariance(), what);
                snapshot.SampleL22.Reason.ShouldBe(new SingularCovariance(), what);
                snapshot.Covariance.Value.ShouldBe(0, what);
                (snapshot.VarianceX.Value == 0 || snapshot.VarianceY.Value == 0).ShouldBeTrue(what);
            }

            // Below two points the count reason comes first.
            run.Snapshot(1).Correlation.Reason.ShouldBe(new NeedsAtLeastObservations(2));
            run.Snapshot(1).SampleL22.Reason.ShouldBe(new NeedsAtLeastObservations(2));
        }
    }

    // ---- Slice and histograms ----

    [Fact]
    public void Snapshot_Slice_IsPointsWithinHalfWidthOfX0()
    {
        foreach (var family in Families)
        {
            foreach (var sliceCentre in new[] { -2.5, -0.4, 0.0, 1.0, 2.5 })
            {
                var parameters = Defaults with { Family = family, SliceCentre = sliceCentre, ScaleY = 1.5 };
                var run = new Lab13Run(parameters, Seed.Default);
                foreach (var k in new[] { 20, parameters.Points })
                {
                    var inSlice = new List<double>();
                    for (var i = 0; i < k; i++)
                    {
                        var (u, v) = Pair(parameters, Variates(Seed.Default, i));
                        if (Math.Abs(u - sliceCentre) <= Lab13.SliceHalfWidth)
                        {
                            inSlice.Add(1.5 * v);
                        }
                    }

                    var snapshot = run.Snapshot(k);
                    var what = $"{family}, x0 {sliceCentre}, k {k}";
                    snapshot.SliceCount.ShouldBe(inSlice.Count, what);
                    if (inSlice.Count >= 1)
                    {
                        Close(snapshot.SliceMean.Value, inSlice.Average(), what: what);
                    }

                    if (inSlice.Count >= 2)
                    {
                        Close(snapshot.SliceStandardDeviation.Value, Math.Sqrt(TwoPass([.. inSlice]).Variance), what: what);
                    }
                }
            }
        }

        // At the defaults the slice is not empty.
        new Lab13Run(Defaults, Seed.Default).Snapshot(Defaults.Points).SliceCount.ShouldBeGreaterThan(20);
    }

    [Fact]
    public void Snapshot_Slice_FollowsShownPair()
    {
        var parameters = Defaults with { ShowsIndependent = true, ScaleX = 2, ScaleY = 0.5, SliceCentre = 0.5 };
        parameters.IndependentView.ShouldBeTrue();
        var run = new Lab13Run(parameters, Seed.Default);
        var correlated = new Lab13Run(parameters with { ShowsIndependent = false }, Seed.Default);

        var inSlice = new List<double>();
        for (var i = 0; i < parameters.Points; i++)
        {
            var variates = Variates(Seed.Default, i);
            var expected = Math.Abs(variates.Z1 - 0.5) <= Lab13.SliceHalfWidth;
            run.InSlice(i).ShouldBe(expected, $"point {i}");

            // The normal family's U is Z1: only the y side changes with z.
            correlated.InSlice(i).ShouldBe(expected, $"point {i}");
            if (expected)
            {
                inSlice.Add(0.5 * variates.Z2);
            }
        }

        var snapshot = run.Snapshot(parameters.Points);
        snapshot.SliceCount.ShouldBe(inSlice.Count);
        Close(snapshot.SliceMean.Value, inSlice.Average());
        Close(snapshot.SliceStandardDeviation.Value, Math.Sqrt(TwoPass([.. inSlice]).Variance));
        snapshot.SliceMean.Value.ShouldNotBe(correlated.Snapshot(parameters.Points).SliceMean.Value);

        // The moments stay those of the correlated pair: z is a view.
        AssertEstimateEqual(correlated.Snapshot(parameters.Points).Correlation, snapshot.Correlation, "r");
        AssertEstimateEqual(correlated.Snapshot(parameters.Points).Covariance, snapshot.Covariance, "covariance");
    }

    [Fact]
    public void Snapshot_SliceEmptyOrOnePoint_IsUndefinedWithReason()
    {
        double[] z1 = [0.1, -0.3, 0.2, 2.4];
        double[] z2 = [0.5, 0.6, -0.4, 0.9];
        double[] w = [3, 3, 3, 3];
        double[] m = [0.5, 0.5, 0.5, 0.5];

        // x0 2.5: only the fourth point is within the half-width; x0 -2.5: none.
        var run = Lab13Run.FromVariates(Defaults with { Points = 4, SliceCentre = 2.5 }, z1, z2, w, m);
        var empty = run.Snapshot(3);
        empty.SliceCount.ShouldBe(0);
        empty.SliceMean.Reason.ShouldBe(new NeedsAtLeastObservations(1));
        empty.SliceStandardDeviation.Reason.ShouldBe(new NeedsAtLeastObservations(2));
        empty.SliceHistogram.Total.ShouldBe(0);

        var one = run.Snapshot(4);
        one.SliceCount.ShouldBe(1);
        Bits(one.SliceMean.Value).ShouldBe(Bits(run.Y(3)));
        one.SliceStandardDeviation.Reason.ShouldBe(new NeedsAtLeastObservations(2));
        one.SliceHistogram.Total.ShouldBe(1);

        run.Retarget(Defaults with { Points = 4, SliceCentre = -2.5 }, Seed.Default);
        var none = run.Snapshot(4);
        none.SliceCount.ShouldBe(0);
        none.SliceMean.Reason.ShouldBe(new NeedsAtLeastObservations(1));
    }

    [Fact]
    public void Snapshot_Histograms_AreShownPairAndSliceOverTheFixedRange()
    {
        foreach (var family in Families)
        {
            foreach (var showsIndependent in new[] { false, true })
            {
                var parameters = Defaults with { Family = family, ScaleX = 0.5, ScaleY = 2, ShowsIndependent = showsIndependent };
                var run = new Lab13Run(parameters, Seed.Default);
                var snapshot = run.Snapshot(parameters.Points);
                var what = $"{family}, z {showsIndependent}";

                var marginalX = new ContinuousHistogram(-4.5 * 0.5, 4.5 * 0.5, 36);
                var marginalY = new ContinuousHistogram(-4.5 * 2, 4.5 * 2, 36);
                var slice = new ContinuousHistogram(-4.5 * 2, 4.5 * 2, 24);
                for (var i = 0; i < parameters.Points; i++)
                {
                    var variates = Variates(Seed.Default, i);
                    var (u, v) = Pair(parameters, variates);
                    var (x, y) = parameters.IndependentView ? (variates.Z1, variates.Z2) : (u, v);
                    marginalX.Add(0.5 * x);
                    marginalY.Add(2 * y);
                    if (Math.Abs(x - parameters.SliceCentre) <= Lab13.SliceHalfWidth)
                    {
                        slice.Add(2 * y);
                    }
                }

                AssertHistogramEqual(marginalX, snapshot.MarginalX, $"{what}, x");
                AssertHistogramEqual(marginalY, snapshot.MarginalY, $"{what}, y");
                AssertHistogramEqual(slice, snapshot.SliceHistogram, $"{what}, slice");
                snapshot.MarginalX.Total.ShouldBe(parameters.Points);
                snapshot.SliceHistogram.Total.ShouldBe(snapshot.SliceCount);
            }
        }
    }

    [Fact]
    public void InSlice_MatchesSnapshotSliceCount()
    {
        foreach (var family in Families)
        {
            foreach (var sliceCentre in new[] { -1.0, 0.25, 2.0 })
            {
                foreach (var showsIndependent in new[] { false, true })
                {
                    var parameters = Defaults with { Family = family, SliceCentre = sliceCentre, ShowsIndependent = showsIndependent };
                    var run = new Lab13Run(parameters, Seed.Default);
                    foreach (var k in new[] { 0, 1, 37, parameters.Points })
                    {
                        var count = Enumerable.Range(0, k).Count(run.InSlice);
                        run.Snapshot(k).SliceCount.ShouldBe(count, $"{family}, x0 {sliceCentre}, z {showsIndependent}, k {k}");
                    }
                }
            }
        }
    }

    // ---- Snapshots ----

    [Fact]
    public void Snapshot_ModelOrViewChange_ComputesNoItem()
    {
        var changes = new Func<Lab13Parameters, Lab13Parameters>[]
        {
            p => p with { Family = Lab13Family.StudentT },
            p => p with { Family = Lab13Family.Parabola },
            p => p with { Correlation = -0.3 },
            p => p with { ScaleX = 2 },
            p => p with { ScaleY = 0.5 },
            p => p with { SliceCentre = -1.5 },
            p => p with { Family = Lab13Family.Normal, ShowsIndependent = true },
            p => p with { ShowsEllipses = false },
            p => p with { Family = Lab13Family.Mixture, Correlation = 0.9 },
        };

        var run = Lab13Run.Unfilled(Small, Seed.Default);
        run.Fill(70, int.MaxValue);
        var items = run.ItemsComputed;
        foreach (var change in changes)
        {
            var parameters = change(run.Parameters);
            run.Retarget(parameters, Seed.Default);
            run.ItemsComputed.ShouldBe(items, parameters.ToString());
            run.Ready.ShouldBe(70, parameters.ToString());

            var fresh = new Lab13Run(parameters, Seed.Default);
            AssertSnapshotEqual(fresh.Snapshot(70), run.Snapshot(70));
            run.ItemsComputed.ShouldBe(items, parameters.ToString());
        }
    }

    [Fact]
    public void Snapshot_EachCall_ReturnsFreshObjects()
    {
        var run = new Lab13Run(Small, Seed.Default);

        var first = run.Snapshot(60);
        var second = run.Snapshot(60);

        first.ShouldNotBeSameAs(second);
        first.MarginalX.ShouldNotBeSameAs(second.MarginalX);
        first.MarginalY.ShouldNotBeSameAs(second.MarginalY);
        first.SliceHistogram.ShouldNotBeSameAs(second.SliceHistogram);
        first.Theory.ShouldNotBeSameAs(second.Theory);
        AssertSnapshotEqual(first, second);

        // Writing into one snapshot's histogram leaves the other and the run as they were.
        first.MarginalX.Add(0);
        first.SliceHistogram.Add(0);
        AssertSnapshotEqual(second, run.Snapshot(60));

        // A later change of the run leaves an earlier snapshot as it was.
        run.Update(Small with { Correlation = -0.9, Points = 70 }, OtherSeed);
        AssertSnapshotEqual(new Lab13Run(Small, Seed.Default).Snapshot(60), second);
    }

    [Fact]
    public void Snapshot_ProgressOutOfRangeOrBeyondReady_Throws()
    {
        var run = Lab13Run.Unfilled(Small, Seed.Default);
        run.Fill(50, int.MaxValue);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(Small.Points + 1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(Small.Points + 1)).ParamName.ShouldBe("progress");
        Should.Throw<InvalidOperationException>(() => run.Snapshot(51));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(Small.Points));
        Should.NotThrow(() => run.Snapshot(50));
        Should.NotThrow(() => run.Provisional(Small.Points));
    }

    [Fact]
    public void Provisional_AboveReady_TakesValuesAtReady()
    {
        var run = Lab13Run.Unfilled(Small, Seed.Default);

        // Nothing ready: every provisional value is the one at 0.
        var none = run.Provisional(80);
        none.Progress.ShouldBe(80);
        none.Prefix.ShouldBe(0);
        none.IsProvisional.ShouldBeTrue();
        AssertValuesEqual(run.Snapshot(0), none);

        run.Fill(63, int.MaxValue);
        var atReady = run.Snapshot(63);
        foreach (var k in new[] { 64, 90, 100 })
        {
            var provisional = run.Provisional(k);
            provisional.Progress.ShouldBe(k);
            provisional.Prefix.ShouldBe(63);
            provisional.IsProvisional.ShouldBeTrue();
            AssertValuesEqual(atReady, provisional);
        }

        // At or below Ready it is the snapshot.
        foreach (var k in new[] { 0, 1, 2, 40, 63 })
        {
            var provisional = run.Provisional(k);
            provisional.IsProvisional.ShouldBeFalse();
            AssertSnapshotEqual(run.Snapshot(k), provisional);
        }

        // Provisional writes nothing: the run still fills to the fresh run's values.
        run.Ready.ShouldBe(63);
        run.Fill(run.Max, int.MaxValue);
        AssertSnapshotEqual(new Lab13Run(Small, Seed.Default).Snapshot(100), run.Provisional(100));
    }

    // ---- Fill ----

    [Fact]
    public void Fill_StopsAtTargetAndMaxItems_ReturnsReady()
    {
        var run = Lab13Run.Unfilled(Small, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Max.ShouldBe(100);
        run.IsComplete.ShouldBeFalse();

        run.Fill(40, int.MaxValue).ShouldBe(40);
        run.ItemsComputed.ShouldBe(40);
        run.Fill(20, int.MaxValue).ShouldBe(40);
        run.Fill(100, 0).ShouldBe(40);

        // A point costs 1 item: a cap of 2 completes two points.
        run.Fill(100, 2).ShouldBe(42);
        run.ItemsComputed.ShouldBe(42);
        run.Fill(77, int.MaxValue).ShouldBe(77);
        run.IsComplete.ShouldBeFalse();

        // The target is capped at Max, and maxItems near int.MaxValue does not overflow.
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(100);
        run.IsComplete.ShouldBeTrue();
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(100);
        run.ItemsComputed.ShouldBe(100);
        AssertSameValues(new Lab13Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Fill_InChunksOfAnySize_EqualsUpdate()
    {
        var parameters = Small with { Family = Lab13Family.Mixture, Correlation = -0.7, Points = 97 };
        var updated = new Lab13Run(parameters, Seed.Default);

        foreach (var chunk in new[] { 1, 6, 7, 33, 96, 97, 1_000, int.MaxValue })
        {
            var run = Lab13Run.Unfilled(parameters, Seed.Default);
            while (!run.IsComplete)
            {
                var before = run.Ready;
                var ready = run.Fill(run.Max, chunk);
                ready.ShouldBe(run.Ready);
                (ready - before).ShouldBe((int)Math.Min(chunk, (long)run.Max - before), $"chunk {chunk}");
            }

            AssertSameValues(updated, run);
            run.ItemsComputed.ShouldBe(updated.ItemsComputed);
        }
    }

    [Fact]
    public void Fill_NegativeArguments_Throw()
    {
        var run = Lab13Run.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(-1, 10)).ParamName.ShouldBe("target");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(10, -1)).ParamName.ShouldBe("maxItems");
        run.Ready.ShouldBe(0);
        run.ItemsComputed.ShouldBe(0);
    }

    // ---- Construction ----

    [Fact]
    public void Constructor_LeavesRunComplete()
    {
        var run = new Lab13Run(Small, Seed.Default);
        run.Max.ShouldBe(Small.Points);
        run.Ready.ShouldBe(run.Max);
        run.IsComplete.ShouldBeTrue();
        run.ItemsComputed.ShouldBe(Small.Points);
        run.Parameters.ShouldBe(Small);
        run.Seed.ShouldBe(Seed.Default);
        run.Snapshot(run.Max).Prefix.ShouldBe(Small.Points);

        Should.Throw<ArgumentNullException>(() => new Lab13Run(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => new Lab13Run(Small with { Points = 1 }, Seed.Default));
    }

    [Fact]
    public void Unfilled_ReadyIsZeroAndComputesNothing()
    {
        foreach (var parameters in new[] { Small, Defaults, Defaults with { Points = 5_000 } })
        {
            var run = Lab13Run.Unfilled(parameters, Seed.Default);

            run.Parameters.ShouldBe(parameters);
            run.Seed.ShouldBe(Seed.Default);
            run.Max.ShouldBe(parameters.Points);
            run.Ready.ShouldBe(0);
            run.IsComplete.ShouldBeFalse();
            run.ItemsComputed.ShouldBe(0);
            Should.Throw<InvalidOperationException>(() => run.X(0));
            run.Snapshot(0).Prefix.ShouldBe(0);
        }

        Should.Throw<ArgumentNullException>(() => Lab13Run.Unfilled(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab13Run.Unfilled(Small with { Points = 1 }, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab13Run.Unfilled(Small with { Points = 5_001 }, Seed.Default));
    }

    // ---- Retarget and Update ----

    [Fact]
    public void Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged()
    {
        var run = Lab13Run.Unfilled(Small, Seed.Default);
        run.Fill(70, int.MaxValue);
        var items = run.ItemsComputed;
        var expected = run.Snapshot(70);

        Should.Throw<ArgumentNullException>(() => run.Retarget(null!, OtherSeed));
        AssertUnchanged(run, expected, items);

        var invalid = new[]
        {
            Small with { Correlation = 1 },
            Small with { Family = Lab13Family.Mixture, Correlation = -0.995 },
            Small with { Correlation = double.NaN },
            Small with { ScaleX = 3 },
            Small with { ScaleY = 0.4 },
            Small with { Points = 1 },
            Small with { Points = 5_001 },
            Small with { SliceCentre = 3 },
            Small with { Family = (Lab13Family)4 },
        };
        foreach (var parameters in invalid)
        {
            Should.Throw<ArgumentException>(() => run.Retarget(parameters, OtherSeed), parameters.ToString());
            AssertUnchanged(run, expected, items);
            Should.Throw<ArgumentException>(() => run.Update(parameters, OtherSeed), parameters.ToString());
            AssertUnchanged(run, expected, items);
        }

        // rho does not apply to the parabola: it is carried, not checked (DEC-29).
        Should.NotThrow(() => run.Retarget(Small with { Family = Lab13Family.Parabola, Correlation = 1 }, Seed.Default));
    }

    [Fact]
    public void Retarget_SeedChange_ResetsReadyToZero()
    {
        var run = new Lab13Run(Small, Seed.Default);
        var items = run.ItemsComputed;

        run.Retarget(Small, OtherSeed);
        run.Ready.ShouldBe(0);
        run.ItemsComputed.ShouldBe(items);
        Should.Throw<InvalidOperationException>(() => run.X(0));

        run.Fill(run.Max, int.MaxValue);
        (run.ItemsComputed - items).ShouldBe(Small.Points);
        AssertSameValues(new Lab13Run(Small, OtherSeed), run);

        // Back to the first seed: drawn again, the same values.
        run.Update(Small, Seed.Default);
        AssertSameValues(new Lab13Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Update_PointsGrownThenShrunk_RestoresIdenticalSnapshots()
    {
        var original = new Lab13Run(Small, Seed.Default);
        var run = new Lab13Run(Small, Seed.Default);
        var items = run.ItemsComputed;

        // Grown: only the new points are drawn; the leading values do not change.
        run.Update(Small with { Points = 250 }, Seed.Default);
        (run.ItemsComputed - items).ShouldBe(150);
        for (var k = 0; k <= Small.Points; k++)
        {
            AssertValuesEqual(original.Snapshot(k), run.Snapshot(k));
        }

        // Shrunk back: nothing drawn, the original run again.
        run.Update(Small, Seed.Default);
        (run.ItemsComputed - items).ShouldBe(150);
        AssertSameValues(original, run);

        // Shrunk then grown: the kept points are not drawn again.
        run.Update(Small with { Points = 30 }, Seed.Default);
        run.Update(Small with { Points = 250 }, Seed.Default);
        (run.ItemsComputed - items).ShouldBe(150);
        AssertSameValues(new Lab13Run(Small with { Points = 250 }, Seed.Default), run);
    }

    [Fact]
    public void Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs()
    {
        var changes = new (Func<Lab13Parameters, Lab13Parameters> Change, Seed Seed)[]
        {
            (p => p with { Family = Lab13Family.StudentT, Correlation = -0.4 }, Seed.Default),
            (p => p with { Points = 90 }, Seed.Default),
            (p => p with { Points = 47 }, new Seed(7)),
            (p => p with { ScaleX = 2, Points = 40 }, new Seed(7)),
            (p => p with { Points = 3, Family = Lab13Family.Mixture }, new Seed(7)),
            (p => p with { Correlation = 0.99, Points = 100 }, new Seed(7)),
            (p => p with { Points = 80, Family = Lab13Family.Normal, ShowsIndependent = true }, Seed.Default),
            (p => p with { Family = Lab13Family.Parabola, Points = 10 }, new Seed(0xdeadbeef)),
            (p => p with { SliceCentre = -2, Points = 71 }, new Seed(0xdeadbeef)),
            (p => p with { ShowsEllipses = false, ScaleY = 0.5, Points = 99 }, new Seed(0xdeadbeef)),
            (p => p with { Family = Lab13Family.Normal, ShowsIndependent = false }, new Seed(1)),
            (p => p, Seed.Default),
        };

        var run = new Lab13Run(Small, Seed.Default);
        foreach (var (change, seed) in changes)
        {
            var parameters = change(run.Parameters);
            run.Update(parameters, seed);
            AssertSameValues(new Lab13Run(parameters, seed), run);
        }
    }

    [Fact]
    public void Update_ParameterRangeCorners_DoNotThrowAndValuesAreFiniteOrUndefined()
    {
        var corners = (
            from family in Families
            from rho in new[] { -0.99, 0.99 }
            from sx in new[] { 0.5, 2.0 }
            from sy in new[] { 0.5, 2.0 }
            from x0 in new[] { -2.5, 2.5 }
            from z in new[] { false, true }
            select (family, rho, sx, sy, x0, z)).ToArray();
        corners.Length.ShouldBe(128);

        foreach (var n in new[] { 2, 5_000 })
        {
            var run = Lab13Run.Unfilled(Defaults with { Points = n }, Seed.Default);
            foreach (var (family, rho, sx, sy, x0, z) in corners)
            {
                var parameters = Defaults with
                {
                    Family = family, Correlation = rho, ScaleX = sx, ScaleY = sy, SliceCentre = x0, ShowsIndependent = z, Points = n,
                };
                var what = $"(n {n}, {family}, rho {rho}, sx {sx}, sy {sy}, x0 {x0}, z {z})";
                Should.NotThrow(() => run.Update(parameters, Seed.Default));
                run.IsComplete.ShouldBeTrue();

                foreach (var k in new[] { 0, 1, 2, n / 2, n })
                {
                    AssertAllFiniteOrUndefined(run.Snapshot(k), $"{what} k {k}");
                }

                foreach (var i in new[] { 0, n - 1 })
                {
                    double.IsFinite(run.X(i)).ShouldBeTrue(what);
                    double.IsFinite(run.Y(i)).ShouldBeTrue(what);
                }
            }
        }
    }

    // ---- Accessors ----

    [Fact]
    public void Accessors_OutsideN_ThrowArgumentOutOfRange()
    {
        var run = new Lab13Run(Small, Seed.Default);
        foreach (var access in Accessors(run))
        {
            Should.Throw<ArgumentOutOfRangeException>(() => access(-1)).ParamName.ShouldBe("point");
            Should.Throw<ArgumentOutOfRangeException>(() => access(Small.Points)).ParamName.ShouldBe("point");
            Should.Throw<ArgumentOutOfRangeException>(() => access(int.MaxValue)).ParamName.ShouldBe("point");
        }

        // Beyond n stays ArgumentOutOfRangeException, also for points kept after a shrink.
        run.Retarget(Small with { Points = 40 }, Seed.Default);
        foreach (var access in Accessors(run))
        {
            Should.Throw<ArgumentOutOfRangeException>(() => access(40)).ParamName.ShouldBe("point");
            Should.NotThrow(() => access(39));
        }
    }

    [Fact]
    public void Accessors_AtOrAboveReady_ThrowInvalidOperation()
    {
        var run = Lab13Run.Unfilled(Small, Seed.Default);
        foreach (var access in Accessors(run))
        {
            Should.Throw<InvalidOperationException>(() => access(0));
        }

        run.Fill(10, int.MaxValue);
        foreach (var access in Accessors(run))
        {
            Should.NotThrow(() => access(9));
            Should.Throw<InvalidOperationException>(() => access(10));
            Should.Throw<InvalidOperationException>(() => access(Small.Points - 1));
        }

        // A seed change makes every point not ready again.
        run.Retarget(Small, OtherSeed);
        foreach (var access in Accessors(run))
        {
            Should.Throw<InvalidOperationException>(() => access(0));
        }
    }

    [Fact]
    public void Accessors_DoNotAllocate()
    {
        foreach (var family in Families)
        {
            var run = new Lab13Run(Small with { Family = family }, Seed.Default);

            var sum = 0.0;
            Allocations.Minimum(() => sum += Read(run)).ShouldBe(0L, family.ToString());
            double.IsFinite(sum).ShouldBeTrue();
        }

        static double Read(Lab13Run run)
        {
            var total = 0.0;
            for (var i = 0; i < run.Max; i++)
            {
                total += run.X(i) + run.Y(i) + run.IndependentX(i) + run.IndependentY(i) + (run.InSlice(i) ? 1 : 0);
            }

            return total;
        }
    }

    // ---- Helpers ----

    private sealed record PointVariates(double Z1, double Z2, double W, double M);

    // Point i's variates by the stated draw order: Z1, Z2, G1, G2, G3 normals, then M uniform.
    private static PointVariates Variates(Seed seed, int i)
    {
        var generator = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab13", "point"), (ulong)i));
        var z1 = generator.NextNormal();
        var z2 = generator.NextNormal();
        var g1 = generator.NextNormal();
        var g2 = generator.NextNormal();
        var g3 = generator.NextNormal();
        var m = generator.NextUniform();
        return new PointVariates(z1, z2, (g1 * g1) + (g2 * g2) + (g3 * g3), m);
    }

    // The family's standardised pair (U, V) by spec Q-063's Domain item 3.
    private static (double U, double V) Pair(Lab13Parameters parameters, PointVariates variates)
    {
        var (z1, z2, w, m) = (variates.Z1, variates.Z2, variates.W, variates.M);
        var rho = parameters.Correlation;
        switch (parameters.Family)
        {
            case Lab13Family.Normal:
                return (z1, (rho * z1) + (Math.Sqrt(1 - (rho * rho)) * z2));
            case Lab13Family.StudentT:
                var factor = Math.Sqrt(1.0 / w);
                return (z1 * factor, ((rho * z1) + (Math.Sqrt(1 - (rho * rho)) * z2)) * factor);
            case Lab13Family.Mixture:
                const double p = 0.05;
                const double b = p * (1 - p);
                var d = Math.Sqrt(Math.Abs(rho) / (b * (1 - Math.Abs(rho))));
                var s = rho < 0 ? -1.0 : 1.0;
                var (rawX, rawY) = m >= p ? (z1, z2) : (d + z1, (s * d) + z2);
                var norm = Math.Sqrt(1 + (b * d * d));
                return ((rawX - (p * d)) / norm, (rawY - (p * (s * d))) / norm);
            default:
                return (z1, ((z1 * z1) - 1 + (0.5 * z2)) / Math.Sqrt(2.25));
        }
    }

    private static Func<int, object>[] Accessors(Lab13Run run) =>
    [
        i => run.X(i),
        i => run.Y(i),
        i => run.IndependentX(i),
        i => run.IndependentY(i),
        i => run.InSlice(i),
    ];

    private static IEnumerable<(Estimate Estimate, string Name)> Estimates(Lab13Snapshot snapshot)
    {
        yield return (snapshot.Covariance, "covariance");
        yield return (snapshot.Correlation, "correlation");
        yield return (snapshot.VarianceX, "variance x");
        yield return (snapshot.VarianceY, "variance y");
        yield return (snapshot.SampleL11, "L11");
        yield return (snapshot.SampleL21, "L21");
        yield return (snapshot.SampleL22, "L22");
        yield return (snapshot.SliceMean, "slice mean");
        yield return (snapshot.SliceStandardDeviation, "slice SD");
    }

    private static void AssertAllFiniteOrUndefined(Lab13Snapshot snapshot, string what)
    {
        foreach (var (estimate, name) in Estimates(snapshot))
        {
            if (estimate.IsDefined)
            {
                double.IsFinite(estimate.Value).ShouldBeTrue($"{what} {name}");
            }
            else
            {
                estimate.Reason.ShouldNotBeNull($"{what} {name}");
            }
        }

        if (snapshot.Correlation.IsDefined)
        {
            snapshot.Correlation.Value.ShouldBeInRange(-1, 1, what);
        }
    }

    // A failed Retarget left the inputs, the ready prefix and every value as they were.
    private static void AssertUnchanged(Lab13Run run, Lab13Snapshot expected, long items)
    {
        run.Parameters.ShouldBe(Small);
        run.Seed.ShouldBe(Seed.Default);
        run.Max.ShouldBe(Small.Points);
        run.Ready.ShouldBe(expected.Prefix);
        run.ItemsComputed.ShouldBe(items);
        AssertSnapshotEqual(expected, run.Snapshot(expected.Prefix));
    }

    // The same inputs, ready prefix and every ready point and snapshot, bitwise.
    private static void AssertSameValues(Lab13Run expected, Lab13Run actual)
    {
        actual.Parameters.ShouldBe(expected.Parameters);
        actual.Seed.ShouldBe(expected.Seed);
        actual.Max.ShouldBe(expected.Max);
        actual.Ready.ShouldBe(expected.Ready);
        for (var i = 0; i < expected.Ready; i++)
        {
            Bits(actual.X(i)).ShouldBe(Bits(expected.X(i)), $"x {i}");
            Bits(actual.Y(i)).ShouldBe(Bits(expected.Y(i)), $"y {i}");
            Bits(actual.IndependentX(i)).ShouldBe(Bits(expected.IndependentX(i)), $"independent x {i}");
            Bits(actual.IndependentY(i)).ShouldBe(Bits(expected.IndependentY(i)), $"independent y {i}");
            actual.InSlice(i).ShouldBe(expected.InSlice(i), $"in slice {i}");
        }

        foreach (var k in new[] { 0, 1, 2, expected.Ready / 2, expected.Ready }.Where(k => k <= expected.Ready).Distinct())
        {
            AssertSnapshotEqual(expected.Snapshot(k), actual.Snapshot(k));
        }
    }

    // Every value of two snapshots, bitwise, with their progress and prefix.
    private static void AssertSnapshotEqual(Lab13Snapshot expected, Lab13Snapshot actual)
    {
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.IsProvisional.ShouldBe(expected.IsProvisional);
        AssertValuesEqual(expected, actual);
    }

    // Every value of two snapshots, bitwise, whatever their progress.
    private static void AssertValuesEqual(Lab13Snapshot expected, Lab13Snapshot actual, bool compareTheory = true)
    {
        var expectedEstimates = Estimates(expected).ToArray();
        var actualEstimates = Estimates(actual).ToArray();
        for (var i = 0; i < expectedEstimates.Length; i++)
        {
            AssertEstimateEqual(expectedEstimates[i].Estimate, actualEstimates[i].Estimate, expectedEstimates[i].Name);
        }

        actual.SliceCount.ShouldBe(expected.SliceCount, "slice count");
        AssertHistogramEqual(expected.MarginalX, actual.MarginalX, "marginal x");
        AssertHistogramEqual(expected.MarginalY, actual.MarginalY, "marginal y");
        AssertHistogramEqual(expected.SliceHistogram, actual.SliceHistogram, "slice histogram");
        if (compareTheory)
        {
            actual.Theory.ShouldBe(expected.Theory, "theory");
        }
    }

    private static void AssertHistogramEqual(ContinuousHistogram expected, ContinuousHistogram actual, string what)
    {
        actual.Counts.ToArray().ShouldBe(expected.Counts.ToArray(), $"{what} counts");
        for (var i = 0; i <= expected.Counts.Length; i++)
        {
            Bits(actual.Edge(i)).ShouldBe(Bits(expected.Edge(i)), $"{what} edge {i}");
        }

        actual.Below.ShouldBe(expected.Below, $"{what} below");
        actual.Above.ShouldBe(expected.Above, $"{what} above");
    }

    private static void AssertEstimateEqual(Estimate expected, Estimate actual, string what)
    {
        actual.IsDefined.ShouldBe(expected.IsDefined, what);
        if (expected.IsDefined)
        {
            Bits(actual.Value).ShouldBe(Bits(expected.Value), what);
        }
        else
        {
            actual.Reason.ShouldBe(expected.Reason, what);
        }
    }

    private static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);

    private static void Close(double actual, double expected, double relative = 1e-12, string? what = null)
    {
        var tolerance = Math.Abs(expected) < 1 ? relative : relative * Math.Abs(expected);
        actual.ShouldBe(expected, tolerance, what);
    }

    private static (double Mean, double Variance) TwoPass(double[] values)
    {
        var mean = values.Average();
        var variance = values.Sum(x => (x - mean) * (x - mean)) / (values.Length - 1);
        return (mean, variance);
    }

    // The two-pass sample variances and covariance (divisor k - 1).
    private static (double VarianceX, double VarianceY, double Covariance) TwoPassMoments(double[] x, double[] y)
    {
        var meanX = x.Average();
        var meanY = y.Average();
        var sxx = 0.0;
        var syy = 0.0;
        var sxy = 0.0;
        for (var i = 0; i < x.Length; i++)
        {
            sxx += (x[i] - meanX) * (x[i] - meanX);
            syy += (y[i] - meanY) * (y[i] - meanY);
            sxy += (x[i] - meanX) * (y[i] - meanY);
        }

        return (sxx / (x.Length - 1), syy / (x.Length - 1), sxy / (x.Length - 1));
    }

    // ---- Pinned v1 values ----

    // The pinned run: seed 3f9a01c2 (spec Q-063, Acceptance).
    private static readonly Seed GoldenSeed = new(0x3f9a01c2);

    // A point's x and y.
    private sealed record GoldenPoint(int Point, double X, double Y);

    // The estimates in the order of Estimates() (NaN is an undefined estimate), the slice count and
    // each histogram as "below|above|counts".
    private sealed record GoldenAt(int K, double[] Values, int SliceCount, string MarginalX, string MarginalY, string Slice);

    private sealed record Golden(GoldenPoint[] Points, GoldenAt[] At);

    private static void AssertMatchesGolden(Lab13Parameters parameters, Golden golden)
    {
        var run = new Lab13Run(parameters, GoldenSeed);

        golden.Points.Select(g => g.Point).ShouldBe([0, 1, 2, 3, 4]);
        foreach (var point in golden.Points)
        {
            Close(run.X(point.Point), point.X, what: $"x {point.Point}");
            Close(run.Y(point.Point), point.Y, what: $"y {point.Point}");
        }

        golden.At.Select(g => g.K).ShouldBe([2, 20, 500]);
        foreach (var at in golden.At)
        {
            var snapshot = run.Snapshot(at.K);
            var what = $"k = {at.K}";
            var estimates = Estimates(snapshot).ToArray();
            estimates.Length.ShouldBe(at.Values.Length, what);
            for (var i = 0; i < estimates.Length; i++)
            {
                var (estimate, name) = estimates[i];
                if (double.IsNaN(at.Values[i]))
                {
                    estimate.IsDefined.ShouldBeFalse($"{what}, {name}");
                }
                else
                {
                    estimate.IsDefined.ShouldBeTrue($"{what}, {name}");
                    Close(estimate.Value, at.Values[i], what: $"{what}, {name}");
                }
            }

            snapshot.SliceCount.ShouldBe(at.SliceCount, what);
            HistogramText(snapshot.MarginalX).ShouldBe(at.MarginalX, $"{what}, marginal x");
            HistogramText(snapshot.MarginalY).ShouldBe(at.MarginalY, $"{what}, marginal y");
            HistogramText(snapshot.SliceHistogram).ShouldBe(at.Slice, $"{what}, slice");
        }
    }

    private static string HistogramText(ContinuousHistogram histogram) =>
        $"{histogram.Below}|{histogram.Above}|{string.Join(",", histogram.Counts.ToArray())}";

    [Fact]
    public void Snapshot_Defaults_MatchesPinnedV1GoldenValues() => AssertMatchesGolden(Defaults, DefaultsGolden);

    [Theory]
    [InlineData(Lab13Family.StudentT)]
    [InlineData(Lab13Family.Mixture)]
    [InlineData(Lab13Family.Parabola)]
    public void Snapshot_EveryFamily_MatchesPinnedV1GoldenValues(Lab13Family family) =>
        AssertMatchesGolden(Defaults with { Family = family }, FamilyGoldens[family]);

    private static readonly Golden DefaultsGolden =
        new(
            [
                new(0, -0.8047928988237483, -0.8393624855356031),
                new(1, -1.8751128210658734, -0.13093596298744248),
                new(2, -0.5520100890483105, -0.4442783239739407),
                new(3, 0.3750998330663854, -1.2629359871003227),
                new(4, -0.33406008566611073, -0.43579696862990347),
            ],
            [
                new(2,
                    [-0.3791215102640032, -1, 0.5727923679741945, 0.25093406892483977, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN],
                    0,
                    "0|0|0,0,0,0,0,0,0,0,0,0,1,0,0,0,1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0",
                    "0|0|0,0,0,0,0,0,0,0,0,0,0,0,0,0,1,0,0,1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0",
                    "0|0|0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0"),
                new(20,
                    [0.5169530028649333, 0.49933010245435333, 0.8822610146692346, 1.2148692470494442, 0.9392875037331406, 0.5503671674650575, 0.9549687052599858, 1.155164163720308, 0.9597844796785611],
                    4,
                    "0|0|0,0,0,0,0,0,0,0,0,1,1,1,0,0,1,2,2,1,2,3,2,3,1,0,0,0,0,0,0,0,0,0,0,0,0,0",
                    "0|0|0,0,0,0,0,0,0,0,0,1,0,1,1,1,1,2,2,1,2,1,2,2,1,0,1,0,1,0,0,0,0,0,0,0,0,0",
                    "0|0|0,0,0,0,0,0,0,0,0,0,0,0,1,1,0,0,1,1,0,0,0,0,0,0"),
                new(500,
                    [0.5610887338651102, 0.5621096569338184, 0.979721150382984, 1.0169943038411764, 0.9898086433159614, 0.5668658660985267, 0.8340607853709127, 0.5351444870739289, 0.9855065220359746],
                    51,
                    "0|0|0,0,0,0,1,0,1,3,2,2,10,15,16,29,34,55,46,47,51,49,26,24,27,32,14,8,6,1,1,0,0,0,0,0,0,0",
                    "0|0|0,0,0,0,0,0,0,1,4,11,13,12,19,40,47,32,42,48,48,42,44,32,19,22,6,8,6,0,2,1,1,0,0,0,0,0",
                    "0|0|0,0,0,0,0,0,0,0,3,3,5,5,4,10,8,6,3,3,0,0,1,0,0,0"),
            ]);

    private static readonly Dictionary<Lab13Family, Golden> FamilyGoldens = new()
    {
        [Lab13Family.StudentT] = new(
            [
                new(0, -0.32655831048742523, -0.34058550412615063),
                new(1, -1.1086314450281003, -0.07741386236717257),
                new(2, -0.2151441236077763, -0.17315602114101927),
                new(3, 0.12004002551429732, -0.4041667170979952),
                new(4, -0.2047759013401379, -0.2671397179179418),
            ],
            [
                new(2,
                    [-0.10290973539632979, -1, 0.3058191938851384, 0.034629656513057945, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN],
                    0,
                    "0|0|0,0,0,0,0,0,0,0,0,0,0,0,0,1,0,0,1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0",
                    "0|0|0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,1,1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0",
                    "0|0|0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0"),
                new(20,
                    [0.6767501065548593, 0.3966274879408515, 0.7786411958031764, 3.738984541798592, 0.882406479919077, 0.766936918478797, 1.7750471275075599, double.NaN, double.NaN],
                    0,
                    "0|0|0,0,0,0,0,0,0,0,0,0,0,0,0,3,1,1,1,3,4,2,4,0,0,0,0,0,0,0,0,1,0,0,0,0,0,0",
                    "1|1|0,0,0,0,0,0,0,0,0,0,0,0,0,1,0,2,4,2,2,3,1,0,1,1,1,0,0,0,0,0,0,0,0,0,0,0",
                    "0|0|0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0"),
                new(500,
                    [0.44113616964000923, 0.4698269164005149, 0.9103681840270436, 0.9683948622085499, 0.9541321627673199, 0.4623428355675158, 0.868696704614412, 0.5381281742256909, 0.5816515893165123],
                    47,
                    "2|0|0,1,0,0,2,0,2,2,1,4,1,5,7,15,37,43,62,77,79,48,40,32,15,10,3,4,1,1,4,1,0,0,0,0,1,0",
                    "3|2|0,0,0,0,1,2,0,0,2,0,7,4,12,25,33,46,64,70,69,65,37,16,18,7,6,4,3,0,1,0,1,1,1,0,0,0",
                    "0|0|0,0,0,0,0,0,0,0,1,0,1,6,11,13,8,5,1,1,0,0,0,0,0,0"),
            ]),

        [Lab13Family.Mixture] = new(
            [
                new(0, -0.6867003843302257, -0.4595321817740148),
                new(1, -1.3636301401981117, 0.6082254766581043),
                new(2, -0.5268264978847338, -0.26709614210993377),
                new(3, 0.0595293011600161, -1.3540687012510484),
                new(4, -0.3889828125389031, -0.3637738059862071),
            ],
            [
                new(2,
                    [-0.36139846552425997, -0.9999999999999999, 0.22911694718967784, 0.570053208570221, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN],
                    0,
                    "0|0|0,0,0,0,0,0,0,0,0,0,0,0,1,0,0,1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0",
                    "0|0|0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,1,0,0,0,1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0",
                    "0|0|0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0"),
                new(20,
                    [-0.006201802968303691, -0.013826706946701193, 0.3529044058676939, 0.5700872555577806, 0.5940575779061268, -0.010439733788369756, 0.7549690507008936, double.NaN, double.NaN],
                    0,
                    "0|0|0,0,0,0,0,0,0,0,0,0,0,0,3,0,0,3,2,4,4,3,1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0",
                    "0|0|0,0,0,0,0,0,0,0,0,0,1,0,1,1,1,0,4,3,3,1,3,1,1,0,0,0,0,0,0,0,0,0,0,0,0,0",
                    "0|0|0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0"),
                new(500,
                    [0.7968646268338315, 0.6514827016747226, 1.1840297855320976, 1.263574032991511, 1.0881313273369615, 0.7323239454781973, 0.85280459184432, -0.15060148773509624, 0.6458518258352821],
                    27,
                    "0|1|0,0,0,0,0,0,0,0,1,0,4,3,13,19,38,73,73,76,58,38,41,18,9,2,0,0,2,4,4,3,2,5,3,2,4,4",
                    "0|1|0,0,0,0,0,0,0,0,0,0,3,14,20,22,48,52,61,78,65,52,25,12,8,2,0,4,1,3,5,2,4,4,3,4,6,1",
                    "0|0|0,0,0,0,0,0,0,0,3,2,3,8,3,6,2,0,0,0,0,0,0,0,0,0"),
            ]),

        [Lab13Family.Parabola] = new(
            [
                new(0, -0.8047928988237483, -0.38340840426914297),
                new(1, -1.8751128210658734, 2.091586948505446),
                new(2, -0.5520100890483105, -0.5106366871196485),
                new(3, 0.3750998330663854, -1.1928650297141106),
                new(4, -0.33406008566611073, -0.6903362882890992),
            ],
            [
                new(2,
                    [-1.3245184167656598, -1, 0.5727923679741945, 3.0628009981279063, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN],
                    0,
                    "0|0|0,0,0,0,0,0,0,0,0,0,1,0,0,0,1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0",
                    "0|0|0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,1,0,0,0,0,0,0,0,0,0,1,0,0,0,0,0,0,0,0,0",
                    "0|0|0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0"),
                new(20,
                    [-0.5514369670814354, -0.5845977250335751, 0.8822610146692346, 1.008510496643141, 0.9392875037331406, -0.5870800632285461, 0.8147683695399002, 0.1579051489836412, 0.5661744916348304],
                    4,
                    "0|0|0,0,0,0,0,0,0,0,0,1,1,1,0,0,1,2,2,1,2,3,2,3,1,0,0,0,0,0,0,0,0,0,0,0,0,0",
                    "0|0|0,0,0,0,0,0,0,0,0,0,0,1,0,1,2,3,4,4,1,0,0,1,0,1,0,0,1,1,0,0,0,0,0,0,0,0",
                    "0|0|0,0,0,0,0,0,0,0,0,0,0,2,1,0,1,0,0,0,0,0,0,0,0,0"),
                new(500,
                    [-0.09208819326141968, -0.09566895669611468, 0.979721150382984, 0.945721680368431, 0.9898086433159614, -0.0930363599906692, 0.9680216506298387, -0.007873120469730445, 0.43143264868975634],
                    51,
                    "0|0|0,0,0,0,1,0,1,3,2,2,10,15,16,29,34,55,46,47,51,49,26,24,27,32,14,8,6,1,1,0,0,0,0,0,0,0",
                    "0|3|0,0,0,0,0,0,0,0,0,0,0,1,11,30,53,80,89,63,38,43,18,18,17,9,5,4,4,4,4,1,1,2,1,0,0,1",
                    "0|0|0,0,0,0,0,0,0,0,0,1,11,14,18,4,3,0,0,0,0,0,0,0,0,0"),
            ]),
    };

    // ---- Pooled seeds (LAB13-1) ----

    private const int PooledSeeds = 200;

    private static readonly Dictionary<Lab13Family, Lazy<PooledRun>> Pools =
        Families.ToDictionary(f => f, f => new Lazy<PooledRun>(() => RunPooled(Defaults with { Family = f }, PooledSeeds)));

    private sealed record PooledRun(
        double[] Correlation, double[] VarianceX, double[] VarianceY, double[] Covariance, double[] SliceMean, double[] SliceVariance);

    // The snapshot at n of the defaults over seeds 0..seeds-1: one Unfilled run Updated per seed.
    private static PooledRun RunPooled(Lab13Parameters parameters, int seeds)
    {
        var run = Lab13Run.Unfilled(parameters, new Seed(0));
        var correlation = new double[seeds];
        var varianceX = new double[seeds];
        var varianceY = new double[seeds];
        var covariance = new double[seeds];
        var sliceMean = new double[seeds];
        var sliceVariance = new double[seeds];

        for (var s = 0; s < seeds; s++)
        {
            run.Update(parameters, new Seed((uint)s));
            var snapshot = run.Snapshot(parameters.Points);
            correlation[s] = snapshot.Correlation.Value;
            varianceX[s] = snapshot.VarianceX.Value;
            varianceY[s] = snapshot.VarianceY.Value;
            covariance[s] = snapshot.Covariance.Value;
            sliceMean[s] = snapshot.SliceMean.Value;
            sliceVariance[s] = snapshot.SliceStandardDeviation.Value * snapshot.SliceStandardDeviation.Value;
        }

        return new PooledRun(correlation, varianceX, varianceY, covariance, sliceMean, sliceVariance);
    }

    // The sample mean of values lies within 4 standard errors (sample sd / sqrt(count)) of expected.
    private static void AssertMeanWithinFourStandardErrors(double[] values, double expected, string what)
    {
        var (mean, variance) = TwoPass(values);
        var standardError = Math.Sqrt(variance / values.Length);
        Math.Abs(mean - expected).ShouldBeLessThanOrEqualTo(4 * standardError, $"{what}: {mean:R} against {expected:R}, SE {standardError:R}");
    }

    [Theory]
    [InlineData(Lab13Family.Normal)]
    [InlineData(Lab13Family.StudentT)]
    [InlineData(Lab13Family.Mixture)]
    [InlineData(Lab13Family.Parabola)]
    public void Snapshot_PooledDefaults_SampleRWithinFourStandardErrorsOfTheory(Lab13Family family)
    {
        var theory = Lab13Theory.For(Defaults with { Family = family });
        AssertMeanWithinFourStandardErrors(Pools[family].Value.Correlation, theory.Correlation, $"{family} r");
    }

    [Theory]
    [InlineData(Lab13Family.Normal)]
    [InlineData(Lab13Family.Mixture)]
    [InlineData(Lab13Family.Parabola)]
    public void Snapshot_PooledNormalMixtureAndParabola_MomentsWithinFourStandardErrors(Lab13Family family)
    {
        // The Student t's are exempt: its fourth moment is infinite (spec Q-063, Acceptance).
        var theory = Lab13Theory.For(Defaults with { Family = family });
        var pool = Pools[family].Value;
        AssertMeanWithinFourStandardErrors(pool.VarianceX, theory.VarianceX, $"{family} variance x");
        AssertMeanWithinFourStandardErrors(pool.VarianceY, theory.VarianceY, $"{family} variance y");
        AssertMeanWithinFourStandardErrors(pool.Covariance, theory.Covariance, $"{family} covariance");
    }

    [Fact]
    public void Snapshot_PooledNormal_SliceMeanAndVarianceWithinFourStandardErrorsOfExactBandMoments()
    {
        // U given the band [x0 - h, x0 + h] is a truncated standard normal with mean m_b and
        // variance v_b; Y = sigma_y (rho U + sqrt(1 - rho^2) Z2) given the band has mean
        // rho m_b and variance 1 - rho^2 + rho^2 v_b at sigma_y 1.
        var rho = Defaults.Correlation;
        var a = Defaults.SliceCentre - Lab13.SliceHalfWidth;
        var b = Defaults.SliceCentre + Lab13.SliceHalfWidth;
        var mass = Normal.Cdf(b) - Normal.Cdf(a);
        var bandMean = (Phi(a) - Phi(b)) / mass;
        var bandVariance = 1 + (((a * Phi(a)) - (b * Phi(b))) / mass) - (bandMean * bandMean);

        var pool = Pools[Lab13Family.Normal].Value;
        AssertMeanWithinFourStandardErrors(pool.SliceMean, rho * bandMean, "slice mean");
        AssertMeanWithinFourStandardErrors(pool.SliceVariance, 1 - (rho * rho) + (rho * rho * bandVariance), "slice variance");

        static double Phi(double x) => Math.Exp(-0.5 * x * x) / Math.Sqrt(2 * Math.PI);
    }
}
