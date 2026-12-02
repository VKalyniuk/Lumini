using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// Values the run computes by the same IEEE operations as a test's reference are compared
// bitwise; values checked against an independent formulation at relative 1e-12, or absolute
// 1e-12 near zero (spec Q-037 Acceptance); the decided O-07 tolerances (DEC-341) and the
// pinned v1 goldens at Acceptance's tolerances.
public class Lab11RunTests
{
    private const int Cells = Lab11Grid.QuoteMaturityCount * QuoteStrikes;
    private const int QuoteStrikes = 51;
    private const double Slack = 1e-10;

    private static readonly Lab11Parameters Defaults = Lab11Parameters.From(Lab11.Definition.Defaults());
    private static readonly Lab11Parameters Flat = Defaults with { Skew = 0, Curvature = 0, TermSlope = 0 };
    private static readonly Lab11Parameters Noisy = Defaults with { Noise = 0.01, Smoothing = 2 };
    private static readonly Seed OtherSeed = new(0x5eed_0001);

    // ---- Quotes and smoothing ----

    [Fact]
    public void Quotes_ZeroNoise_AreForwardPricesAtQuoteNodes()
    {
        var run = new Lab11Run(Defaults, Seed.Default);
        var snapshot = run.Snapshot(run.Max);

        ForEachCell((m, q) =>
        {
            var price = run.ForwardPrice(2 * m + 1, 4 * q);
            snapshot.Price(m, q).ShouldBe(price);
            snapshot.Quote(m, q).ShouldBe(price);
        });
        run.NormalsDrawn.ShouldBe(0);
    }

    [Fact]
    public void Quotes_Noise_IsEpsTimesTheLab11NoiseStreamItem()
    {
        foreach (var seed in new[] { Seed.Default, OtherSeed })
        {
            var snapshot = new Lab11Run(Defaults with { Noise = 0.03 }, seed).Snapshot(Lab11Grid.WorkItems);

            ForEachCell((m, q) => snapshot.Quote(m, q).ShouldBe(snapshot.Price(m, q) + 0.03 * Z(seed, m, q)));
        }
    }

    [Fact]
    public void Quotes_NoiseChange_RescalesTheSameNormals()
    {
        var run = new Lab11Run(Defaults with { Noise = 0.01 }, Seed.Default);
        var drawn = run.NormalsDrawn;
        drawn.ShouldBe(Cells);

        run.Update(Defaults with { Noise = 0.04 }, Seed.Default);
        var snapshot = run.Snapshot(run.Max);

        run.NormalsDrawn.ShouldBe(drawn);
        ForEachCell((m, q) => snapshot.Quote(m, q).ShouldBe(snapshot.Price(m, q) + 0.04 * Z(Seed.Default, m, q)));
    }

    [Fact]
    public void Quotes_SeedChangeAtZeroNoiseThenNoise_RedrawsNormals()
    {
        var run = new Lab11Run(Defaults with { Noise = 0.01 }, Seed.Default);
        run.Update(Defaults, OtherSeed);
        run.NormalsDrawn.ShouldBe(Cells);

        run.Update(Defaults with { Noise = 0.01 }, OtherSeed);

        run.NormalsDrawn.ShouldBe(2 * Cells);
        Values(run.Snapshot(run.Max))
            .ShouldBe(Values(new Lab11Run(Defaults with { Noise = 0.01 }, OtherSeed).Snapshot(Lab11Grid.WorkItems)));
    }

    [Fact]
    public void Smoothing_ZeroBandwidth_IsIdentity()
    {
        var snapshot = new Lab11Run(Defaults with { Noise = 0.02, Smoothing = 0 }, Seed.Default).Snapshot(Lab11Grid.WorkItems);

        ForEachCell((m, q) => snapshot.Quote(m, q).ShouldBe(snapshot.Price(m, q) + 0.02 * Z(Seed.Default, m, q)));
    }

    [Fact]
    public void Smoothing_IsNormalisedGaussianKernelPerRow()
    {
        foreach (var h in new[] { 0.5, 3.0, 10.0 })
        {
            var snapshot = new Lab11Run(Defaults with { Noise = 0.02, Smoothing = h }, Seed.Default).Snapshot(Lab11Grid.WorkItems);

            ForEachCell((m, q) =>
            {
                // Quote'(m, q) = sum_b w_qb Quote(m, b) / sum_b w_qb over all 51 strikes, one-sided
                // at the edges; here as a weighted mean of the raw quotes.
                var weighted = 0.0;
                var total = 0.0;
                for (var b = 0; b < QuoteStrikes; b++)
                {
                    var d = (Lab11Grid.QuoteStrike(q) - Lab11Grid.QuoteStrike(b)) / h;
                    var w = Math.Exp(-d * d / 2);
                    weighted += w * (snapshot.Price(m, b) + 0.02 * Z(Seed.Default, m, b));
                    total += w;
                }

                var expected = weighted / total;
                snapshot.Quote(m, q).ShouldBe(expected, 1e-12 * Math.Max(1, Math.Abs(expected)), $"h {h}, cell ({m}, {q})");
            });
        }
    }

    // ---- Surfaces ----

    [Fact]
    public void TrueLocalVolatility_IsTheoryAtQuoteNodes()
    {
        var parameters = Defaults with { TermSlope = 0.4 };
        var snapshot = new Lab11Run(parameters, Seed.Default).Snapshot(Lab11Grid.WorkItems);
        var theory = Lab11Theory.For(parameters);

        ForEachCell((m, q) => snapshot.TrueLocalVolatility(m, q)
            .ShouldBe(theory.LocalVolatility(Lab11Grid.QuoteMaturity(m), Lab11Grid.QuoteStrike(q))));
    }

    [Fact]
    public void Implied_IsBlackScholesInversionOfEachSmoothedQuote()
    {
        var snapshot = new Lab11Run(Noisy, Seed.Default).Snapshot(Lab11Grid.WorkItems);
        var defined = 0;

        ForEachCell((m, q) =>
        {
            var expectedDefined = BlackScholes.TryImpliedVolatility(
                OptionType.Call, snapshot.Quote(m, q), 100, Lab11Grid.QuoteStrike(q), Lab11Grid.QuoteMaturity(m), 0, out var expected);

            snapshot.TryImpliedVolatility(m, q, out var sigma).ShouldBe(expectedDefined);
            sigma.ShouldBe(expected);
            defined += expectedDefined ? 1 : 0;
        });

        // Both outcomes occur: deep out-of-the-money quotes with noise cannot be inverted.
        defined.ShouldBeInRange(1, Cells - 1);
    }

    [Fact]
    public void Recovered_IsDupireRatioOfCentralDifferences()
    {
        var run = new Lab11Run(Noisy, Seed.Default);
        var snapshot = run.Snapshot(run.Max);
        var statuses = new HashSet<Lab11CellStatus>();

        for (var m = 1; m < 49; m++)
        {
            for (var q = 1; q < 50; q++)
            {
                var ct = (snapshot.Quote(m + 1, q) - snapshot.Quote(m - 1, q)) / 0.08;
                var ckk = (snapshot.Quote(m, q + 1) - 2 * snapshot.Quote(m, q) + snapshot.Quote(m, q - 1)) / (4.5 * 4.5);
                var k = Lab11Grid.QuoteStrike(q);
                var v = 2 * ct / (k * k * ckk);
                var status = Lab11Run.Classify(false, ct, ckk, v);

                run.TimeDerivative(m, q).ShouldBe(ct);
                run.Convexity(m, q).ShouldBe(ckk);
                snapshot.RecoveredStatus(m, q).ShouldBe(status, $"cell ({m}, {q})");
                snapshot.TryRecovered(m, q, out var sigma).ShouldBe(status == Lab11CellStatus.Valid);
                sigma.ShouldBe(status == Lab11CellStatus.Valid ? Math.Sqrt(v) : 0);
                statuses.Add(status);
            }
        }

        statuses.ShouldContain(Lab11CellStatus.Valid);
        statuses.ShouldContain(Lab11CellStatus.LowConvexity);
        statuses.ShouldContain(Lab11CellStatus.NegativeCalendar);
    }

    [Fact]
    public void Status_FirstFailingRuleInOrder()
    {
        // Edge before everything.
        Lab11Run.Classify(true, double.NaN, double.NaN, double.NaN).ShouldBe(Lab11CellStatus.Edge);
        Lab11Run.Classify(true, 1, 1, 1).ShouldBe(Lab11CellStatus.Edge);

        // LowConvexity: !(ckk >= 1e-6), so a NaN fails here, before a negative CT or v.
        Lab11Run.Classify(false, 1, 0.999e-6, 1).ShouldBe(Lab11CellStatus.LowConvexity);
        Lab11Run.Classify(false, -1, 0, double.NegativeInfinity).ShouldBe(Lab11CellStatus.LowConvexity);
        Lab11Run.Classify(false, 1, double.NaN, double.NaN).ShouldBe(Lab11CellStatus.LowConvexity);
        Lab11Run.Classify(false, 1, -1, -1).ShouldBe(Lab11CellStatus.LowConvexity);

        // NegativeCalendar before a non-finite or negative v.
        Lab11Run.Classify(false, -1e-3, 1e-3, double.NaN).ShouldBe(Lab11CellStatus.NegativeCalendar);
        Lab11Run.Classify(false, -1e-3, 1e-3, -5).ShouldBe(Lab11CellStatus.NegativeCalendar);

        // NotFinite: infinite or NaN v (a NaN CT is not negative).
        Lab11Run.Classify(false, 1, 1e-6, double.PositiveInfinity).ShouldBe(Lab11CellStatus.NotFinite);
        Lab11Run.Classify(false, double.NaN, 1e-6, double.NaN).ShouldBe(Lab11CellStatus.NotFinite);

        // Negative: contrived, as CT >= 0 and CKK > 0 give v >= 0.
        Lab11Run.Classify(false, 0, 1e-6, -1).ShouldBe(Lab11CellStatus.Negative);

        // Valid, the boundaries included: CKK exactly 1e-6, CT 0, v 0.
        Lab11Run.Classify(false, 0.01, 1e-3, 0.04).ShouldBe(Lab11CellStatus.Valid);
        Lab11Run.Classify(false, 0, 1e-6, 0).ShouldBe(Lab11CellStatus.Valid);
    }

    [Fact]
    public void Status_EdgeCells_AreEdge()
    {
        var snapshot = new Lab11Run(Noisy, Seed.Default).Snapshot(Lab11Grid.WorkItems);

        ForEachCell((m, q) =>
        {
            var edge = m == 0 || m == 49 || q == 0 || q == 50;
            (snapshot.RecoveredStatus(m, q) == Lab11CellStatus.Edge).ShouldBe(edge, $"cell ({m}, {q})");
            if (edge)
            {
                snapshot.TryRecovered(m, q, out var sigma).ShouldBeFalse();
                sigma.ShouldBe(0);
            }
        });
    }

    [Fact]
    public void InvalidCount_CountsEveryNonValidCell()
    {
        foreach (var parameters in new[] { Defaults, Noisy, Defaults with { Noise = 0.05 } })
        {
            var snapshot = new Lab11Run(parameters, Seed.Default).Snapshot(Lab11Grid.WorkItems);
            var count = 0;
            ForEachCell((m, q) => count += snapshot.RecoveredStatus(m, q) == Lab11CellStatus.Valid ? 0 : 1);

            snapshot.InvalidCount.ShouldBe(count);

            // At least the 198 edge cells.
            count.ShouldBeGreaterThanOrEqualTo(2 * 51 + 2 * 48);
        }
    }

    [Fact]
    public void Error_IsAbsoluteDifferenceOnValidCellsOnly()
    {
        var snapshot = new Lab11Run(Noisy, Seed.Default).Snapshot(Lab11Grid.WorkItems);
        var max = double.NegativeInfinity;

        ForEachCell((m, q) =>
        {
            var valid = snapshot.TryRecovered(m, q, out var sigma);
            snapshot.TryError(m, q, out var error).ShouldBe(valid);
            if (!valid)
            {
                error.ShouldBe(0);
                return;
            }

            error.ShouldBe(Math.Abs(sigma - snapshot.TrueLocalVolatility(m, q)));
            if (Lab11Grid.IsInterior(m, q))
            {
                max = Math.Max(max, error);
            }
        });

        snapshot.MaxInteriorError.Value.ShouldBe(max);
    }

    [Fact]
    public void MaxInteriorError_NoValidCell_IsUndefinedWithReason()
    {
        var theory = Lab11Theory.For(Defaults);
        var values = new double[Cells];
        var stages = Lab11Stages.Forward | Lab11Stages.Quotes | Lab11Stages.Recovered;

        // No valid cell at all, and valid cells outside the interior only.
        var none = new Lab11CellStatus[Cells];
        Array.Fill(none, Lab11CellStatus.LowConvexity);
        var outside = (Lab11CellStatus[])none.Clone();
        outside[1 * QuoteStrikes + 5] = Lab11CellStatus.Valid;
        outside[49 * QuoteStrikes + 20] = Lab11CellStatus.Valid;

        foreach (var statuses in new[] { none, outside })
        {
            var snapshot = new Lab11Snapshot(stages, theory, values, values, statuses, values, null, 0, null, null);

            snapshot.MaxInteriorError.IsDefined.ShouldBeFalse();
            snapshot.MaxInteriorError.Reason.ShouldBeOfType<NoValidCell>();
        }
    }

    // ---- Repricing ----

    [Fact]
    public void Repricing_SubstitutesNearestValidTiesLowerMThenLowerQAndCountsThem()
    {
        var statuses = new Lab11CellStatus[Cells];
        Array.Fill(statuses, Lab11CellStatus.LowConvexity);
        var recovered = new double[Cells];
        void Valid(int m, int q, double value)
        {
            statuses[m * QuoteStrikes + q] = Lab11CellStatus.Valid;
            recovered[m * QuoteStrikes + q] = value;
        }

        Valid(10, 10, 1);
        Valid(10, 14, 2);
        Valid(12, 12, 3);
        Valid(8, 12, 4);
        var table = new double[Cells];

        Lab11Run.NearestValidTable(statuses, recovered, table, out var substituted).ShouldBeTrue();

        substituted.ShouldBe(Cells - 4);
        At(table, 10, 10).ShouldBe(1);
        At(table, 10, 11).ShouldBe(1);
        At(table, 11, 12).ShouldBe(3);
        At(table, 9, 12).ShouldBe(4);

        // (10, 12) is 4 from all four: the lowest m, (8, 12).
        At(table, 10, 12).ShouldBe(4);

        // (14, 12) is 4 from (12, 12) only; (49, 50) is nearest (12, 12) by distance.
        At(table, 14, 12).ShouldBe(3);
        At(table, 49, 50).ShouldBe(3);

        // Same m, equal distance: the lower q. (10, 12) without (8, 12) and (12, 12).
        statuses[8 * QuoteStrikes + 12] = Lab11CellStatus.Negative;
        statuses[12 * QuoteStrikes + 12] = Lab11CellStatus.NotFinite;
        Lab11Run.NearestValidTable(statuses, recovered, table, out substituted).ShouldBeTrue();
        substituted.ShouldBe(Cells - 2);
        At(table, 10, 12).ShouldBe(1);
        At(table, 0, 13).ShouldBe(2);

        // On a run's statuses the table equals a brute-force scan, and the run counts the
        // substitutions: every cell that is not valid.
        var snapshot = new Lab11Run(Defaults with { Noise = 0.05 }, Seed.Default).Snapshot(Lab11Grid.WorkItems);
        ForEachCell((m, q) =>
        {
            statuses[m * QuoteStrikes + q] = snapshot.RecoveredStatus(m, q);
            snapshot.TryRecovered(m, q, out recovered[m * QuoteStrikes + q]);
        });
        Lab11Run.NearestValidTable(statuses, recovered, table, out substituted).ShouldBeTrue();
        substituted.ShouldBe(snapshot.InvalidCount);
        snapshot.SubstitutedCount.ShouldBe(snapshot.InvalidCount);
        for (var c = 0; c < Cells; c++)
        {
            var best = -1;
            var bestDistance = int.MaxValue;
            for (var k = 0; k < Cells; k++)
            {
                var dm = k / QuoteStrikes - c / QuoteStrikes;
                var dq = k % QuoteStrikes - c % QuoteStrikes;
                if (statuses[k] == Lab11CellStatus.Valid && dm * dm + dq * dq < bestDistance)
                {
                    bestDistance = dm * dm + dq * dq;
                    best = k;
                }
            }

            table[c].ShouldBe(recovered[best], $"cell {c}");
        }
    }

    [Fact]
    public void Repricing_NoValidCell_CompletesAsNoOpsAndIsUndefined()
    {
        var none = new Lab11CellStatus[Cells];
        Array.Fill(none, Lab11CellStatus.LowConvexity);
        Lab11Run.NearestValidTable(none, new double[Cells], new double[Cells], out var substituted).ShouldBeFalse();
        substituted.ShouldBe(0);

        // The run with a builder that finds no valid cell, as the default does on such statuses.
        var run = Lab11Run.Unfilled(Defaults, Seed.Default);
        run.BuildTable = (ReadOnlySpan<Lab11CellStatus> s, ReadOnlySpan<double> r, Span<double> t, out int count) =>
            Lab11Run.NearestValidTable(none, r, t, out count);

        run.Fill(Lab11Grid.WorkItems, int.MaxValue).ShouldBe(run.Max);
        var snapshot = run.Snapshot(run.Max);

        snapshot.CompleteStages.ShouldBe(Lab11Run.StagesAt(Lab11Grid.WorkItems));
        snapshot.SubstitutedCount.ShouldBe(0);
        snapshot.MaxInteriorRepricingDifference.Reason.ShouldBeOfType<NoValidCell>();
        ForEachCell((m, q) =>
        {
            snapshot.TryRepricedPrice(m, q, out var price).ShouldBeFalse();
            price.ShouldBe(0);
        });
    }

    [Fact]
    public void Repricing_ExactConstantTable_ReproducesForwardPrices()
    {
        var run = Lab11Run.Unfilled(Flat, Seed.Default);
        run.BuildTable = (ReadOnlySpan<Lab11CellStatus> s, ReadOnlySpan<double> r, Span<double> t, out int count) =>
        {
            t.Fill(Flat.BaseVolatility);
            count = 0;
            return true;
        };
        run.Fill(Lab11Grid.WorkItems, int.MaxValue);
        var snapshot = run.Snapshot(run.Max);

        for (var j = 0; j <= Lab11Grid.MaturityStepCount; j++)
        {
            for (var i = 0; i < Lab11Grid.StrikeCount; i++)
            {
                var expected = run.ForwardPrice(j, i);
                run.RepricedFinePrice(j, i).ShouldBe(expected, 1e-12 * Math.Max(1, Math.Abs(expected)), $"node ({j}, {i})");
            }
        }

        ForEachCell((m, q) =>
        {
            snapshot.TryRepricedPrice(m, q, out var price).ShouldBeTrue();
            price.ShouldBe(snapshot.Price(m, q), 1e-12 * Math.Max(1, Math.Abs(price)));
        });
        snapshot.SubstitutedCount.ShouldBe(0);
        snapshot.MaxInteriorRepricingDifference.Value.ShouldBeLessThanOrEqualTo(1e-10);
    }

    // The O-07 repricing bound (tech-lead, DEC-341): measured 5.12e-2 at constant 0.2.
    [Fact]
    public void Repricing_ConstantVolatility_WithinMeasuredBound()
    {
        var snapshot = new Lab11Run(Flat, Seed.Default).Snapshot(Lab11Grid.WorkItems);

        snapshot.MaxInteriorRepricingDifference.IsDefined.ShouldBeTrue();
        snapshot.MaxInteriorRepricingDifference.Value.ShouldBeLessThanOrEqualTo(1e-1);
        WriteWorstPerRow("|repriced - price|", (m, q) =>
            Lab11Grid.IsInterior(m, q) && snapshot.TryRepricedPrice(m, q, out var price) ? Math.Abs(price - snapshot.Price(m, q)) : null);
    }

    // ---- No-arbitrage checks ----

    [Fact]
    public void Checks_ZeroNoise_AllPass()
    {
        var states = Lab11.Definition.Presets
            .Select(p => (p.Id, Parameters: Lab11Parameters.From(p.ApplyTo(Lab11.Definition.Defaults()))))
            .Prepend(("defaults", Defaults));

        foreach (var (name, parameters) in states)
        {
            var snapshot = new Lab11Run(parameters, Seed.Default).Snapshot(Lab11Grid.WorkItems);
            var margins = WorstMargins(snapshot);

            snapshot.Checks.AllPass.ShouldBeTrue(name);
            snapshot.Checks.ShouldBe(new Lab11ArbitrageChecks(0, 0, 0, 0));
            TestContext.Current.TestOutputHelper?.WriteLine(
                $"{name}: worst margin to the slacked bound - bounds {margins.Bounds:E3}, monotonicity {margins.Monotonicity:E3}, convexity {margins.Convexity:E3}, calendar {margins.Calendar:E3}");
        }
    }

    [Fact]
    public void Checks_ZeroNoiseWithSmoothing_CountsEdgeViolations()
    {
        // Deep in-the-money quotes are near-linear (about 100 - K). At the low-strike edge the
        // truncated kernel is one-sided: it averages toward higher strikes, pulling quotes below
        // intrinsic (bound) and making the second difference negative (convexity). Monotonicity
        // holds, and so does the calendar rule, structurally: smoothing applies the same positive
        // normalised weights to every row.
        var states = Lab11.Definition.Presets
            .Select(p => (p.Id, Parameters: Lab11Parameters.From(p.ApplyTo(Lab11.Definition.Defaults()))))
            .Prepend(("defaults", Defaults));

        foreach (var (name, preset) in states)
        {
            foreach (var h in new[] { 1.0, 4.0 })
            {
                var label = $"{name}, h {h}";
                var snapshot = new Lab11Run(preset with { Noise = 0, Smoothing = h }, Seed.Default).Snapshot(Lab11Grid.WorkItems);
                var counts = Count(snapshot, out var highest);

                snapshot.Checks.ShouldBe(counts, label);
                snapshot.Checks.BoundViolations.ShouldBeGreaterThan(0, label);
                snapshot.Checks.ConvexityViolations.ShouldBeGreaterThan(0, label);
                snapshot.Checks.CalendarViolations.ShouldBe(0, label);
                snapshot.Checks.MonotonicityViolations.ShouldBe(0, label);

                // Every failing bound quote and convexity triple lies at the low-strike edge.
                highest.ShouldBeLessThanOrEqualTo(6, label);
                TestContext.Current.TestOutputHelper?.WriteLine(
                    $"{label}: {snapshot.Checks}; highest failing quote index {highest}");
            }
        }
    }

    [Fact]
    public void Checks_CountViolationsOfEachRule()
    {
        var snapshot = new Lab11Run(Defaults with { Noise = 0.05 }, Seed.Default).Snapshot(Lab11Grid.WorkItems);
        var counts = Count(snapshot, out _);

        snapshot.Checks.ShouldBe(counts);
        counts.BoundViolations.ShouldBeGreaterThan(0);
        counts.MonotonicityViolations.ShouldBeGreaterThan(0);
        counts.ConvexityViolations.ShouldBeGreaterThan(0);
        counts.CalendarViolations.ShouldBeGreaterThan(0);
        counts.AllPass.ShouldBeFalse();
    }

    [Fact]
    public void TryThisStates_HoldTheCopysClaims()
    {
        var defaults = new Lab11Run(Defaults, Seed.Default).Snapshot(Lab11Grid.WorkItems);
        var noise = TryThisSnapshot("try-noise");
        var smoothing = TryThisSnapshot("try-smoothing");
        var flatter = TryThisSnapshot("try-implied-flatter");

        // (a) smoothing removes invalid interior cells the noise made; (c) the noise makes them.
        var atDefaults = InteriorInvalid(defaults);
        var atNoise = InteriorInvalid(noise);
        var atSmoothing = InteriorInvalid(smoothing);
        atSmoothing.ShouldBeLessThan(atNoise);
        atNoise.ShouldBeGreaterThan(atDefaults);

        // (b) the implied skew is flatter than the local one: about half of it.
        flatter.TryImpliedVolatility(12, 18, out var upper).ShouldBeTrue();
        flatter.TryImpliedVolatility(12, 16, out var lower).ShouldBeTrue();
        var impliedSlope = (upper - lower) / 9;
        var localSlope = (flatter.TrueLocalVolatility(12, 18) - flatter.TrueLocalVolatility(12, 16)) / 9;
        var ratio = Math.Abs(impliedSlope) / Math.Abs(localSlope);
        ratio.ShouldBeInRange(0.3, 0.7);

        TestContext.Current.TestOutputHelper?.WriteLine(
            $"(a) {atSmoothing} < {atNoise}; (b) ratio {ratio:F4} (implied {impliedSlope:E4}, local {localSlope:E4}); (c) {atNoise} > {atDefaults}");
    }

    // ---- Snapshots ----

    [Fact]
    public void Snapshot_ZeroNoise_IsIndependentOfSeed()
    {
        var expected = new Lab11Run(Defaults with { Smoothing = 3 }, Seed.Default).Snapshot(Lab11Grid.WorkItems);
        var actual = new Lab11Run(Defaults with { Smoothing = 3 }, OtherSeed).Snapshot(Lab11Grid.WorkItems);

        Values(actual).ShouldBe(Values(expected));
    }

    [Fact]
    public void Snapshot_NonZeroNoise_DependsOnSeed()
    {
        var a = new Lab11Run(Defaults with { Noise = 0.01 }, Seed.Default).Snapshot(Lab11Grid.WorkItems);
        var b = new Lab11Run(Defaults with { Noise = 0.01 }, OtherSeed).Snapshot(Lab11Grid.WorkItems);

        var differing = 0;
        ForEachCell((m, q) => differing += a.Quote(m, q) != b.Quote(m, q) ? 1 : 0);
        differing.ShouldBe(Cells);
        ForEachCell((m, q) => a.Price(m, q).ShouldBe(b.Price(m, q)));
    }

    // LAB11-1 (O-07, DEC-341): on the acceptance region implied within 1e-4 and recovered within
    // 0.002 of the constant 0.2; on the interior region the worst values are a regression guard.
    [Fact]
    public void Snapshot_ConstantVolatility_ImpliedAndRecoveredWithinDecidedTolerance()
    {
        var snapshot = new Lab11Run(Flat, Seed.Default).Snapshot(Lab11Grid.WorkItems);
        AssertOnlyLowConvexityInvalidInInterior(snapshot);

        double? Implied(int m, int q)
        {
            if (snapshot.RecoveredStatus(m, q) != Lab11CellStatus.Valid)
            {
                return null;
            }

            snapshot.TryImpliedVolatility(m, q, out var sigma).ShouldBeTrue($"implied defined at ({m}, {q})");
            return Math.Abs(sigma - 0.2);
        }

        double? Recovered(int m, int q) => snapshot.TryRecovered(m, q, out var sigma) ? Math.Abs(sigma - 0.2) : null;

        AssertDecidedTolerance("constant 0.2, implied", 0.2, Implied, 1e-4);
        AssertDecidedTolerance("constant 0.2, recovered", 0.2, Recovered, 0.002);
    }

    // LAB11-2 (O-07, DEC-341): |sigma_hat - sigma_loc| <= 0.01 on the acceptance region at the
    // defaults; on the interior region the worst value is a regression guard.
    [Fact]
    public void Snapshot_Defaults_RecoveredWithinDecidedTolerance()
    {
        var snapshot = new Lab11Run(Defaults, Seed.Default).Snapshot(Lab11Grid.WorkItems);
        AssertOnlyLowConvexityInvalidInInterior(snapshot);

        AssertDecidedTolerance(
            "defaults, recovered", Defaults.BaseVolatility, (m, q) => snapshot.TryError(m, q, out var error) ? error : null, 0.01);
    }

    [Fact]
    public void Snapshot_BeforeComplete_Throws()
    {
        var run = Lab11Run.Unfilled(Defaults, Seed.Default);
        Should.Throw<InvalidOperationException>(() => run.Snapshot(run.Max));

        run.Fill(run.Max - 1, int.MaxValue);
        Should.Throw<InvalidOperationException>(() => run.Snapshot(run.Max));

        run.Fill(run.Max, int.MaxValue);
        run.Snapshot(run.Max).IsProvisional.ShouldBeFalse();
    }

    [Fact]
    public void Snapshot_ProgressNotMax_Throws()
    {
        var run = new Lab11Run(Defaults, Seed.Default);

        foreach (var progress in new[] { 0, 1, run.Max - 1, run.Max + 1, -1 })
        {
            Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(progress)).ParamName.ShouldBe("progress");
            Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(progress)).ParamName.ShouldBe("progress");
        }
    }

    [Fact]
    public void Snapshot_EachCall_ReturnsFreshObjects()
    {
        var run = new Lab11Run(Noisy, Seed.Default);
        var first = run.Snapshot(run.Max);
        var second = run.Snapshot(run.Max);
        var expected = Values(first);

        ReferenceEquals(first, second).ShouldBeFalse();
        ReferenceEquals(first.Checks, second.Checks).ShouldBeFalse();
        Values(second).ShouldBe(expected);

        // A later change to the run leaves an earlier snapshot as it was.
        run.Update(Defaults with { BaseVolatility = 0.4, Noise = 0.03, Smoothing = 5 }, OtherSeed);
        Values(first).ShouldBe(expected);
    }

    [Fact]
    public void Provisional_HoldsOnlyCompletedStages()
    {
        var complete = Values(new Lab11Run(Noisy, Seed.Default).Snapshot(Lab11Grid.WorkItems));
        var run = Lab11Run.Unfilled(Noisy, Seed.Default);
        var cases = new (int Ready, Lab11Stages Stages)[]
        {
            (0, Lab11Stages.None),
            (99, Lab11Stages.None),
            (100, Lab11Stages.Forward),
            (149, Lab11Stages.Forward),
            (150, Lab11Stages.Forward | Lab11Stages.Quotes),
            (199, Lab11Stages.Forward | Lab11Stages.Quotes),
            (200, Lab11Stages.Forward | Lab11Stages.Quotes | Lab11Stages.Recovered),
            (299, Lab11Stages.Forward | Lab11Stages.Quotes | Lab11Stages.Recovered),
            (2_849, Lab11Stages.Forward | Lab11Stages.Quotes | Lab11Stages.Recovered | Lab11Stages.Repriced),
            (2_850, Lab11Stages.Forward | Lab11Stages.Quotes | Lab11Stages.Recovered | Lab11Stages.Repriced | Lab11Stages.Implied),
        };

        foreach (var (ready, stages) in cases)
        {
            run.Fill(ready, int.MaxValue).ShouldBe(ready);
            var snapshot = run.Provisional(run.Max);

            snapshot.CompleteStages.ShouldBe(stages, $"ready {ready}");
            snapshot.IsProvisional.ShouldBe(ready < Lab11Grid.WorkItems);

            // A complete stage shows its final values; a missing one throws, never a partial one.
            var values = Values(snapshot);
            var shown = 0;
            var differing = 0;
            for (var k = 0; k < values.Length; k++)
            {
                if (!double.IsNaN(values[k]))
                {
                    shown += 1;
                    differing += values[k].Equals(complete[k]) ? 0 : 1;
                }
            }

            differing.ShouldBe(0, $"ready {ready}");
            shown.ShouldBeGreaterThanOrEqualTo(Cells, $"ready {ready}");

            AssertStageAccess(snapshot, stages);
        }
    }

    [Fact]
    public void Provisional_ThreeHundredItems_CompletesAllStagesButImplied()
    {
        var run = Lab11Run.Unfilled(Defaults, Seed.Default);

        run.Fill(Lab11Grid.WorkItems, 300).ShouldBe(300);
        var snapshot = run.Provisional(run.Max);

        snapshot.CompleteStages.ShouldBe(
            Lab11Stages.Forward | Lab11Stages.Quotes | Lab11Stages.Recovered | Lab11Stages.Repriced);
        snapshot.IsProvisional.ShouldBeTrue();
        Should.Throw<InvalidOperationException>(() => snapshot.TryImpliedVolatility(10, 10, out _));
        snapshot.TryRepricedPrice(10, 10, out _).ShouldBeTrue();
    }

    [Fact]
    public void Accessors_OutOfRangeOrStageNotComplete_Throw()
    {
        var snapshot = new Lab11Run(Defaults, Seed.Default).Snapshot(Lab11Grid.WorkItems);
        var accessors = new (string Name, Action<int, int> Read)[]
        {
            ("TrueLocalVolatility", (m, q) => snapshot.TrueLocalVolatility(m, q)),
            ("Price", (m, q) => snapshot.Price(m, q)),
            ("Quote", (m, q) => snapshot.Quote(m, q)),
            ("TryImpliedVolatility", (m, q) => snapshot.TryImpliedVolatility(m, q, out _)),
            ("RecoveredStatus", (m, q) => snapshot.RecoveredStatus(m, q)),
            ("TryRecovered", (m, q) => snapshot.TryRecovered(m, q, out _)),
            ("TryError", (m, q) => snapshot.TryError(m, q, out _)),
            ("TryRepricedPrice", (m, q) => snapshot.TryRepricedPrice(m, q, out _)),
        };

        foreach (var (name, read) in accessors)
        {
            Should.Throw<ArgumentOutOfRangeException>(() => read(-1, 0), name).ParamName.ShouldBe("m");
            Should.Throw<ArgumentOutOfRangeException>(() => read(50, 0), name).ParamName.ShouldBe("m");
            Should.Throw<ArgumentOutOfRangeException>(() => read(0, -1), name).ParamName.ShouldBe("q");
            Should.Throw<ArgumentOutOfRangeException>(() => read(0, 51), name).ParamName.ShouldBe("q");
            read(49, 50);
        }

        AssertStageAccess(Lab11Run.Unfilled(Defaults, Seed.Default).Provisional(Lab11Grid.WorkItems), Lab11Stages.None);
    }

    [Fact]
    public void Accessors_DoNotAllocate()
    {
        var snapshot = new Lab11Run(Noisy, Seed.Default).Snapshot(Lab11Grid.WorkItems);

        var sum = 0.0;
        Allocations.Minimum(() => sum += Read(snapshot)).ShouldBe(0L);
        double.IsFinite(sum).ShouldBeTrue();

        static double Read(Lab11Snapshot snapshot)
        {
            var total = 0.0;
            for (var m = 0; m < Lab11Grid.QuoteMaturityCount; m++)
            {
                for (var q = 0; q < QuoteStrikes; q++)
                {
                    total += snapshot.TrueLocalVolatility(m, q) + snapshot.Price(m, q) + snapshot.Quote(m, q);
                    total += snapshot.TryImpliedVolatility(m, q, out var implied) ? implied : 0;
                    total += (int)snapshot.RecoveredStatus(m, q);
                    total += snapshot.TryRecovered(m, q, out var recovered) ? recovered : 0;
                    total += snapshot.TryError(m, q, out var error) ? error : 0;
                    total += snapshot.TryRepricedPrice(m, q, out var price) ? price : 0;
                }
            }

            total += snapshot.InvalidCount + snapshot.SubstitutedCount + snapshot.Checks.BoundViolations;
            total += snapshot.MaxInteriorError.Value + snapshot.MaxInteriorRepricingDifference.Value;
            total += snapshot.IsProvisional ? 1 : 0;
            total += (int)snapshot.CompleteStages;
            return total;
        }
    }

    // ---- Fill ----

    [Fact]
    public void Fill_StopsAtTargetAndMaxItems_ReturnsReady()
    {
        var run = Lab11Run.Unfilled(Defaults, Seed.Default);

        run.Fill(50, 10).ShouldBe(10);
        run.Fill(50, 100).ShouldBe(50);
        run.Fill(40, 100).ShouldBe(50);
        run.Fill(run.Max + 100, 0).ShouldBe(50);
        run.ItemsComputed.ShouldBe(50);

        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(run.Max);
        run.Ready.ShouldBe(run.Max);
        run.IsComplete.ShouldBeTrue();
        run.ItemsComputed.ShouldBe(run.Max);
    }

    [Fact]
    public void Fill_InChunksOfAnySize_EqualsUpdate()
    {
        var parameters = Defaults with { Noise = 0.02, Smoothing = 3, TermSlope = 0.2 };
        var expected = Values(new Lab11Run(parameters, OtherSeed).Snapshot(Lab11Grid.WorkItems));

        foreach (var chunk in new[] { 1, 7, 301 })
        {
            var run = Lab11Run.Unfilled(parameters, OtherSeed);
            while (!run.IsComplete)
            {
                run.Fill(run.Max, chunk);
            }

            run.ItemsComputed.ShouldBe(run.Max);
            Values(run.Snapshot(run.Max)).ShouldBe(expected, $"chunk {chunk}");
        }
    }

    [Fact]
    public void Fill_NegativeArguments_Throw()
    {
        var run = Lab11Run.Unfilled(Defaults, Seed.Default);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(-1, 10)).ParamName.ShouldBe("target");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(10, -1)).ParamName.ShouldBe("maxItems");
        run.Ready.ShouldBe(0);
    }

    // ---- Construction and retargeting ----

    [Fact]
    public void Constructor_LeavesRunComplete()
    {
        var run = new Lab11Run(Noisy, OtherSeed);

        run.Parameters.ShouldBe(Noisy);
        run.Seed.ShouldBe(OtherSeed);
        run.Max.ShouldBe(Lab11Grid.WorkItems);
        run.Ready.ShouldBe(run.Max);
        run.IsComplete.ShouldBeTrue();
        run.ItemsComputed.ShouldBe(run.Max);
        run.Snapshot(run.Max).CompleteStages.ShouldBe(Lab11Run.StagesAt(Lab11Grid.WorkItems));
    }

    [Fact]
    public void Unfilled_ReadyIsZeroAndComputesNothing()
    {
        var run = Lab11Run.Unfilled(Noisy, Seed.Default);

        run.Parameters.ShouldBe(Noisy);
        run.Ready.ShouldBe(0);
        run.IsComplete.ShouldBeFalse();
        run.ItemsComputed.ShouldBe(0);
        run.NormalsDrawn.ShouldBe(0);
        run.Provisional(run.Max).CompleteStages.ShouldBe(Lab11Stages.None);
    }

    [Fact]
    public void Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged()
    {
        var run = new Lab11Run(Noisy, Seed.Default);
        var expected = Values(run.Snapshot(run.Max));

        Should.Throw<ArgumentNullException>(() => run.Retarget(null!, OtherSeed));
        Should.Throw<ArgumentException>(() => run.Retarget(Noisy with { Noise = 0.06 }, OtherSeed));
        Should.Throw<ArgumentException>(() => run.Retarget(Noisy with { BaseVolatility = double.NaN }, OtherSeed));
        Should.Throw<ArgumentException>(() => run.Update(Noisy with { Smoothing = -1 }, OtherSeed));

        run.Parameters.ShouldBe(Noisy);
        run.Seed.ShouldBe(Seed.Default);
        run.Ready.ShouldBe(run.Max);
        run.ItemsComputed.ShouldBe(run.Max);
        Values(run.Snapshot(run.Max)).ShouldBe(expected);
    }

    [Fact]
    public void Retarget_ModelChange_ResetsReadyToZero()
    {
        var run = new Lab11Run(Defaults, Seed.Default);
        foreach (var changed in new[]
        {
            Defaults with { BaseVolatility = 0.25 },
            Defaults with { Skew = 0.1 },
            Defaults with { Curvature = 0.3 },
            Defaults with { TermSlope = 0.2 },
        })
        {
            run.Update(Defaults, Seed.Default);
            run.Retarget(changed, Seed.Default);
            run.Ready.ShouldBe(0);
        }

        var before = run.ItemsComputed;
        run.Fill(run.Max, int.MaxValue);
        (run.ItemsComputed - before).ShouldBe(run.Max);
        Values(run.Snapshot(run.Max))
            .ShouldBe(Values(new Lab11Run(Defaults with { TermSlope = 0.2 }, Seed.Default).Snapshot(Lab11Grid.WorkItems)));
    }

    [Fact]
    public void Retarget_NoiseOrSmoothingChange_KeepsForwardSolve()
    {
        var run = new Lab11Run(Defaults, Seed.Default);
        foreach (var changed in new[] { Defaults with { Noise = 0.02 }, Defaults with { Noise = 0.02, Smoothing = 4 } })
        {
            var before = run.ItemsComputed;
            run.Retarget(changed, Seed.Default);
            run.Ready.ShouldBe(100);
            run.Fill(run.Max, int.MaxValue);
            (run.ItemsComputed - before).ShouldBe(run.Max - 100);
        }

        Values(run.Snapshot(run.Max))
            .ShouldBe(Values(new Lab11Run(Defaults with { Noise = 0.02, Smoothing = 4 }, Seed.Default).Snapshot(Lab11Grid.WorkItems)));
    }

    [Fact]
    public void Retarget_SeedChangeAtZeroNoise_ComputesNothing()
    {
        var run = new Lab11Run(Defaults with { Smoothing = 2 }, Seed.Default);

        run.Retarget(Defaults with { Smoothing = 2 }, OtherSeed);

        run.Ready.ShouldBe(run.Max);
        run.ItemsComputed.ShouldBe(run.Max);
        run.Seed.ShouldBe(OtherSeed);
        Values(run.Snapshot(run.Max))
            .ShouldBe(Values(new Lab11Run(Defaults with { Smoothing = 2 }, OtherSeed).Snapshot(Lab11Grid.WorkItems)));
    }

    [Fact]
    public void Retarget_SeedChangeAtNonZeroNoise_KeepsForwardSolve()
    {
        var run = new Lab11Run(Noisy, Seed.Default);

        run.Retarget(Noisy, OtherSeed);
        run.Ready.ShouldBe(100);
        run.Fill(run.Max, int.MaxValue);

        run.ItemsComputed.ShouldBe(2 * run.Max - 100);
        run.NormalsDrawn.ShouldBe(2 * Cells);
        Values(run.Snapshot(run.Max)).ShouldBe(Values(new Lab11Run(Noisy, OtherSeed).Snapshot(Lab11Grid.WorkItems)));
    }

    [Fact]
    public void Retarget_ViewChange_ComputesNothing()
    {
        var run = new Lab11Run(Noisy, Seed.Default);
        var expected = Values(run.Snapshot(run.Max));

        run.Retarget(Noisy with { SliceMaturity = 1.5 }, Seed.Default);
        run.Ready.ShouldBe(run.Max);
        run.Retarget(Noisy with { SliceMaturity = 1.5, Surface = Lab11Surface.Error }, Seed.Default);
        run.Ready.ShouldBe(run.Max);

        run.ItemsComputed.ShouldBe(run.Max);
        Values(run.Snapshot(run.Max)).ShouldBe(expected);
    }

    [Fact]
    public void Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs()
    {
        // A sequence of partial fills and changes of every kind, then the final inputs.
        var run = Lab11Run.Unfilled(Defaults, Seed.Default);
        run.Fill(run.Max, 120);
        run.Retarget(Defaults with { Noise = 0.02 }, Seed.Default);
        run.Fill(run.Max, 260);
        run.Retarget(Defaults with { Noise = 0.02 }, OtherSeed);
        run.Fill(run.Max, 90);
        run.Retarget(Defaults with { Noise = 0, Smoothing = 3 }, Seed.Default);
        run.Update(Defaults with { Noise = 0, Smoothing = 3, SliceMaturity = 1 }, OtherSeed);
        run.Retarget(Defaults with { Skew = 0.2, Noise = 0.03, Smoothing = 3 }, OtherSeed);
        run.Fill(run.Max, 700);
        run.Update(Defaults with { Skew = 0.2, Noise = 0.03, Smoothing = 1 }, Seed.Default);
        var final = Defaults with { Skew = 0.2, Noise = 0.03, Smoothing = 1, Surface = Lab11Surface.Implied };
        run.Update(final, Seed.Default);

        Values(run.Snapshot(run.Max)).ShouldBe(Values(new Lab11Run(final, Seed.Default).Snapshot(Lab11Grid.WorkItems)));

        // ENG-03: back to an earlier state redraws nothing stale.
        var second = new Lab11Run(Noisy, OtherSeed);
        second.Update(Noisy, Seed.Default);
        second.Update(Noisy with { Noise = 0 }, OtherSeed);
        second.Update(Noisy, OtherSeed);

        Values(second.Snapshot(second.Max)).ShouldBe(Values(new Lab11Run(Noisy, OtherSeed).Snapshot(Lab11Grid.WorkItems)));
    }

    [Fact]
    public void Update_ParameterRangeCorners_DoNotThrowAndValuesAreFiniteOrUndefined()
    {
        var run = Lab11Run.Unfilled(Defaults, Seed.Default);
        foreach (var baseVolatility in new[] { 0.05, 0.60 })
        foreach (var skew in new[] { -0.5, 0.5 })
        foreach (var curvature in new[] { 0.0, 0.5 })
        foreach (var termSlope in new[] { -0.3, 0.5 })
        foreach (var (noise, smoothing) in new[] { (0.0, 0.0), (0.05, 10.0) })
        {
            var parameters = Defaults with
            {
                BaseVolatility = baseVolatility,
                Skew = skew,
                Curvature = curvature,
                TermSlope = termSlope,
                Noise = noise,
                Smoothing = smoothing,
            };
            run.Update(parameters, Seed.Default);
            var snapshot = run.Snapshot(run.Max);
            var name = $"{parameters}";

            ForEachCell((m, q) =>
            {
                double.IsFinite(snapshot.TrueLocalVolatility(m, q)).ShouldBeTrue(name);
                double.IsFinite(snapshot.Price(m, q)).ShouldBeTrue(name);
                double.IsFinite(snapshot.Quote(m, q)).ShouldBeTrue(name);
                snapshot.TryImpliedVolatility(m, q, out var implied);
                double.IsFinite(implied).ShouldBeTrue(name);
                snapshot.RecoveredStatus(m, q).ShouldNotBe(Lab11CellStatus.NotFinite, name);
                snapshot.TryRecovered(m, q, out var recovered);
                double.IsFinite(recovered).ShouldBeTrue(name);
                snapshot.TryError(m, q, out var error);
                double.IsFinite(error).ShouldBeTrue(name);
                snapshot.TryRepricedPrice(m, q, out var price);
                double.IsFinite(price).ShouldBeTrue(name);
            });

            foreach (var estimate in new[] { snapshot.MaxInteriorError, snapshot.MaxInteriorRepricingDifference })
            {
                if (estimate.IsDefined)
                {
                    double.IsFinite(estimate.Value).ShouldBeTrue(name);
                }
                else
                {
                    estimate.Reason.ShouldBeOfType<NoValidCell>(name);
                }
            }
        }
    }

    // ---- Pinned v1 values ----

    // Engine v1, seed 3f9a01c2, generated once by this implementation and pinned (spec Q-037
    // Acceptance): prices and quotes at relative 1e-12 (absolute near zero), implied volatility at
    // absolute 1e-10 where the vega is at least 1, recovered volatility at relative 1e-9 where
    // 4.5^2 CKK >= 1e-4 Q, MaxInteriorError at relative 1e-6, the repricing difference at absolute
    // 1e-9; statuses and counts exact after the margin assert over every cell.
    [Fact]
    public void Snapshot_Defaults_MatchesPinnedV1GoldenValues()
    {
        // The margins hold at Q-038 rule 5's three states as well: try-noise and try-smoothing.
        AssertMargins(new Lab11Run(TryThisParameters("try-noise"), Seed.Default), "try-noise");
        AssertMargins(new Lab11Run(TryThisParameters("try-smoothing"), Seed.Default), "try-smoothing");

        AssertMatchesGolden(
            Defaults,
            [
                new GoldenCell(5, 14, 12.379367741415233, 12.379367741415233, 0.2041808079947302, Lab11CellStatus.Valid, 0.20621087136369098),
                new GoldenCell(5, 17, 3.0551169172608197, 3.0551169172608197, 0.199391458320337, Lab11CellStatus.Valid, 0.20118190550162904),
                new GoldenCell(5, 20, 0.2778785810666282, 0.2778785810666282, 0.19635698564345028, Lab11CellStatus.Valid, 0.18883750164136215),
                new GoldenCell(24, 14, 15.01805776033451, 15.01805776033451, 0.20396962896859205, Lab11CellStatus.Valid, 0.20839338234941102),
                new GoldenCell(24, 17, 7.203094957071196, 7.203094957071196, 0.19964035266838903, Lab11CellStatus.Valid, 0.19947964259817538),
                new GoldenCell(24, 20, 2.8659302576782846, 2.8659302576782846, 0.19604917785401899, Lab11CellStatus.Valid, 0.1920612370277605),
                new GoldenCell(44, 14, 17.26985428230838, 17.26985428230838, 0.20402817626836983, Lab11CellStatus.Valid, 0.20822614092687902),
                new GoldenCell(44, 17, 9.945328654760356, 9.945328654760356, 0.1997281208692706, Lab11CellStatus.Valid, 0.19929568159357366),
                new GoldenCell(44, 20, 5.237795056098642, 5.237795056098642, 0.19613861119327763, Lab11CellStatus.Valid, 0.19209144336459855),
            ],
            new GoldenTotals(new Lab11ArbitrageChecks(0, 0, 0, 0), 728, 728, 0.029870434779659394, 0.052048512754683474));
    }

    // sigma0 0.35, skew 0.2, curv 0.3, slope -0.2, noise 0.01, smooth 2.
    [Fact]
    public void Snapshot_NoisySmoothedRun_MatchesPinnedV1GoldenValues()
    {
        AssertMatchesGolden(
            NoisySmoothed,
            [
                new GoldenCell(5, 14, 13.773776765770116, 13.80183364100239, 0.3409400065518645, Lab11CellStatus.Valid, 0.32959526073748296),
                new GoldenCell(5, 17, 5.735229957372674, 5.764738678105782, 0.3444833467169638, Lab11CellStatus.Valid, 0.34022122014945094),
                new GoldenCell(5, 20, 1.899484726287743, 1.9320095786921851, 0.3503308798416884, Lab11CellStatus.Valid, 0.37684467327932997),
                new GoldenCell(24, 14, 18.57615379077219, 18.593359516550674, 0.3147290656104502, Lab11CellStatus.Valid, 0.27716363813713757),
                new GoldenCell(24, 17, 11.872839500521781, 11.886925046868104, 0.3185592621091875, Lab11CellStatus.Valid, 0.286241950013129),
                new GoldenCell(24, 20, 7.411830241242273, 7.426220002833021, 0.32302224437575056, Lab11CellStatus.Valid, 0.28149636694509983),
                new GoldenCell(44, 14, 21.127828557768602, 21.14482139569756, 0.28906422701011036, Lab11CellStatus.Valid, 0.2171498210952409),
                new GoldenCell(44, 17, 14.838516120713976, 14.861511559635092, 0.2927671108372284, Lab11CellStatus.Valid, 0.2503619600626774),
                new GoldenCell(44, 20, 10.372620667981646, 10.385716067644996, 0.2965975154543179, Lab11CellStatus.Valid, 0.23147049683423454),
            ],
            new GoldenTotals(new Lab11ArbitrageChecks(254, 206, 487, 331), 767, 767, 2.2704199619746017, 0.06503097040021322));
    }

    // ---- Helpers ----

    // The pinned run of Acceptance's second golden state.
    private static readonly Lab11Parameters NoisySmoothed = Defaults with
    {
        BaseVolatility = 0.35, Skew = 0.2, Curvature = 0.3, TermSlope = -0.2, Noise = 0.01, Smoothing = 2,
    };

    // The nine golden cells: T 0.22, 0.98 and 1.78 by K 88, 101.5 and 115.
    private static readonly (int M, int Q)[] GoldenCells =
        [(5, 14), (5, 17), (5, 20), (24, 14), (24, 17), (24, 20), (44, 14), (44, 17), (44, 20)];

    private sealed record GoldenCell(int M, int Q, double Price, double Quote, double Implied, Lab11CellStatus Status, double Recovered);

    private sealed record GoldenTotals(
        Lab11ArbitrageChecks Checks, int InvalidCount, int SubstitutedCount, double MaxInteriorError, double MaxInteriorRepricingDifference);

    // The run at parameters and the default seed against its pinned values, at Acceptance's
    // tolerances, each after its precondition; statuses and counts exact after the margin assert.
    private static void AssertMatchesGolden(Lab11Parameters parameters, GoldenCell[] cells, GoldenTotals totals)
    {
        var run = new Lab11Run(parameters, Seed.Default);
        AssertMargins(run, "golden");
        var snapshot = run.Snapshot(run.Max);

        cells.Select(c => (c.M, c.Q)).ShouldBe(GoldenCells);
        foreach (var cell in cells)
        {
            var (m, q) = (cell.M, cell.Q);
            var label = $"({m}, {q})";
            Close(snapshot.Price(m, q), cell.Price, $"price at {label}");
            Close(snapshot.Quote(m, q), cell.Quote, $"quote at {label}");

            snapshot.TryImpliedVolatility(m, q, out var implied).ShouldBeTrue($"implied defined at {label}");
            BlackScholes.Vega(OptionType.Call, 100, Lab11Grid.QuoteStrike(q), Lab11Grid.QuoteMaturity(m), 0, cell.Implied)
                .ShouldBeGreaterThanOrEqualTo(1, $"vega at {label}");
            implied.ShouldBe(cell.Implied, 1e-10, $"implied at {label}");

            snapshot.RecoveredStatus(m, q).ShouldBe(cell.Status, $"status at {label}");
            if (cell.Status == Lab11CellStatus.Valid)
            {
                (4.5 * 4.5 * run.Convexity(m, q)).ShouldBeGreaterThanOrEqualTo(1e-4 * snapshot.Quote(m, q), $"convexity at {label}");
                snapshot.TryRecovered(m, q, out var recovered).ShouldBeTrue();
                recovered.ShouldBe(cell.Recovered, 1e-9 * Math.Abs(cell.Recovered), $"recovered at {label}");
            }
        }

        snapshot.Checks.ShouldBe(totals.Checks);
        snapshot.InvalidCount.ShouldBe(totals.InvalidCount);
        snapshot.SubstitutedCount.ShouldBe(totals.SubstitutedCount);
        snapshot.MaxInteriorError.Value.ShouldBe(totals.MaxInteriorError, 1e-6 * totals.MaxInteriorError);
        snapshot.MaxInteriorRepricingDifference.Value.ShouldBe(totals.MaxInteriorRepricingDifference, 1e-9);
    }

    // Relative 1e-12, or absolute 1e-12 near zero.
    private static void Close(double actual, double expected, string label) =>
        actual.ShouldBe(expected, 1e-12 * Math.Max(1, Math.Abs(expected)), label);

    // Acceptance's margin assert over every one of the 2 550 cells: no non-edge CKK within 1e-12
    // of the convexity floor, no CT within 1e-12 of 0 on a cell passing it, and no checked
    // quantity of the four checks within 1e-12 of its slacked bound.
    private static void AssertMargins(Lab11Run run, string label)
    {
        const double Margin = 1e-12;
        var snapshot = run.Snapshot(run.Max);
        ForEachCell((m, q) =>
        {
            var at = $"{label} at ({m}, {q})";
            if (snapshot.RecoveredStatus(m, q) != Lab11CellStatus.Edge)
            {
                var ckk = run.Convexity(m, q);
                Math.Abs(ckk - 1e-6).ShouldBeGreaterThanOrEqualTo(Margin, $"CKK {at}");
                if (ckk >= 1e-6)
                {
                    Math.Abs(run.TimeDerivative(m, q)).ShouldBeGreaterThanOrEqualTo(Margin, $"CT {at}");
                }
            }

            var quote = snapshot.Quote(m, q);
            var distances = new List<double>(7)
            {
                quote - (Math.Max(100 - Lab11Grid.QuoteStrike(q), 0) - Slack),
                100 + Slack - quote,
            };
            if (q < 50)
            {
                var step = snapshot.Quote(m, q + 1) - quote;
                distances.Add(step - (-4.5 - Slack));
                distances.Add(Slack - step);
            }

            if (q > 0 && q < 50)
            {
                distances.Add(snapshot.Quote(m, q - 1) - 2 * quote + snapshot.Quote(m, q + 1) + Slack);
            }

            if (m < 49)
            {
                distances.Add(snapshot.Quote(m + 1, q) - quote + Slack);
            }

            foreach (var distance in distances)
            {
                Math.Abs(distance).ShouldBeGreaterThanOrEqualTo(Margin, $"check {at}");
            }
        });
    }

    // At eps = 0 the only invalid interior statuses are LowConvexity (O-07).
    private static void AssertOnlyLowConvexityInvalidInInterior(Lab11Snapshot snapshot) =>
        ForEachCell((m, q) =>
        {
            var status = snapshot.RecoveredStatus(m, q);
            if (Lab11Grid.IsInterior(m, q) && status != Lab11CellStatus.Valid)
            {
                status.ShouldBe(Lab11CellStatus.LowConvexity, $"({m}, {q})");
            }
        });

    // The acceptance region of LAB11-1/-2 (DEC-341): T >= 0.5 (m >= 12, fine j = 2m + 1 >= 25)
    // and |ln(K/100)| < sigma0 sqrt(T); the value is asked only of valid cells.
    private static bool InAcceptanceRegion(int m, int q, double baseVolatility) =>
        m >= 12 && Math.Abs(Math.Log(Lab11Grid.QuoteStrike(q) / 100)) < baseVolatility * Math.Sqrt(Lab11Grid.QuoteMaturity(m));

    // The value, null on a cell that is not valid, within bound on the acceptance region and
    // within the 5e-2 guard on the interior region; the worst value per row and on the
    // acceptance region to the output.
    private static void AssertDecidedTolerance(string label, double baseVolatility, Func<int, int, double?> value, double bound)
    {
        var acceptance = (Value: 0.0, M: -1, Q: -1);
        var count = 0;
        ForEachCell((m, q) =>
        {
            if (!InAcceptanceRegion(m, q, baseVolatility) || value(m, q) is not { } v)
            {
                return;
            }

            count += 1;
            v.ShouldBeLessThanOrEqualTo(bound, $"{label} at ({m}, {q})");
            if (v > acceptance.Value)
            {
                acceptance = (v, m, q);
            }
        });

        count.ShouldBeGreaterThan(0, label);
        var interior = WriteWorstPerRow(label, (m, q) => Lab11Grid.IsInterior(m, q) ? value(m, q) : null);
        interior.Value.ShouldBeLessThanOrEqualTo(5e-2, label);
        TestContext.Current.TestOutputHelper?.WriteLine(
            $"{label}: acceptance region ({count} cells) worst {acceptance.Value:E3} at T {Lab11Grid.QuoteMaturity(acceptance.M):F2}, K {Lab11Grid.QuoteStrike(acceptance.Q)}; interior worst {interior.Value:E3}");
    }

    // The worst value per maturity row and its (T, K) to the output, and the worst overall.
    private static (double Value, int M, int Q) WriteWorstPerRow(string label, Func<int, int, double?> value)
    {
        var overall = (Value: 0.0, M: -1, Q: -1);
        for (var m = 0; m < Lab11Grid.QuoteMaturityCount; m++)
        {
            var row = (Value: -1.0, Q: -1);
            for (var q = 0; q < QuoteStrikes; q++)
            {
                if (value(m, q) is { } v && v > row.Value)
                {
                    row = (v, q);
                }
            }

            if (row.Q < 0)
            {
                continue;
            }

            if (row.Value > overall.Value)
            {
                overall = (row.Value, m, row.Q);
            }

            TestContext.Current.TestOutputHelper?.WriteLine(
                $"{label}, T {Lab11Grid.QuoteMaturity(m):F2}: worst {row.Value:E3} at K {Lab11Grid.QuoteStrike(row.Q)}");
        }

        return overall;
    }

    // Z_(m, q): the first normal of item m * 51 + q of the stream ("lab11", "noise").
    private static double Z(Seed seed, int m, int q) =>
        new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab11", "noise"), (ulong)(m * 51 + q))).NextNormal();

    private static void ForEachCell(Action<int, int> action)
    {
        for (var m = 0; m < Lab11Grid.QuoteMaturityCount; m++)
        {
            for (var q = 0; q < QuoteStrikes; q++)
            {
                action(m, q);
            }
        }
    }

    private static double At(double[] table, int m, int q) => table[m * QuoteStrikes + q];

    private static Lab11Snapshot TryThisSnapshot(string id) =>
        new Lab11Run(TryThisParameters(id), Seed.Default).Snapshot(Lab11Grid.WorkItems);

    private static Lab11Parameters TryThisParameters(string id) =>
        Lab11Parameters.From(Lab11.Definition.TryThis.Single(t => t.Id == id).ApplyTo(Lab11.Definition.Defaults()));

    private static int InteriorInvalid(Lab11Snapshot snapshot)
    {
        var count = 0;
        ForEachCell((m, q) =>
            count += Lab11Grid.IsInterior(m, q) && snapshot.RecoveredStatus(m, q) != Lab11CellStatus.Valid ? 1 : 0);
        return count;
    }

    // Every value a snapshot exposes, in a fixed order, as doubles: NaN where its stage is not
    // complete or a Try accessor is false, so two snapshots compare as two arrays.
    private static double[] Values(Lab11Snapshot snapshot)
    {
        var stages = snapshot.CompleteStages;
        var values = new List<double>(8 * Cells + 12);
        ForEachCell((m, q) =>
        {
            values.Add(snapshot.TrueLocalVolatility(m, q));
            values.Add(stages.HasFlag(Lab11Stages.Forward) ? snapshot.Price(m, q) : double.NaN);
            values.Add(stages.HasFlag(Lab11Stages.Quotes) ? snapshot.Quote(m, q) : double.NaN);
            values.Add(stages.HasFlag(Lab11Stages.Implied) && snapshot.TryImpliedVolatility(m, q, out var implied) ? implied : double.NaN);
            values.Add(stages.HasFlag(Lab11Stages.Recovered) ? (int)snapshot.RecoveredStatus(m, q) : double.NaN);
            values.Add(stages.HasFlag(Lab11Stages.Recovered) && snapshot.TryRecovered(m, q, out var recovered) ? recovered : double.NaN);
            values.Add(stages.HasFlag(Lab11Stages.Recovered) && snapshot.TryError(m, q, out var error) ? error : double.NaN);
            values.Add(stages.HasFlag(Lab11Stages.Repriced) && snapshot.TryRepricedPrice(m, q, out var price) ? price : double.NaN);
        });

        if (stages.HasFlag(Lab11Stages.Quotes))
        {
            var checks = snapshot.Checks;
            values.AddRange([checks.BoundViolations, checks.MonotonicityViolations, checks.ConvexityViolations, checks.CalendarViolations]);
        }
        else
        {
            values.AddRange([double.NaN, double.NaN, double.NaN, double.NaN]);
        }

        values.Add(stages.HasFlag(Lab11Stages.Recovered) ? snapshot.InvalidCount : double.NaN);
        values.Add(stages.HasFlag(Lab11Stages.Recovered) && snapshot.MaxInteriorError.IsDefined ? snapshot.MaxInteriorError.Value : double.NaN);
        values.Add(stages.HasFlag(Lab11Stages.Repriced) ? snapshot.SubstitutedCount : double.NaN);
        values.Add(stages.HasFlag(Lab11Stages.Repriced) && snapshot.MaxInteriorRepricingDifference.IsDefined
            ? snapshot.MaxInteriorRepricingDifference.Value
            : double.NaN);
        return [.. values];
    }

    // Every accessor of a stage not in stages throws InvalidOperationException; those of a stage in
    // it do not.
    private static void AssertStageAccess(Lab11Snapshot snapshot, Lab11Stages stages)
    {
        var members = new (Lab11Stages Stage, Action Read)[]
        {
            (Lab11Stages.Forward, () => snapshot.Price(10, 10)),
            (Lab11Stages.Quotes, () => snapshot.Quote(10, 10)),
            (Lab11Stages.Quotes, () => _ = snapshot.Checks),
            (Lab11Stages.Recovered, () => snapshot.RecoveredStatus(10, 10)),
            (Lab11Stages.Recovered, () => snapshot.TryRecovered(10, 10, out _)),
            (Lab11Stages.Recovered, () => snapshot.TryError(10, 10, out _)),
            (Lab11Stages.Recovered, () => _ = snapshot.InvalidCount),
            (Lab11Stages.Recovered, () => _ = snapshot.MaxInteriorError),
            (Lab11Stages.Repriced, () => snapshot.TryRepricedPrice(10, 10, out _)),
            (Lab11Stages.Repriced, () => _ = snapshot.SubstitutedCount),
            (Lab11Stages.Repriced, () => _ = snapshot.MaxInteriorRepricingDifference),
            (Lab11Stages.Implied, () => snapshot.TryImpliedVolatility(10, 10, out _)),
        };

        foreach (var (stage, read) in members)
        {
            if (stages.HasFlag(stage))
            {
                read();
            }
            else
            {
                Should.Throw<InvalidOperationException>(read, $"{stage}");
            }
        }

        snapshot.TrueLocalVolatility(10, 10).ShouldBeGreaterThan(0);
        snapshot.Theory.ShouldNotBeNull();
    }

    // The four checks recounted from the quotes, and the highest quote index of any failing
    // quote, pair or triple (a triple is named by its middle quote).
    private static Lab11ArbitrageChecks Count(Lab11Snapshot snapshot, out int highest)
    {
        int bounds = 0, monotonicity = 0, convexity = 0, calendar = 0;
        var high = -1;
        void Fail(params int[] quotes)
        {
            high = Math.Max(high, quotes.Max());
        }

        ForEachCell((m, q) =>
        {
            var quote = snapshot.Quote(m, q);
            if (!(Math.Max(100 - Lab11Grid.QuoteStrike(q), 0) - Slack <= quote && quote <= 100 + Slack))
            {
                bounds += 1;
                Fail(q);
            }

            if (q < 50)
            {
                var step = snapshot.Quote(m, q + 1) - quote;
                if (!(-4.5 - Slack <= step && step <= Slack))
                {
                    monotonicity += 1;
                    Fail(q, q + 1);
                }
            }

            if (q > 0 && q < 50 && !(snapshot.Quote(m, q - 1) - 2 * quote + snapshot.Quote(m, q + 1) >= -Slack))
            {
                convexity += 1;
                Fail(q);
            }

            if (m < 49 && !(snapshot.Quote(m + 1, q) - quote >= -Slack))
            {
                calendar += 1;
                Fail(q);
            }
        });

        highest = high;
        return new Lab11ArbitrageChecks(bounds, monotonicity, convexity, calendar);
    }

    // The smallest distance of each checked quantity to its slacked bound (positive: passes).
    private static (double Bounds, double Monotonicity, double Convexity, double Calendar) WorstMargins(Lab11Snapshot snapshot)
    {
        double bounds = double.PositiveInfinity, monotonicity = bounds, convexity = bounds, calendar = bounds;
        ForEachCell((m, q) =>
        {
            var quote = snapshot.Quote(m, q);
            bounds = Math.Min(bounds, Math.Min(quote - (Math.Max(100 - Lab11Grid.QuoteStrike(q), 0) - Slack), 100 + Slack - quote));
            if (q < 50)
            {
                var step = snapshot.Quote(m, q + 1) - quote;
                monotonicity = Math.Min(monotonicity, Math.Min(step + 4.5 + Slack, Slack - step));
            }

            if (q > 0 && q < 50)
            {
                convexity = Math.Min(convexity, snapshot.Quote(m, q - 1) - 2 * quote + snapshot.Quote(m, q + 1) + Slack);
            }

            if (m < 49)
            {
                calendar = Math.Min(calendar, snapshot.Quote(m + 1, q) - quote + Slack);
            }
        });

        return (bounds, monotonicity, convexity, calendar);
    }
}
