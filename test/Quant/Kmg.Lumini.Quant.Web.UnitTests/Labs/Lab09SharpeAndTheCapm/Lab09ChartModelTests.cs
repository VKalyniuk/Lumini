using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB09's chart model (spec Q-031, Stage module: layout v10 and the CAPM kind, The scatter, The
// risk decomposition, The Security Market Line): the axes and their fallbacks, the transformed
// points, the two lines, the decomposition, the SML values and ranges, the counters, the flags,
// NoData, compact, and layout v10's CAPM kind.
public class Lab09ChartModelTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const double Tolerance = 1e-12;

    // q = -Phi^-1(0.001), the ranges' quantile.
    private static readonly double Q = -Normal.InverseCdf(0.001);

    // The defaults: m_x 0.6 %, s_x 4.5 %, beta 1.2, alpha 0, s_eps 5 %, R_f 0.25 %, n 120, raw off.
    internal static Lab09Parameters Defaults() => Lab09Parameters.From(Lab09.Definition.Defaults());

    internal static RunComputation Filled(Lab09Parameters parameters, int? ready = null, Seed? seed = null)
    {
        var computation = new RunComputation(ready is null
            ? new Lab09Run(parameters, seed ?? Seed.Default)
            : Lab09Run.Unfilled(parameters, seed ?? Seed.Default));
        if (ready is { } r)
        {
            computation.Run.Fill(r, int.MaxValue);
        }

        return computation;
    }

    internal static Lab09ChartModel ModelOf(Lab09Parameters parameters, int progress, Lab09Axes? axes = null, bool compact = false)
    {
        var computation = Filled(parameters);
        return Lab09ChartModel.From(computation.Run.Snapshot(progress), parameters, computation, axes, compact);
    }

    private static int Flags(Lab09ChartModel model) => model.Pack().Layout[StageLayout.CapmFlagsIndex];

    // ------------------------------------------------------------------------------------- axes

    [Fact]
    public void Axes_AreMarketAndAssetRangesFromModelValues()
    {
        var parameters = Defaults();
        var theory = Lab09Theory.For(parameters);

        var axes = Lab09ChartModel.AxesFor(parameters);

        (axes.XMin, axes.XMax).ShouldBe((theory.MarketRange.Lower, theory.MarketRange.Upper + parameters.RiskFree));
        (axes.YMin, axes.YMax).ShouldBe((theory.AssetRange.Lower, theory.AssetRange.Upper + parameters.RiskFree));

        // From the model values only: the progress and the seed never move them (DS-19).
        ModelOf(parameters, 3).Axes.ShouldBe(axes);
        ModelOf(parameters, 120).Axes.ShouldBe(axes);
        var other = Filled(parameters, seed: new Seed(12_345u));
        Lab09ChartModel.From(other.Run.Snapshot(60), parameters, other).Axes.ShouldBe(axes);
        Lab09ChartModel.NotComputed(parameters, 7).Axes.ShouldBe(axes);
    }

    [Fact]
    public void Axes_RawOnOrOff_SpanBothStates()
    {
        foreach (var parameters in new[] { Defaults(), Defaults() with { MarketMean = -0.02, Beta = -1, RiskFree = 0.01 } })
        {
            var theory = Lab09Theory.For(parameters);
            var rf = parameters.RiskFree;

            var axes = Lab09ChartModel.AxesFor(parameters);

            Lab09ChartModel.AxesFor(parameters with { ShowRaw = true }).ShouldBe(axes);
            foreach (var shift in new[] { 0, rf })
            {
                axes.XMin.ShouldBeLessThanOrEqualTo(theory.MarketRange.Lower + shift);
                axes.XMax.ShouldBeGreaterThanOrEqualTo(theory.MarketRange.Upper + shift);
                axes.YMin.ShouldBeLessThanOrEqualTo(theory.AssetRange.Lower + shift);
                axes.YMax.ShouldBeGreaterThanOrEqualTo(theory.AssetRange.Upper + shift);
            }
        }
    }

    [Fact]
    public void Axes_ZeroAssetVariance_FallsBackToMarketHalfWidth()
    {
        var parameters = Defaults() with { Beta = 0, IdiosyncraticVolatility = 0, Alpha = 0.01 };
        var halfWidth = Q * parameters.MarketVolatility;

        var axes = Lab09ChartModel.AxesFor(parameters);

        Lab09Theory.For(parameters).TotalVariance.ShouldBe(0);
        axes.YMin.ShouldBe(0.01 - halfWidth, Tolerance);
        axes.YMax.ShouldBe(0.01 + halfWidth + parameters.RiskFree, Tolerance);
        (axes.YMax > axes.YMin).ShouldBeTrue();
        Lab09ChartModel.NotComputed(parameters, 0).Pack().Layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindCapm);
    }

    // ----------------------------------------------------------------------------------- points

    [Fact]
    public void Points_ArePrefixPairsFromTheAccessors()
    {
        var parameters = Defaults();
        var computation = Filled(parameters, ready: 50);

        var model = Lab09ChartModel.From(computation.Run.Provisional(80), parameters, computation);

        (model.Progress, model.Prefix, model.PointCount).ShouldBe((80, 50, 50));
        model.TagKind.ShouldBe(StageTagKind.Provisional);
        computation.Reads.ShouldBe(2 * 50);
        computation.HighestPeriod.ShouldBe(49);
        for (var t = 0; t < 50; t++)
        {
            model.PointX(t).ShouldBe(computation.Run.MarketExcess(t));
            model.PointY(t).ShouldBe(computation.Run.AssetExcess(t));
        }

        Should.Throw<ArgumentOutOfRangeException>(() => model.PointX(50));
        var (geometry, layout) = model.Pack();
        layout[StageLayout.CapmPointCountIndex].ShouldBe(50);
        geometry[StageLayout.CapmGeometryHeaderLength + (2 * 7)].ShouldBe(model.PointX(7));
        geometry[StageLayout.CapmGeometryHeaderLength + (2 * 7) + 1].ShouldBe(model.PointY(7));
    }

    [Fact]
    public void Points_Raw_AddRiskFreeToBoth()
    {
        var parameters = Defaults() with { RiskFree = 0.0075 };

        var excess = ModelOf(parameters, 120);
        var raw = ModelOf(parameters with { ShowRaw = true }, 120);

        raw.ShowRaw.ShouldBeTrue();
        raw.PointCount.ShouldBe(excess.PointCount);
        for (var t = 0; t < raw.PointCount; t++)
        {
            raw.PointX(t).ShouldBe(excess.PointX(t) + 0.0075);
            raw.PointY(t).ShouldBe(excess.PointY(t) + 0.0075);
        }
    }

    [Fact]
    public void Points_OutsideHeldAxes_AreCountedInTheCaption()
    {
        var parameters = Defaults();
        var wide = Lab09ChartModel.AxesFor(parameters);
        var held = wide with { XMin = -0.02, XMax = 0.02, YMin = -0.03, YMax = 0.03 };

        var model = ModelOf(parameters, 120, held);

        var expected = Enumerable.Range(0, 120).Count(t =>
            !(model.PointX(t) >= -0.02 && model.PointX(t) <= 0.02 && model.PointY(t) >= -0.03 && model.PointY(t) <= 0.03));
        expected.ShouldBeGreaterThan(0);
        model.PointsOutside.ShouldBe(expected);
        Enumerable.Range(0, 120).Count(t => !model.IsPointInside(t)).ShouldBe(expected);
        model.ScatterCaption(En.Lab, En.Lab09).ShouldBe(En.Lab09.ScatterOutside(expected, 120));
        model.Pack().Layout[StageLayout.CapmPointsOutsideIndex].ShouldBe(expected);

        // The DEC-54 caption joins with a middle dot; with every point inside, no outside caption.
        var withCaption = Lab09ChartModel.NotComputed(parameters, 7);
        withCaption.ScatterCaption(En.Lab, En.Lab09).ShouldBe(En.Lab.AboveLevelCaption);
        var inside = ModelOf(parameters, 120, wide with { XMin = -1, XMax = 1, YMin = -1, YMax = 1 });
        (inside.PointsOutside, inside.ScatterCaption(En.Lab, En.Lab09)).ShouldBe((0, null));
    }

    // ------------------------------------------------------------------------------------ lines

    [Fact]
    public void Lines_TrueAlwaysOlsOnlyWhenDefined()
    {
        var parameters = Defaults() with { Alpha = 0.004 };
        var computation = Filled(parameters);

        var one = Lab09ChartModel.From(computation.Run.Snapshot(1), parameters, computation);
        var full = Lab09ChartModel.From(computation.Run.Snapshot(120), parameters, computation);
        var none = Lab09ChartModel.NotComputed(parameters, 120);

        foreach (var model in new[] { one, full, none })
        {
            (model.TrueIntercept, model.TrueSlope).ShouldBe((0.004, 1.2));
        }

        one.HasOlsLine.ShouldBeFalse();
        double.IsNaN(one.OlsSlope).ShouldBeTrue();
        double.IsNaN(one.OlsIntercept).ShouldBeTrue();
        none.HasOlsLine.ShouldBeFalse();
        var snapshot = computation.Run.Snapshot(120);
        full.HasOlsLine.ShouldBeTrue();
        (full.OlsIntercept, full.OlsSlope).ShouldBe((snapshot.Alpha.Value, snapshot.Beta.Value));
        var (geometry, _) = full.Pack();
        (geometry[StageLayout.CapmOlsInterceptIndex], geometry[StageLayout.CapmOlsSlopeIndex]).ShouldBe((snapshot.Alpha.Value, snapshot.Beta.Value));
        (geometry[StageLayout.CapmTrueInterceptIndex], geometry[StageLayout.CapmTrueSlopeIndex]).ShouldBe((0.004, 1.2));
        double.IsNaN(one.Pack().Geometry[StageLayout.CapmOlsSlopeIndex]).ShouldBeTrue();
    }

    [Fact]
    public void Lines_Raw_InterceptsShiftByRiskFreeTimesOneMinusSlope()
    {
        var parameters = Defaults() with { Alpha = 0.002, RiskFree = 0.008, ShowRaw = true };
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(120);

        var model = Lab09ChartModel.From(snapshot, parameters, computation);
        var excess = ModelOf(parameters with { ShowRaw = false }, 120);

        model.TrueIntercept.ShouldBe(0.002 + (0.008 * (1 - 1.2)), Tolerance);
        model.TrueIntercept.ShouldBe(Lab09Theory.For(parameters).RawIntercept);
        model.OlsIntercept.ShouldBe(snapshot.Alpha.Value + (0.008 * (1 - snapshot.Beta.Value)), Tolerance);
        model.OlsSlope.ShouldBe(snapshot.Beta.Value);
        excess.TrueIntercept.ShouldBe(0.002);

        // Each line spans its own state's market range: raw [XMin + R_f, XMax], excess [XMin, XMax - R_f].
        (model.LineFrom, model.LineTo).ShouldBe((model.XMin + 0.008, model.XMax));
        (excess.LineFrom, excess.LineTo).ShouldBe((excess.XMin, excess.XMax - 0.008));

        // A raw line through a raw point is the excess line through the excess point, shifted by R_f.
        var x = 0.01;
        (model.TrueIntercept + (model.TrueSlope * (x + 0.008))).ShouldBe(excess.TrueIntercept + (excess.TrueSlope * x) + 0.008, Tolerance);
        (model.OlsIntercept + (model.OlsSlope * (x + 0.008))).ShouldBe(excess.OlsIntercept + (excess.OlsSlope * x) + 0.008, Tolerance);
    }

    // ------------------------------------------------------------------------------------- pack

    [Fact]
    public void Pack_OffsetsFollowTheHeaderAndPointCount()
    {
        foreach (var progress in new[] { 0, 1, 37, 120 })
        {
            var model = ModelOf(Defaults(), progress);

            var (geometry, layout) = model.Pack();

            layout[StageLayout.CapmPointsOffsetIndex].ShouldBe(StageLayout.CapmGeometryHeaderLength);
            StageLayout.CapmGeometryHeaderLength.ShouldBe(16);
            layout[StageLayout.CapmDecompositionOffsetIndex].ShouldBe(16 + (2 * progress));
            layout[StageLayout.CapmSmlOffsetIndex].ShouldBe(16 + (2 * progress) + 4);
            geometry.Length.ShouldBe(16 + (2 * progress) + 4 + (6 * 3));
            (layout[StageLayout.CapmPointCountIndex], layout[StageLayout.CapmPeriodsIndex]).ShouldBe((progress, 120));
            (layout[StageLayout.ProgressIndex], layout[StageLayout.PrefixIndex]).ShouldBe((progress, progress));
            layout[StageLayout.CapmSmallPlotHeightIndex].ShouldBe(400);
        }
    }

    // ---------------------------------------------------------------------------- decomposition

    [Fact]
    public void Decomposition_PacksTheoryAndSampleParts()
    {
        var parameters = Defaults();
        var theory = Lab09Theory.For(parameters);
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(60);

        var model = Lab09ChartModel.From(snapshot, parameters, computation);

        (model.TheorySystematic, model.TheoryIdiosyncratic).ShouldBe((theory.SystematicVariance, theory.IdiosyncraticVariance));
        (model.SampleSystematic, model.SampleIdiosyncratic).ShouldBe((snapshot.SystematicVariance.Value, snapshot.IdiosyncraticVariance.Value));
        model.HasSampleBar.ShouldBeTrue();
        model.DecompositionCaption(En.Lab09).ShouldBeNull();
        var (geometry, layout) = model.Pack();
        var at = layout[StageLayout.CapmDecompositionOffsetIndex];
        geometry.Slice(at, 4).ToArray().ShouldBe([
            theory.SystematicVariance, theory.IdiosyncraticVariance,
            snapshot.SystematicVariance.Value, snapshot.IdiosyncraticVariance.Value]);

        // Below 2 months the sample parts are undefined: NaN, no sample bar, the caption.
        var one = Lab09ChartModel.From(computation.Run.Snapshot(1), parameters, computation);
        double.IsNaN(one.SampleSystematic).ShouldBeTrue();
        double.IsNaN(one.SampleIdiosyncratic).ShouldBeTrue();
        one.HasSampleBar.ShouldBeFalse();
        one.DecompositionCaption(En.Lab09).ShouldBe(En.Lab09.SampleBarUndefined);
        one.TheorySystematic.ShouldBe(theory.SystematicVariance);
    }

    [Fact]
    public void Decomposition_YMaxIsElevenTenthsOfLargerTotal()
    {
        var parameters = Defaults();
        var theory = Lab09Theory.For(parameters);
        var computation = Filled(parameters);

        foreach (var progress in new[] { 3, 12, 120 })
        {
            var snapshot = computation.Run.Snapshot(progress);
            var model = Lab09ChartModel.From(snapshot, parameters, computation);
            var sample = snapshot.SystematicVariance.Value + snapshot.IdiosyncraticVariance.Value;

            model.DecompositionYMax.ShouldBe(1.1 * Math.Max(theory.TotalVariance, sample), Tolerance);
            model.Pack().Geometry[StageLayout.CapmDecompositionYMaxIndex].ShouldBe(model.DecompositionYMax);
        }

        Lab09ChartModel.NotComputed(parameters, 5).DecompositionYMax.ShouldBe(1.1 * theory.TotalVariance, Tolerance);
    }

    [Fact]
    public void Decomposition_ZeroTotals_YMaxFallsBack()
    {
        var parameters = Defaults() with { Beta = 0, IdiosyncraticVolatility = 0, MarketVolatility = 0.03 };
        var computation = Filled(parameters);

        var none = Lab09ChartModel.NotComputed(parameters, 5);
        var one = Lab09ChartModel.From(computation.Run.Snapshot(1), parameters, computation);

        none.DecompositionYMax.ShouldBe(1.1 * 0.03 * 0.03, Tolerance);
        one.DecompositionYMax.ShouldBe(1.1 * 0.03 * 0.03, Tolerance);
        (none.TheorySystematic, none.TheoryIdiosyncratic).ShouldBe((0, 0));
    }

    // -------------------------------------------------------------------------------------- SML

    [Fact]
    public void Sml_PacksFiveAssetsAndTheStudiedAsset()
    {
        var parameters = Defaults() with { Beta = 0.7 };
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(120);

        var model = Lab09ChartModel.From(snapshot, parameters, computation);

        model.HasSmlEstimates.ShouldBeTrue();
        var (geometry, layout) = model.Pack();
        var at = layout[StageLayout.CapmSmlOffsetIndex];
        for (var i = 0; i < 5; i++)
        {
            geometry.Slice(at + (3 * i), 3).ToArray().ShouldBe([Lab09.SmlBetas[i], snapshot.SmlBeta[i].Value, snapshot.SmlMean[i].Value]);
            (model.SmlTrueBeta(i), model.SmlEstimatedBeta(i), model.SmlMeanExcess(i))
                .ShouldBe((Lab09.SmlBetas[i], snapshot.SmlBeta[i].Value, snapshot.SmlMean[i].Value));
        }

        geometry.Slice(at + 15, 3).ToArray().ShouldBe([0.7, snapshot.Beta.Value, snapshot.AssetMean.Value]);
        geometry[StageLayout.CapmSmlSlopeIndex].ShouldBe(parameters.MarketMean);

        // Below 2 months the estimated betas are undefined: NaN and no flag; the means are defined.
        var one = Lab09ChartModel.From(computation.Run.Snapshot(1), parameters, computation);
        one.HasSmlEstimates.ShouldBeFalse();
        double.IsNaN(one.SmlEstimatedBeta(0)).ShouldBeTrue();
        one.SmlMeanExcess(0).ShouldBe(computation.Run.Snapshot(1).SmlMean[0].Value);
        one.SmlPoint(0).ShouldBeNull();
    }

    [Fact]
    public void Sml_RangesFromModelValuesContainEveryTruePoint()
    {
        var cases = new[]
        {
            Defaults(),
            Defaults() with { Beta = -1, MarketMean = -0.02 },
            Defaults() with { Beta = 3, MarketMean = 0.03, RiskFree = 0.01 },
            Defaults() with { Periods = 3, IdiosyncraticVolatility = 0.1 },
            Defaults() with { Periods = 2_000, IdiosyncraticVolatility = 0, MarketVolatility = 0.01 },
        };

        foreach (var parameters in cases)
        {
            var axes = Lab09ChartModel.AxesFor(parameters);
            foreach (var beta in Lab09.SmlBetas.Append(parameters.Beta))
            {
                foreach (var shift in new[] { 0, parameters.RiskFree })
                {
                    beta.ShouldBeInRange(axes.SmlXMin, axes.SmlXMax);
                    ((beta * parameters.MarketMean) + shift).ShouldBeInRange(axes.SmlYMin, axes.SmlYMax);
                }
            }

            Lab09ChartModel.AxesFor(parameters with { ShowRaw = true }).ShouldBe(axes);
        }
    }

    [Fact]
    public void Sml_RangesAreTheTrueBetasAndMeansWidenedByQStandardErrors()
    {
        var parameters = Defaults();
        var (mx, sx, se, n, rf) = (0.006, 0.045, 0.05, 120, 0.0025);
        double[] betas = [0.5, 0.8, 1.0, 1.5, 2.0, 1.2];
        var betaError = se / (sx * Math.Sqrt(n - 1));
        double MeanError(double beta) => Math.Sqrt((beta * beta * sx * sx) + (se * se)) / Math.Sqrt(n);

        var axes = Lab09ChartModel.AxesFor(parameters);

        axes.SmlXMin.ShouldBe(0.5 - (Q * betaError), Tolerance);
        axes.SmlXMax.ShouldBe(2.0 + (Q * betaError), Tolerance);
        var yMin = betas.Min(beta => (beta * mx) - (Q * MeanError(beta)));
        var yMax = betas.Max(beta => (beta * mx) + (Q * MeanError(beta))) + rf;

        // At the defaults the q-SE ends already hold the line at both x ends: no widening.
        (axes.SmlXMin * mx).ShouldBeGreaterThan(yMin);
        ((axes.SmlXMax * mx) + rf).ShouldBeLessThan(yMax);
        axes.SmlYMin.ShouldBe(yMin, Tolerance);
        axes.SmlYMax.ShouldBe(yMax, Tolerance);

        // The ranges need not contain beta 0.
        (axes.SmlXMin > 0).ShouldBeTrue();
    }

    [Fact]
    public void Sml_YRange_HoldsTheLineAtBothEnds()
    {
        var parameters = Defaults() with { MarketMean = 0.03, MarketVolatility = 0.01, Periods = 2_000 };
        var (mx, rf) = (0.03, parameters.RiskFree);

        var axes = Lab09ChartModel.AxesFor(parameters);

        // The line at the right end lies above every asset's q-SE end, so the range is widened to it.
        var unwidened = Lab09.SmlBetas.Append(parameters.Beta)
            .Max(beta => (beta * mx) + (Q * Math.Sqrt((beta * beta * 0.0001) + 0.0025) / Math.Sqrt(2_000))) + rf;
        ((axes.SmlXMax * mx) + rf).ShouldBeGreaterThan(unwidened);
        axes.SmlYMax.ShouldBe((axes.SmlXMax * mx) + rf, Tolerance);
        foreach (var x in new[] { axes.SmlXMin, axes.SmlXMax })
        {
            (x * mx).ShouldBeInRange(axes.SmlYMin, axes.SmlYMax);
            ((x * mx) + rf).ShouldBeInRange(axes.SmlYMin, axes.SmlYMax);
        }
    }

    [Fact]
    public void Sml_Raw_ShiftIsRiskFreeOtherwiseZero()
    {
        var parameters = Defaults() with { RiskFree = 0.006 };

        var (offGeometry, _) = ModelOf(parameters, 120).Pack();
        var off = offGeometry.ToArray();
        var on = ModelOf(parameters with { ShowRaw = true }, 120);
        var (onGeometry, onLayout) = on.Pack();

        off[StageLayout.CapmSmlShiftIndex].ShouldBe(0);
        onGeometry[StageLayout.CapmSmlShiftIndex].ShouldBe(0.006);
        (onLayout[StageLayout.CapmFlagsIndex] & StageLayout.CapmFlagRaw).ShouldBe(StageLayout.CapmFlagRaw);

        // [15] RiskFree is R_f in both raw states (spec Open questions 21): each scatter line spans
        // [XMin + SmlShift, XMax - RiskFree + SmlShift].
        StageLayout.CapmRiskFreeIndex.ShouldBe(15);
        off[StageLayout.CapmRiskFreeIndex].ShouldBe(0.006);
        onGeometry[StageLayout.CapmRiskFreeIndex].ShouldBe(0.006);
        Lab09ChartModel.NotComputed(parameters, 0).Pack().Geometry[StageLayout.CapmRiskFreeIndex].ShouldBe(0.006);

        // The SML line, its ticks and its points move by R_f; its axes do not.
        on.SmlLineAt(1.5).ShouldBe(0.006 + (1.5 * parameters.MarketMean), Tolerance);
        for (var i = 0; i < StageLayout.CapmSmlAssetCount; i++)
        {
            off[off.Length - 18 + (3 * i) + 2].ShouldBe(on.SmlMeanExcess(i));
        }

        for (var index = StageLayout.CapmSmlXMinIndex; index <= StageLayout.CapmSmlYMaxIndex; index++)
        {
            onGeometry[index].ShouldBe(off[index]);
        }
    }

    [Fact]
    public void Sml_PointsOutsideHeldAxes_AreCountedInTheCaption()
    {
        var parameters = Defaults();
        var held = Lab09ChartModel.AxesFor(parameters) with { SmlXMin = 0.9, SmlXMax = 1.6 };

        var model = ModelOf(parameters, 120, held);

        var expected = Enumerable.Range(0, 6).Count(i =>
            !(model.SmlEstimatedBeta(i) >= 0.9 && model.SmlEstimatedBeta(i) <= 1.6
                && model.SmlMeanExcess(i) >= held.SmlYMin && model.SmlMeanExcess(i) <= held.SmlYMax));
        expected.ShouldBeInRange(1, 5);
        model.SmlOutside.ShouldBe(expected);
        Enumerable.Range(0, 6).Count(i => model.SmlPoint(i) is null).ShouldBe(expected);
        model.SmlCaption(En.Lab09).ShouldBe(En.Lab09.SmlOutside(expected));
        model.Pack().Layout[StageLayout.CapmSmlOutsideIndex].ShouldBe(expected);
        ModelOf(parameters, 120).SmlCaption(En.Lab09).ShouldBeNull();
    }

    // ----------------------------------------------------------------------------------- NoData

    [Fact]
    public void NotComputed_HasNoPointsOrSampleBars()
    {
        var parameters = Defaults() with { ShowRaw = true };

        var model = Lab09ChartModel.NotComputed(parameters, 7);

        model.NoData.ShouldBeTrue();
        model.HasCaption.ShouldBeTrue();
        (model.Progress, model.Prefix, model.PointCount, model.PointsOutside, model.SmlOutside).ShouldBe((7, 7, 0, 0, 0));
        model.HasOlsLine.ShouldBeFalse();
        model.HasSampleBar.ShouldBeFalse();
        double.IsNaN(model.SampleSystematic).ShouldBeTrue();
        model.DecompositionCaption(En.Lab09).ShouldBeNull();
        model.HasSmlEstimates.ShouldBeFalse();
        Enumerable.Range(0, 6).ShouldAllBe(i => model.SmlPoint(i) == null);
        model.SmlTrueBeta(5).ShouldBe(parameters.Beta);
        var (geometry, layout) = model.Pack();
        layout[StageLayout.CapmFlagsIndex].ShouldBe(
            StageLayout.CapmFlagNoData | StageLayout.CapmFlagRaw | StageLayout.CapmFlagHasCaption);
        geometry.Length.ShouldBe(16 + 4 + 18);
        var unpacked = Lab09ChartModel.Unpack(geometry, layout);
        unpacked.NoData.ShouldBeTrue();
        unpacked.TheorySystematic.ShouldBe(model.TheorySystematic);
        Lab09ChartModel.NotComputed(parameters, 7, caption: false).HasCaption.ShouldBeFalse();
        Should.Throw<ArgumentOutOfRangeException>(() => Lab09ChartModel.NotComputed(parameters, 121));
    }

    [Fact]
    public void Pack_RoundTripsThroughLayoutV10KindCapm()
    {
        var parameters = Defaults() with { Alpha = 0.003 };
        var computation = Filled(parameters, ready: 40);
        var raw = parameters with { ShowRaw = true };
        var models = new[]
        {
            Lab09ChartModel.From(computation.Run.Snapshot(40), parameters, computation),
            Lab09ChartModel.Reusable().Update(computation.Run.Provisional(90), parameters, computation,
                Lab09ChartModel.AxesFor(parameters) with { XMin = -0.03, XMax = 0.03 }),
            Lab09ChartModel.From(computation.Run.Snapshot(0), parameters, computation),
            Lab09ChartModel.From(computation.Run.Snapshot(1), parameters, computation),
            ModelOf(raw, 120),
            ModelOf(parameters, 120, compact: true),
            Lab09ChartModel.NotComputed(raw, 9),
            Lab09ChartModel.NotComputed(parameters, 0, caption: false),
        };

        foreach (var model in models)
        {
            var (geometry, layout) = model.Pack();
            layout[StageLayout.VersionIndex].ShouldBe(18);
            layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindCapm);

            ShouldBeTheChartOf(Lab09ChartModel.Unpack(geometry, layout), model);
            ShouldBeTheChartOf(model.Copy(), model);
            var (again, againLayout) = Lab09ChartModel.Unpack(geometry, layout).Pack();
            again.SequenceEqual(geometry).ShouldBeTrue();
            againLayout.SequenceEqual(layout).ShouldBeTrue();
        }

        var (g, l) = models[0].Pack();
        var geometry0 = g.ToArray();
        var wrongVersion = l.ToArray();
        wrongVersion[StageLayout.VersionIndex] = 9;
        var wrongKind = l.ToArray();
        wrongKind[StageLayout.KindIndex] = StageLayout.KindBrownian;
        var layout0 = l.ToArray();
        Should.Throw<ArgumentException>(() => Lab09ChartModel.Unpack(geometry0, wrongVersion));
        Should.Throw<ArgumentException>(() => Lab09ChartModel.Unpack(geometry0, wrongKind));
        Should.Throw<ArgumentException>(() => Lab09ChartModel.Unpack(geometry0[..^1], layout0));
    }

    [Fact]
    public void Pack_FlagsCarryEveryBit()
    {
        (StageLayout.CapmFlagNoData, StageLayout.CapmFlagRaw, StageLayout.CapmFlagOlsLine, StageLayout.CapmFlagHasCaption, StageLayout.CapmFlagSmlEstimates)
            .ShouldBe((1, 2, 4, 8, 16));
        var parameters = Defaults();

        Flags(ModelOf(parameters, 1)).ShouldBe(0);
        Flags(ModelOf(parameters, 120)).ShouldBe(StageLayout.CapmFlagOlsLine | StageLayout.CapmFlagSmlEstimates);
        Flags(ModelOf(parameters with { ShowRaw = true }, 1)).ShouldBe(StageLayout.CapmFlagRaw);
        Flags(Lab09ChartModel.NotComputed(parameters, 5, caption: false)).ShouldBe(StageLayout.CapmFlagNoData);
        Flags(Lab09ChartModel.NotComputed(parameters, 5)).ShouldBe(StageLayout.CapmFlagNoData | StageLayout.CapmFlagHasCaption);
        Flags(Lab09ChartModel.NotComputed(parameters with { ShowRaw = true }, 5)).ShouldBe(
            StageLayout.CapmFlagNoData | StageLayout.CapmFlagRaw | StageLayout.CapmFlagHasCaption);
        Flags(ModelOf(parameters with { ShowRaw = true }, 120)).ShouldBe(
            StageLayout.CapmFlagRaw | StageLayout.CapmFlagOlsLine | StageLayout.CapmFlagSmlEstimates);

        var (geometry, layout) = ModelOf(parameters with { ShowRaw = true }, 120).Pack();
        var unpacked = Lab09ChartModel.Unpack(geometry, layout);
        (unpacked.NoData, unpacked.ShowRaw, unpacked.HasOlsLine, unpacked.HasCaption, unpacked.HasSmlEstimates)
            .ShouldBe((false, true, true, false, true));
    }

    [Fact]
    public void Compact_DrawsScatterAndLinesOnlyWithZeroSmallPlotHeight()
    {
        var parameters = Defaults();
        var full = ModelOf(parameters, 120);

        var model = ModelOf(parameters, 120, compact: true);

        model.IsCompact.ShouldBeTrue();
        model.PointCount.ShouldBe(full.PointCount);
        model.PointY(119).ShouldBe(full.PointY(119));
        (model.TrueIntercept, model.TrueSlope, model.OlsIntercept, model.OlsSlope)
            .ShouldBe((full.TrueIntercept, full.TrueSlope, full.OlsIntercept, full.OlsSlope));
        (model.ScatterCaption(En.Lab, En.Lab09), model.DecompositionCaption(En.Lab09), model.SmlCaption(En.Lab09)).ShouldBe((null, null, null));
        var (geometry, layout) = model.Pack();
        layout[StageLayout.CapmSmallPlotHeightIndex].ShouldBe(0);
        full.Pack().Layout[StageLayout.CapmSmallPlotHeightIndex].ShouldBe(400);
        Lab09ChartModel.Unpack(geometry, layout).IsCompact.ShouldBeTrue();
        Lab09ChartModel.NotComputed(parameters, 0, caption: false, compact: true).Pack().Layout[StageLayout.CapmSmallPlotHeightIndex].ShouldBe(0);
    }

    [Fact]
    public void Pack_ReusedBuffers_AllocateNothingPerFrame()
    {
        var parameters = Defaults() with { Periods = 600 };
        var computation = Filled(parameters);
        var axes = Lab09ChartModel.AxesFor(parameters);
        var snapshots = new[] { 10, 150, 300, 450, 600 }.Select(computation.Run.Snapshot).ToArray();
        var model = Lab09ChartModel.Reusable();
        var (firstGeometry, firstLayout) = model.Update(snapshots[^1], parameters, computation, axes).Pack();
        var firstLength = firstGeometry.Length;
        var allocated = Allocations.Minimum(() =>
        {
            var bytes = 0L;
            foreach (var snapshot in snapshots)
            {
                model.Update(snapshot, parameters, computation, axes);
                var before = GC.GetAllocatedBytesForCurrentThread();
                model.Pack();
                bytes += GC.GetAllocatedBytesForCurrentThread() - before;
            }

            return bytes;
        });

        allocated.ShouldBe(0L);
        var (geometry, layout) = model.Update(snapshots[^1], parameters, computation, axes).Pack();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(layout), ref MemoryMarshal.GetReference(firstLayout)).ShouldBeTrue();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(geometry), ref MemoryMarshal.GetReference(firstGeometry)).ShouldBeTrue();
        geometry.Length.ShouldBe(firstLength);
        var (expectedGeometry, expectedLayout) = Lab09ChartModel.From(snapshots[^1], parameters, computation).Pack();
        geometry.SequenceEqual(expectedGeometry).ShouldBeTrue();
        layout.SequenceEqual(expectedLayout).ShouldBeTrue();
        Should.Throw<InvalidOperationException>(() => Lab09ChartModel.From(snapshots[0], parameters, computation)
            .Update(snapshots[0], parameters, computation, axes));
    }

    private static void ShouldBeTheChartOf(Lab09ChartModel actual, Lab09ChartModel expected)
    {
        (actual.PointCount, actual.Periods, actual.Progress, actual.Prefix, actual.TagKind)
            .ShouldBe((expected.PointCount, expected.Periods, expected.Progress, expected.Prefix, expected.TagKind));
        (actual.HasCaption, actual.NoData, actual.ShowRaw, actual.HasOlsLine, actual.HasSmlEstimates, actual.IsCompact)
            .ShouldBe((expected.HasCaption, expected.NoData, expected.ShowRaw, expected.HasOlsLine, expected.HasSmlEstimates, expected.IsCompact));
        actual.Axes.ShouldBe(expected.Axes);
        (actual.PointsOutside, actual.SmlOutside).ShouldBe((expected.PointsOutside, expected.SmlOutside));
        new[] { actual.TrueIntercept, actual.TrueSlope, actual.OlsIntercept, actual.OlsSlope, actual.DecompositionYMax, actual.SmlSlope, actual.SmlShift, actual.RiskFree }
            .ShouldBe([expected.TrueIntercept, expected.TrueSlope, expected.OlsIntercept, expected.OlsSlope, expected.DecompositionYMax, expected.SmlSlope, expected.SmlShift, expected.RiskFree]);
        (actual.ScatterCaption(En.Lab, En.Lab09), actual.DecompositionCaption(En.Lab09), actual.SmlCaption(En.Lab09))
            .ShouldBe((expected.ScatterCaption(En.Lab, En.Lab09), expected.DecompositionCaption(En.Lab09), expected.SmlCaption(En.Lab09)));
        for (var t = 0; t < expected.PointCount; t++)
        {
            (actual.PointX(t), actual.PointY(t)).ShouldBe((expected.PointX(t), expected.PointY(t)));
        }

        new[] { actual.TheorySystematic, actual.TheoryIdiosyncratic, actual.SampleSystematic, actual.SampleIdiosyncratic }
            .ShouldBe([expected.TheorySystematic, expected.TheoryIdiosyncratic, expected.SampleSystematic, expected.SampleIdiosyncratic]);
        for (var i = 0; i < Lab09ChartModel.SmlAssetCount; i++)
        {
            new[] { actual.SmlTrueBeta(i), actual.SmlEstimatedBeta(i), actual.SmlMeanExcess(i) }
                .ShouldBe([expected.SmlTrueBeta(i), expected.SmlEstimatedBeta(i), expected.SmlMeanExcess(i)]);
        }
    }

    // A Lab09Run behind the chart model's seam, counting the accessor reads and the highest period read.
    internal sealed class RunComputation(Lab09Run run) : ILab09Computation
    {
        public Lab09Run Run { get; } = run;

        public int Reads { get; set; }

        public int HighestPeriod { get; private set; } = -1;

        public int Ready => Run.Ready;

        public int Max => Run.Max;

        public void Retarget(Lab09Parameters parameters, Seed seed) => Run.Retarget(parameters, seed);

        public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

        public Lab09Snapshot Snapshot(int progress) => Run.Snapshot(progress);

        public Lab09Snapshot Provisional(int progress) => Run.Provisional(progress);

        public double MarketExcess(int period)
        {
            Count(period);
            return Run.MarketExcess(period);
        }

        public double AssetExcess(int period)
        {
            Count(period);
            return Run.AssetExcess(period);
        }

        private void Count(int period)
        {
            Reads++;
            HighestPeriod = Math.Max(HighestPeriod, period);
        }
    }
}
