using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// LAB15's smile, term structure and surface (spec Q-067 Domain items 3, 5, 6 and 8, Accessors):
// the grids, the out-of-the-money inversion and its undefined cases, LAB15-1 at xi 0.01, the skew,
// the at-the-money value against the theory, unit-spot invariance, the surface's reuse of the
// smile's sets, and the engine v1 goldens of this implementation.
public class Lab15SmileTests
{
    private static readonly Lab15Parameters Defaults = Lab15Parameters.From(Lab15.Definition.Defaults());

    // LAB15-1: xi 0.01, rho 0, v0 = theta 0.04, T 1.
    private static readonly Lab15Parameters NearBlackScholes = Defaults with
    {
        VolOfVol = 0.01, Correlation = 0.0, InitialVariance = 0.04, LongRunVariance = 0.04, Maturity = 1.0,
    };

    private static readonly Lab15Model Unit = new(1.0, 0.03, 0.04, 0.04, 2.0, 0.3, -0.7);

    // The capped corner at unit spot: v0 = theta 0.0025, kappa 0.1, xi 1.5, rho -0.95.
    private static readonly Lab15Model CappedUnit = new(1.0, 0.03, 0.0025, 0.0025, 0.1, 1.5, -0.95);

    [Theory]
    [InlineData(1.0)]
    [InlineData(0.1)]
    [InlineData(1.3)]
    [InlineData(3.0)]
    public void Grids_AreTheStatedMoneynessAndMaturities(double maturity)
    {
        var smile = Lab15Smile.For(Defaults with { Maturity = maturity });
        var surface = Lab15Surface.For(smile);

        smile.Moneyness.Count.ShouldBe(Lab15.SmileStrikeCount);
        for (var i = 0; i < Lab15.SmileStrikeCount; i++)
        {
            smile.Moneyness[i].ShouldBe((56 + i) / 80.0);
        }

        smile.Moneyness[0].ShouldBe(0.7);
        smile.Moneyness[16].ShouldBe(0.9);
        smile.Moneyness[24].ShouldBe(1.0);
        smile.Moneyness[32].ShouldBe(1.1);
        smile.Moneyness[56].ShouldBe(1.4);
        smile.SmileMaturities.ShouldBe([maturity / 4, maturity / 2, maturity]);
        smile.TermMaturities.Count.ShouldBe(Lab15.TermPointCount);
        for (var j = 1; j <= Lab15.TermPointCount; j++)
        {
            smile.TermMaturities[j - 1].ShouldBe(maturity * (j / 40.0));
        }

        surface.SurfaceMoneyness.Count.ShouldBe(Lab15.SurfaceStrikeCount);
        for (var i = 0; i < Lab15.SurfaceStrikeCount; i++)
        {
            surface.SurfaceMoneyness[i].ShouldBe((28 + i) / 40.0);
        }

        surface.SurfaceMaturities.Count.ShouldBe(Lab15.SurfaceMaturityCount);
        for (var j = 1; j <= Lab15.SurfaceMaturityCount; j++)
        {
            surface.SurfaceMaturities[j - 1].ShouldBe(maturity * (j / 20.0));
        }
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(0.1)]
    [InlineData(0.7)]
    [InlineData(2.9)]
    [InlineData(3.0)]
    public void TermMaturities_ContainSmileAndSurfaceMaturities(double maturity)
    {
        var smile = Lab15Smile.For(Defaults with { Maturity = maturity });
        var surface = Lab15Surface.For(smile);

        smile.SmileMaturities[0].ShouldBe(smile.TermMaturities[9]);
        smile.SmileMaturities[1].ShouldBe(smile.TermMaturities[19]);
        smile.SmileMaturities[2].ShouldBe(smile.TermMaturities[39]);
        for (var j = 1; j <= Lab15.SurfaceMaturityCount; j++)
        {
            surface.SurfaceMaturities[j - 1].ShouldBe(smile.TermMaturities[2 * j - 1]);
        }

        for (var i = 0; i < Lab15.SurfaceStrikeCount; i++)
        {
            surface.SurfaceMoneyness[i].ShouldBe(smile.Moneyness[2 * i]);
        }
    }

    [Theory]
    [InlineData(0.7, 1.0)]
    [InlineData(0.9, 0.25)]
    [InlineData(1.0, 1.0)]
    [InlineData(1.02, 1.0)]
    public void ImpliedVolatility_BelowForward_InvertsThePut(double strike, double maturity)
    {
        var forward = Math.Exp(Unit.Rate * maturity);
        strike.ShouldBeLessThanOrEqualTo(forward);
        var nodes = Lab15Nodes.ForStrike(Unit, strike, maturity);
        var integral = Lab15Heston.Integral(Unit, maturity, nodes, strike);
        var put = strike * Math.Exp(-Unit.Rate * maturity) - integral;

        var volatility = Lab15ImpliedVolatility.Of(Unit, strike, maturity, nodes);

        BlackScholes.TryImpliedVolatility(OptionType.Put, put, 1.0, strike, maturity, Unit.Rate, out var expected)
            .ShouldBeTrue();
        volatility.Value.ShouldBe(expected);
        BlackScholes.Price(OptionType.Put, 1.0, strike, maturity, Unit.Rate, volatility.Value).ShouldBe(put, 1e-12);
    }

    [Theory]
    [InlineData(1.1, 1.0)]
    [InlineData(1.4, 1.0)]
    [InlineData(1.2, 3.0)]
    [InlineData(1.04, 1.0)]
    public void ImpliedVolatility_AboveForward_InvertsTheCall(double strike, double maturity)
    {
        var forward = Math.Exp(Unit.Rate * maturity);
        strike.ShouldBeGreaterThan(forward);
        var nodes = Lab15Nodes.ForStrike(Unit, strike, maturity);
        var call = 1.0 - Lab15Heston.Integral(Unit, maturity, nodes, strike);

        var volatility = Lab15ImpliedVolatility.Of(Unit, strike, maturity, nodes);

        BlackScholes.TryImpliedVolatility(OptionType.Call, call, 1.0, strike, maturity, Unit.Rate, out var expected)
            .ShouldBeTrue();
        volatility.Value.ShouldBe(expected);
        BlackScholes.Price(OptionType.Call, 1.0, strike, maturity, Unit.Rate, volatility.Value).ShouldBe(call, 1e-12);
    }

    [Theory]
    [InlineData(1.0, 1.4)]
    [InlineData(1.0, 0.7)]
    [InlineData(100.0, 140.0)]
    [InlineData(100.0, 70.0)]
    public void ImpliedVolatility_PriceBelowFloor_IsUndefinedWithReason(double spot, double strike)
    {
        // An out-of-the-money price just below and just above ImpliedPriceFloor x S0.
        var m = Unit with { Spot = spot };
        var below = 0.9 * Lab15.ImpliedPriceFloor * spot;
        var above = 1.1 * Lab15.ImpliedPriceFloor * spot;

        var low = Lab15ImpliedVolatility.FromIntegral(m, strike, 0.25, IntegralOf(m, strike, 0.25, below), 0.0);
        var high = Lab15ImpliedVolatility.FromIntegral(m, strike, 0.25, IntegralOf(m, strike, 0.25, above), 0.0);

        low.IsDefined.ShouldBeFalse();
        low.Reason.ShouldBe(new NoImpliedVolatility());
        high.IsDefined.ShouldBeTrue();
    }

    [Theory]
    [InlineData(0.8)]
    [InlineData(1.0)]
    [InlineData(1.3)]
    public void ImpliedVolatility_OtmPriceBelowThousandTruncationBounds_IsUndefinedWithReason(double strike)
    {
        // A price of volatility 0.3 against the floor 1000 E: undefined at E = price / 999, the
        // same volatility at E = price / 1001.
        var price = OtmPrice(Unit, strike, 1.0, 0.3);

        var undefined = Lab15ImpliedVolatility.FromIntegral(Unit, strike, 1.0, IntegralOf(Unit, strike, 1.0, price), price / 999);
        var defined = Lab15ImpliedVolatility.FromIntegral(Unit, strike, 1.0, IntegralOf(Unit, strike, 1.0, price), price / 1001);

        undefined.IsDefined.ShouldBeFalse();
        undefined.Reason.ShouldBe(new NoImpliedVolatility());
        defined.Value.ShouldBe(0.3, 1e-9);
    }

    [Theory]
    [InlineData(0.9)]
    [InlineData(1.0)]
    [InlineData(1.2)]
    public void ImpliedVolatility_OutsideBracket_IsUndefinedWithReason(double strike)
    {
        // Volatility 6 is above the bracket [1e-4, 5]; a price at or above the out-of-the-money
        // option's upper no-arbitrage bound has no volatility.
        var forward = Math.Exp(Unit.Rate);
        var upper = strike <= forward ? strike * Math.Exp(-Unit.Rate) : 1.0;
        foreach (var price in new[] { OtmPrice(Unit, strike, 1.0, 6.0), upper, upper * 1.01 })
        {
            var volatility = Lab15ImpliedVolatility.FromIntegral(Unit, strike, 1.0, IntegralOf(Unit, strike, 1.0, price), 0.0);

            volatility.IsDefined.ShouldBeFalse();
            volatility.Reason.ShouldBe(new NoImpliedVolatility());
        }
    }

    [Fact]
    public void Smile_Xi001Rho0EqualVariancesT1_EveryDefinedVolatilityWithinOneEMinusThreeOfRootV0()
    {
        var smile = Lab15Smile.For(NearBlackScholes);
        var surface = Lab15Surface.For(smile);
        var defined = 0;

        foreach (var volatility in Values(smile, surface).Where(v => v.IsDefined))
        {
            volatility.Value.ShouldBe(0.2, 1e-3);
            defined++;
        }

        defined.ShouldBeGreaterThan(3 * Lab15.SmileStrikeCount);
    }

    [Fact]
    public void Smile_Xi001Rho0EqualVariancesT1_EveryStrikeAtTIsDefined()
    {
        var smile = Lab15Smile.For(NearBlackScholes);

        for (var i = 0; i < Lab15.SmileStrikeCount; i++)
        {
            smile.Volatility(2, i).IsDefined.ShouldBeTrue($"strike {i}");
        }

        for (var j = 1; j <= Lab15.TermPointCount; j++)
        {
            smile.TermVolatility(j).IsDefined.ShouldBeTrue($"term {j}");
        }
    }

    [Theory]
    [InlineData(-0.7)]
    [InlineData(-0.3)]
    [InlineData(-0.95)]
    public void Skew_NegativeRhoIsPositive_PositiveRhoIsNegative(double correlation)
    {
        var negative = Lab15Smile.For(Defaults with { Correlation = correlation });
        var positive = Lab15Smile.For(Defaults with { Correlation = -correlation });

        negative.Skew.Value.ShouldBeGreaterThan(0);
        positive.Skew.Value.ShouldBeLessThan(0);
    }

    [Fact]
    public void Skew_IsVolatilityAtPointNineMinusAtOnePointOne()
    {
        var smile = Lab15Smile.For(Defaults);

        smile.Skew.Value.ShouldBe(smile.Volatility(2, 16).Value - smile.Volatility(2, 32).Value);

        // The capped corner at T 0.1: 1.1 S0 is undefined, so the skew is.
        var capped = Lab15Smile.For(Defaults with
        {
            InitialVariance = 0.0025, LongRunVariance = 0.0025, MeanReversion = 0.1, VolOfVol = 1.5,
            Correlation = -0.95, Maturity = 0.1,
        });

        capped.Volatility(2, 16).IsDefined.ShouldBeTrue();
        capped.Volatility(2, 32).IsDefined.ShouldBeFalse();
        capped.Skew.IsDefined.ShouldBeFalse();
        capped.Skew.Reason.ShouldBe(new NoImpliedVolatility());
    }

    [Theory]
    [InlineData(1.0, -0.7)]
    [InlineData(0.1, -0.7)]
    [InlineData(3.0, 0.5)]
    [InlineData(1.7, 0.0)]
    public void AtmVolatility_EqualsTheoryAtmVolatility(double maturity, double correlation)
    {
        var parameters = Defaults with { Maturity = maturity, Correlation = correlation };

        var smile = Lab15Smile.For(parameters);

        smile.AtmVolatility.Value.ShouldBe(Lab15Theory.For(parameters).AtmVolatility.Value);
        smile.AtmVolatility.ShouldBeSameAs(smile.Volatility(2, 24));
        smile.TermVolatility(40).ShouldBeSameAs(smile.AtmVolatility);
    }

    [Theory]
    [InlineData(10.0)]
    [InlineData(37.5)]
    [InlineData(237.5)]
    [InlineData(300.0)]
    public void AtmVolatility_EqualsTheoryAtmVolatility_AtNonUnitSpot(double spot)
    {
        var parameters = Defaults with { Spot = spot };

        Lab15Smile.For(parameters).AtmVolatility.Value.ShouldBe(Lab15Theory.For(parameters).AtmVolatility.Value);
    }

    [Fact]
    public void Smile_DoesNotDependOnSpot()
    {
        var reference = Lab15Smile.For(Defaults with { Spot = 100.0 });

        foreach (var spot in new[] { 50.0, 237.5 })
        {
            AssertBitwise(reference, Lab15Smile.For(Defaults with { Spot = spot }), $"S0 {spot}");
        }
    }

    [Fact]
    public void VolatilityRange_IsOverDefinedValues_NullWhenNone()
    {
        // At T 3, r -0.02 of the capped corner 40 of 171 smile values are undefined.
        var smile = Lab15Smile.For(Defaults with
        {
            InitialVariance = 0.0025, LongRunVariance = 0.0025, MeanReversion = 0.1, VolOfVol = 1.5,
            Correlation = -0.95, Maturity = 3.0, Rate = -0.02,
        });
        var surface = Lab15Surface.For(smile);
        var smileValues = SmileValues(smile).ToArray();
        var surfaceValues = SurfaceValues(surface).ToArray();

        smile.UndefinedCount.ShouldBe(40);
        smile.UndefinedCount.ShouldBe(smileValues.Count(v => !v.IsDefined));
        smile.VolatilityRange.ShouldBe((
            smileValues.Where(v => v.IsDefined).Min(v => v.Value), smileValues.Where(v => v.IsDefined).Max(v => v.Value)));
        surface.UndefinedCount.ShouldBe(surfaceValues.Count(v => !v.IsDefined));
        surface.UndefinedCount.ShouldBeGreaterThan(0);
        surface.VolatilityRange.ShouldBe((
            surfaceValues.Where(v => v.IsDefined).Min(v => v.Value), surfaceValues.Where(v => v.IsDefined).Max(v => v.Value)));

        var none = Enumerable.Repeat(Estimate.Undefined(new NoImpliedVolatility()), 5).ToArray();
        Lab15Smile.Summary(none).ShouldBe((5, ((double, double)?)null));
        Lab15Smile.Summary([Estimate.Of(0.2), none[0], Estimate.Of(0.1)]).ShouldBe((1, ((double, double)?)(0.1, 0.2)));
    }

    [Fact]
    public void Accessors_OutOfRange_Throw()
    {
        var smile = Lab15Smile.For(Defaults);
        var surface = Lab15Surface.For(smile);

        Should.Throw<ArgumentOutOfRangeException>(() => smile.Volatility(-1, 0));
        Should.Throw<ArgumentOutOfRangeException>(() => smile.Volatility(3, 0));
        Should.Throw<ArgumentOutOfRangeException>(() => smile.Volatility(0, -1));
        Should.Throw<ArgumentOutOfRangeException>(() => smile.Volatility(0, 57));
        Should.Throw<ArgumentOutOfRangeException>(() => smile.TermVolatility(0));
        Should.Throw<ArgumentOutOfRangeException>(() => smile.TermVolatility(41));
        Should.Throw<ArgumentOutOfRangeException>(() => surface.Volatility(-1, 0));
        Should.Throw<ArgumentOutOfRangeException>(() => surface.Volatility(20, 0));
        Should.Throw<ArgumentOutOfRangeException>(() => surface.Volatility(0, -1));
        Should.Throw<ArgumentOutOfRangeException>(() => surface.Volatility(0, 29));
        Should.Throw<ArgumentNullException>(() => Lab15Surface.For(null!));
        Should.Throw<ArgumentNullException>(() => Lab15Smile.For(null!));

        // The stored instances, built once.
        smile.Volatility(2, 56).ShouldBeSameAs(smile.Volatility(2, 56));
        smile.TermVolatility(1).ShouldBeSameAs(smile.TermVolatility(1));
        surface.Volatility(19, 28).ShouldBeSameAs(surface.Volatility(19, 28));
        smile.Skew.ShouldBeSameAs(smile.Skew);
    }

    [Fact]
    public void Surface_ReusesSmileNodeSets_ComputesNoCharacteristicFunction()
    {
        var run = Lab15Run.Unfilled(Defaults, Seed.Default);
        run.Fill(40, int.MaxValue);
        var evaluated = run.CharacteristicFunctionsComputed;

        run.Fill(41, int.MaxValue).ShouldBe(41);

        run.CharacteristicFunctionsComputed.ShouldBe(evaluated);
        var snapshot = run.Snapshot(41);
        for (var j = 1; j <= Lab15.SurfaceMaturityCount; j++)
        {
            snapshot.Surface!.NodeSets[j - 1].ShouldBeSameAs(snapshot.Smile!.NodeSets[2 * j - 1]);
        }
    }

    [Theory]
    [InlineData(1.0, -0.7)]
    [InlineData(0.1, 0.5)]
    public void Surface_EqualsDirectComputation(double maturity, double correlation)
    {
        var parameters = Defaults with { Maturity = maturity, Correlation = correlation, Spot = 237.5 };
        var unit = Lab15Model.From(parameters).AtUnitSpot;

        var surface = Lab15Surface.For(Lab15Smile.For(parameters));

        for (var j = 0; j < Lab15.SurfaceMaturityCount; j++)
        {
            var t = maturity * ((j + 1) / 20.0);
            var nodes = Lab15Nodes.ForGrid(unit, t);
            for (var i = 0; i < Lab15.SurfaceStrikeCount; i++)
            {
                AssertBitwise(
                    Lab15ImpliedVolatility.Of(unit, (28 + i) / 40.0, t, nodes), surface.Volatility(j, i), $"{j},{i}");
            }
        }
    }

    [Fact]
    public void Smile_DoesNotDependOnSeedOrPathsTabKeys()
    {
        var reference = new Lab15Run(Defaults, Seed.Default).Snapshot(41);
        var other = Defaults with { CheckMoneyness = 1.7, Paths = 100, StepsPerYear = 12 };

        AssertBitwise(reference.Smile!, Lab15Smile.For(other), "kstar, paths, steps");
        AssertBitwise(reference.Smile!, Lab15Smile.For(other with { Tab = Lab15Tab.Paths }), "tab");
        var reseeded = new Lab15Run(other, new Seed(0x5eed_0001)).Snapshot(41);
        AssertBitwise(reference.Smile!, reseeded.Smile!, "seed");
        AssertBitwise(reference.Surface!, reseeded.Surface!, "seed");
    }

    [Fact]
    public void Smile_Defaults_MatchesPinnedV1GoldenValues()
    {
        // Engine v1 values of this implementation at the defaults (S0 100, r 0.03, v0 = theta 0.04,
        // kappa 2, xi 0.3, rho -0.7, T 1); a change is an engine version change (ENG-44).
        var smile = Lab15Smile.For(Defaults);
        var surface = Lab15Surface.For(smile);
        (int Maturity, int Strike, double Volatility)[] smileGolden =
        [
            (0, 0, 0.2660623226944442),
            (0, 24, 0.19744145721442474),
            (1, 16, 0.216061860144555),
            (1, 40, 0.16241015807246514),
            (2, 0, 0.2441590770166327),
            (2, 16, 0.21076307467166797),
            (2, 24, 0.19558000760970137),
            (2, 32, 0.18166483903885727),
            (2, 56, 0.15270430049657518),
        ];
        (int J, double Volatility)[] termGolden =
        [
            (1, 0.19966493198549431),
            (2, 0.19935025054928276),
            (7, 0.1980436409354771),
            (10, 0.19744145721442474),
            (25, 0.19584719443959744),
            (40, 0.19558000760970137),
        ];
        (int Maturity, int Strike, double Volatility)[] surfaceGolden =
        [
            (9, 14, 0.18659353934611106),
            (19, 0, 0.2441590770166327),
            (19, 28, 0.15270430049657518),
        ];

        foreach (var (maturity, strike, expected) in smileGolden)
        {
            smile.Volatility(maturity, strike).Value.ShouldBe(expected, 1e-12 * expected);
        }

        foreach (var (j, expected) in termGolden)
        {
            smile.TermVolatility(j).Value.ShouldBe(expected, 1e-12 * expected);
        }

        foreach (var (maturity, strike, expected) in surfaceGolden)
        {
            surface.Volatility(maturity, strike).Value.ShouldBe(expected, 1e-12 * expected);
        }

        smile.Skew.Value.ShouldBe(0.029098235632810693, 1e-12 * 0.029098235632810693);
        smile.UndefinedCount.ShouldBe(0);
        smile.VolatilityRange!.Value.Min.ShouldBe(0.1490264577559808, 1e-12 * 0.1490264577559808);
        smile.VolatilityRange!.Value.Max.ShouldBe(0.2660623226944442, 1e-12 * 0.2660623226944442);

        // At T / 20 = 0.05 the far wings price below the floor.
        surface.Volatility(0, 0).IsDefined.ShouldBeFalse();
        surface.Volatility(0, 28).IsDefined.ShouldBeFalse();
        surface.UndefinedCount.ShouldBe(17);
        surface.VolatilityRange!.Value.Min.ShouldBe(0.1489856225674925, 1e-12 * 0.1489856225674925);
        surface.VolatilityRange!.Value.Max.ShouldBe(0.2721991529163156, 1e-12 * 0.2721991529163156);
    }

    [Theory]
    [InlineData(0.1, 0.1, 1.5, -0.95, 0.1)]
    [InlineData(0.1, 0.1, 1.5, -0.95, -0.02)]
    [InlineData(3.0, 0.1, 1.5, -0.95, 0.1)]
    [InlineData(3.0, 0.1, 1.5, 0.95, -0.02)]
    [InlineData(3.0, 10.0, 0.01, 0.95, 0.1)]
    [InlineData(0.1, 10.0, 0.01, -0.95, -0.02)]
    public void Smile_ParameterCorners_DefinedOrUndefinedWithReasonNeverNaN(
        double maturity, double meanReversion, double volOfVol, double correlation, double rate)
    {
        foreach (var variance in new[] { 0.0025, 0.25 })
        {
            var parameters = Defaults with
            {
                Maturity = maturity, MeanReversion = meanReversion, VolOfVol = volOfVol, Correlation = correlation,
                Rate = rate, InitialVariance = variance, LongRunVariance = variance,
            };

            var smile = Lab15Smile.For(parameters);
            var surface = Lab15Surface.For(smile);

            foreach (var volatility in Values(smile, surface).Append(smile.Skew).Append(smile.AtmVolatility))
            {
                if (volatility.IsDefined)
                {
                    double.IsFinite(volatility.Value).ShouldBeTrue();
                }
                else
                {
                    volatility.Reason.ShouldBe(new NoImpliedVolatility());
                }
            }

            foreach (var volatility in Values(smile, surface).Where(v => v.IsDefined))
            {
                volatility.Value.ShouldBeInRange(1e-4, 5.0);
            }
        }
    }

    // Budget sequences in phi-equivalents, cycled through until the stepped work is done (spec
    // Q-071 rule 5): below a unit, one tail check, about one strike sum, large and mixed.
    public static TheoryData<string, int, int[]> SteppedItems
    {
        get
        {
            var data = new TheoryData<string, int, int[]>();
            int[][] budgets = [[0], [1], [40], [1000], [3, 50, 0, 200, 1]];
            foreach (var budget in budgets)
            {
                // Item 0: the whole smile at the defaults.
                data.Add("defaults", 0, budget);
            }

            foreach (var point in new[] { "corner-t3", "corner-t01" })
            {
                foreach (var item in new[] { 1, 2, 40 })
                {
                    data.Add(point, item, [1]);
                    data.Add(point, item, [3, 50, 0, 200, 1]);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(SteppedItems))]
    public void Builder_AnyBudget_SameValuesAsReference(string point, int item, int[] budgets)
    {
        var (model, maturity) = point switch
        {
            "defaults" => (Lab15Model.From(Defaults).AtUnitSpot, Defaults.Maturity),
            "corner-t3" => (CappedUnit, 3.0),
            _ => (CappedUnit, 0.1),
        };

        if (item == 0)
        {
            var builder = new Lab15Smile.Builder(model, maturity);
            for (var n = 0; !builder.IsComplete; n++)
            {
                var j = builder.Computed + 1;
                builder.Step(budgets[n % budgets.Length]).ShouldBeGreaterThan(0);
                builder.Computed.ShouldBeLessThanOrEqualTo(j, "a step never starts the next item");
            }

            var smile = builder.Build();
            AssertBitwise(Lab15Smile.For(Defaults), smile, "stepped defaults");
            for (var j = 1; j <= Lab15.TermPointCount; j++)
            {
                Lab15NodesTests.ShouldBeBitIdentical(smile.NodeSets[j - 1], ReferenceSet(model, maturity, j));
            }

            builder.CharacteristicFunctionsEvaluated.ShouldBe(smile.NodeSets.Sum(s => (long)s.CharacteristicFunctionCount));
            return;
        }

        // A single item of the capped corner (spec Q-071 rule 18), stepped from its start.
        var single = new Lab15Smile.Builder(model, maturity, item);
        var steps = 0;
        for (var n = 0; single.Computed < item; n++)
        {
            single.Step(budgets[n % budgets.Length]).ShouldBeGreaterThan(0);
            steps++;
        }

        single.Computed.ShouldBe(item);
        steps.ShouldBeGreaterThan(1);
        var t = maturity * (item / 40.0);
        var nodes = single.NodeSets[item - 1];
        Lab15NodesTests.ShouldBeBitIdentical(nodes, ReferenceSet(model, maturity, item));
        var whole = item % 2 == 0 ? Lab15Nodes.ForGrid(model, t) : Lab15Nodes.ForStrike(model, 1.0, t);
        AssertBitwise(Lab15ImpliedVolatility.Of(model, 1.0, t, whole), single.TermVolatilities[item - 1], "term point");
        if (item == 40)
        {
            for (var i = 0; i < Lab15.SmileStrikeCount; i++)
            {
                AssertBitwise(
                    Lab15ImpliedVolatility.Of(model, (56 + i) / 80.0, t, whole),
                    single.Volatilities[2 * Lab15.SmileStrikeCount + i],
                    $"strike {i}");
            }
        }
    }

    // The v1 reference set of term maturity j: a grid set for even j, the K = S0 set for odd j.
    private static Lab15V1Reference.NodeSet ReferenceSet(in Lab15Model model, double maturity, int j)
    {
        var t = maturity * (j / 40.0);
        return j % 2 == 0 ? Lab15V1Reference.ForGrid(model, t) : Lab15V1Reference.ForStrike(model, 1.0, t);
    }

    // Asserts two smiles hold the same doubles, bit for bit, and the same undefined values.
    internal static void AssertBitwise(Lab15Smile expected, Lab15Smile actual, string because)
    {
        expected.Moneyness.ShouldBe(actual.Moneyness, because);
        expected.SmileMaturities.ShouldBe(actual.SmileMaturities, because);
        expected.TermMaturities.ShouldBe(actual.TermMaturities, because);
        var e = SmileValues(expected).Concat(TermValues(expected)).Append(expected.Skew).Append(expected.AtmVolatility).ToArray();
        var a = SmileValues(actual).Concat(TermValues(actual)).Append(actual.Skew).Append(actual.AtmVolatility).ToArray();
        for (var i = 0; i < e.Length; i++)
        {
            AssertBitwise(e[i], a[i], $"{because}, value {i}");
        }

        actual.UndefinedCount.ShouldBe(expected.UndefinedCount, because);
        actual.VolatilityRange.ShouldBe(expected.VolatilityRange, because);
    }

    // Asserts two surfaces hold the same doubles, bit for bit, and the same undefined values.
    internal static void AssertBitwise(Lab15Surface expected, Lab15Surface actual, string because)
    {
        expected.SurfaceMoneyness.ShouldBe(actual.SurfaceMoneyness, because);
        expected.SurfaceMaturities.ShouldBe(actual.SurfaceMaturities, because);
        var e = SurfaceValues(expected).ToArray();
        var a = SurfaceValues(actual).ToArray();
        for (var i = 0; i < e.Length; i++)
        {
            AssertBitwise(e[i], a[i], $"{because}, cell {i}");
        }

        actual.UndefinedCount.ShouldBe(expected.UndefinedCount, because);
        actual.VolatilityRange.ShouldBe(expected.VolatilityRange, because);
    }

    private static void AssertBitwise(Estimate expected, Estimate actual, string because)
    {
        actual.IsDefined.ShouldBe(expected.IsDefined, because);
        if (expected.IsDefined)
        {
            BitConverter.DoubleToInt64Bits(actual.Value).ShouldBe(BitConverter.DoubleToInt64Bits(expected.Value), because);
        }
        else
        {
            actual.Reason.ShouldBe(expected.Reason, because);
        }
    }

    private static IEnumerable<Estimate> Values(Lab15Smile smile, Lab15Surface surface) =>
        SmileValues(smile).Concat(TermValues(smile)).Concat(SurfaceValues(surface));

    private static IEnumerable<Estimate> SmileValues(Lab15Smile smile)
    {
        for (var m = 0; m < 3; m++)
        {
            for (var i = 0; i < Lab15.SmileStrikeCount; i++)
            {
                yield return smile.Volatility(m, i);
            }
        }
    }

    private static IEnumerable<Estimate> TermValues(Lab15Smile smile)
    {
        for (var j = 1; j <= Lab15.TermPointCount; j++)
        {
            yield return smile.TermVolatility(j);
        }
    }

    private static IEnumerable<Estimate> SurfaceValues(Lab15Surface surface)
    {
        for (var j = 0; j < Lab15.SurfaceMaturityCount; j++)
        {
            for (var i = 0; i < Lab15.SurfaceStrikeCount; i++)
            {
                yield return surface.Volatility(j, i);
            }
        }
    }

    // The out-of-the-money Black-Scholes price at volatility sigma: the put for K <= F, else the call.
    private static double OtmPrice(in Lab15Model m, double strike, double maturity, double volatility)
    {
        var type = strike <= m.Spot * Math.Exp(m.Rate * maturity) ? OptionType.Put : OptionType.Call;
        return BlackScholes.Price(type, m.Spot, strike, maturity, m.Rate, volatility);
    }

    // The Lewis integral J whose out-of-the-money price is price.
    private static double IntegralOf(in Lab15Model m, double strike, double maturity, double price) =>
        strike <= m.Spot * Math.Exp(m.Rate * maturity) ? strike * Math.Exp(-m.Rate * maturity) - price : m.Spot - price;
}
