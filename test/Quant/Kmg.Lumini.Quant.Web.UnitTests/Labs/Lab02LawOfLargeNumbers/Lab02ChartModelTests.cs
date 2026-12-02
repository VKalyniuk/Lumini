using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB02's chart model (spec Q-011, Charts, Sampling, Axis ranges, Held view, Stage module): the
// shared k-grid, the paths, the line and the band, the Error chart and the layout v3 paths kind.
public class Lab02ChartModelTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly Seed OtherSeed = new(0x12345678u);

    internal static Lab02Parameters ParametersOf(params (string Id, double Value)[] values)
    {
        var parameterValues = Lab02.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameterValues = parameterValues.With(id, value);
        }

        return Lab02Parameters.From(parameterValues);
    }

    // A computation retargeted to parameters and filled to n (or to `ready`).
    internal static CountingComputation Filled(Lab02Parameters parameters, Seed? seed = null, int? ready = null)
    {
        var computation = new CountingComputation();
        computation.Retarget(parameters, seed ?? Seed.Default);
        computation.Fill(ready ?? parameters.Observations, int.MaxValue);
        computation.Reads.Clear();
        return computation;
    }

    internal static Lab02ChartModel ModelOf(Lab02Parameters parameters, int progress, Seed? seed = null)
    {
        var computation = Filled(parameters, seed);
        return Lab02ChartModel.From(computation.Snapshot(progress), parameters, computation);
    }

    private static (string, double) Dist(Lab02Distribution distribution) => (Lab02.DistributionId, (int)distribution);

    private static (string, double) Axis(Lab02XAxis axis) => (Lab02.XAxisId, (int)axis);

    private static (string, double) BandOff => (Lab02.BandId, 1);

    // ---------------------------------------------------------------------------------------- paths

    [Fact]
    public void Paths_OnePerSequence_EveryOneDrawn()
    {
        var parameters = ParametersOf((Lab02.SequencesId, 50));

        var model = ModelOf(parameters, 2_000);

        model.PathCount.ShouldBe(50);
        model.PointsPerPath.ShouldBeGreaterThan(0);
        for (var j = 0; j < 50; j++)
        {
            model.Path(j).Count.ShouldBe(model.PointsPerPath);
        }

        var (geometry, layout) = model.Pack();
        layout[Lab02ChartModel.PathCountIndex].ShouldBe(50);
        (layout[Lab02ChartModel.BandOffsetIndex] - layout[Lab02ChartModel.YOffsetIndex]).ShouldBe(50 * model.PointsPerPath);
        geometry.Length.ShouldBeGreaterThan(50 * model.PointsPerPath);
    }

    [Fact]
    public void Paths_HighlightIsSequenceOne()
    {
        var parameters = ParametersOf((Lab02.SequencesId, 4));
        var computation = Filled(parameters);

        var model = Lab02ChartModel.From(computation.Snapshot(500), parameters, computation);

        model.HighlightIndex.ShouldBe(0);
        model.Pack().Layout[Lab02ChartModel.HighlightIndexIndex].ShouldBe(0);
        for (var i = 0; i < model.PointsPerPath; i++)
        {
            model.PathY(0, i).ShouldBe(computation.RunningMean(0, model.PathK(i)));
        }

        model.Legend(En.Lab02)[0].ShouldBe(new Lab02LegendEntry(Lab02LegendRole.Highlight, "Sequence 1"));
    }

    [Fact]
    public void Paths_PointsAreExactRunningMeansAtTheirK()
    {
        var parameters = ParametersOf((Lab02.SequencesId, 3), Dist(Lab02Distribution.Poisson));
        var computation = Filled(parameters);
        var snapshot = computation.Snapshot(1_234);

        var model = Lab02ChartModel.From(snapshot, parameters, computation);

        for (var j = 0; j < 3; j++)
        {
            for (var i = 0; i < model.PointsPerPath; i++)
            {
                model.PathY(j, i).ShouldBe(computation.RunningMean(j, model.PathK(i)));
            }

            model.PathY(j, model.PointsPerPath - 1).ShouldBe(snapshot.Means[j].Value);
        }
    }

    [Fact]
    public void Paths_Provisional_StopAtPrefix()
    {
        var parameters = ParametersOf((Lab02.SequencesId, 2));
        var computation = Filled(parameters, ready: 300);
        var snapshot = computation.Provisional(1_500);

        var model = Lab02ChartModel.From(snapshot, parameters, computation);

        model.Progress.ShouldBe(1_500);
        model.Prefix.ShouldBe(300);
        model.IsProvisional.ShouldBeTrue();
        model.TagKind.ShouldBe(StageTagKind.Provisional);
        model.PathK(model.PointsPerPath - 1).ShouldBe(300);
        Enumerable.Range(0, model.PointsPerPath).ShouldAllBe(i => model.PathK(i) <= 300);
        computation.Reads.ShouldAllBe(read => read.K <= 300);
    }

    [Fact]
    public void Paths_OwnTheirPoints_UnchangedAfterRunRetargets()
    {
        var parameters = ParametersOf((Lab02.SequencesId, 3), Axis(Lab02XAxis.Linear));
        var computation = Filled(parameters);
        var snapshot = computation.Snapshot(1_000);
        var immutable = Lab02ChartModel.From(snapshot, parameters, computation);
        var reusable = Lab02ChartModel.Reusable().Update(snapshot, parameters, Seed.Default, computation);
        var before = Enumerable.Range(0, 3).Select(j => immutable.Path(j).ToArray()).ToArray();
        var errorsBefore = Enumerable.Range(0, 3).Select(j => immutable.ErrorPath(j).ToArray()).ToArray();
        var packedBefore = reusable.Pack().Geometry.ToArray();

        computation.Retarget(ParametersOf((Lab02.SequencesId, 3), Dist(Lab02Distribution.Exponential)), OtherSeed);
        computation.Fill(2_000, int.MaxValue);
        computation.Reads.Clear();

        for (var j = 0; j < 3; j++)
        {
            immutable.Path(j).ShouldBe(before[j]);
            immutable.ErrorPath(j).ShouldBe(errorsBefore[j]);
        }

        reusable.Pack(updating: true).Geometry.ToArray().ShouldBe(packedBefore);
        computation.Reads.ShouldBeEmpty();
    }

    // ----------------------------------------------------------------------------------------- grid

    [Fact]
    public void Grid_DependsOnXAxisAndObservationsOnly()
    {
        var grid = ModelOf(ParametersOf(), 100).Grid.ToArray();

        ModelOf(ParametersOf(), 2_000).Grid.ShouldBe(grid);
        ModelOf(ParametersOf((Lab02.SequencesId, 17)), 5).Grid.ShouldBe(grid);
        ModelOf(ParametersOf(Dist(Lab02Distribution.Cauchy)), 700, OtherSeed).Grid.ShouldBe(grid);
        ModelOf(ParametersOf(BandOff), 0).Grid.ShouldBe(grid);
        Lab02ChartModel.NotComputed(ParametersOf(), 3).Grid.ShouldBe(grid);
        grid.ShouldBe(Lab02ChartModel.GridFor(Lab02XAxis.Log, 2_000));

        ModelOf(ParametersOf(Axis(Lab02XAxis.Linear)), 100).Grid.ShouldNotBe(grid);
        ModelOf(ParametersOf((Lab02.ObservationsId, 5_000)), 100).Grid.ShouldNotBe(grid);
    }

    [Theory]
    [InlineData(Lab02XAxis.Log)]
    [InlineData(Lab02XAxis.Linear)]
    public void Grid_AtMostTwoPointsPerPlotColumn(Lab02XAxis axis)
    {
        foreach (var n in new[] { 1, 2, 10, 1_599, 1_600, 1_601, 2_000, 50_000, 100_000 })
        {
            var model = Lab02ChartModel.NotComputed(ParametersOf((Lab02.ObservationsId, n), Axis(axis)), 0);
            var grid = model.Grid;

            grid.Count.ShouldBeLessThanOrEqualTo(Lab02ChartModel.GridMaxPoints);
            grid.ShouldBe(grid.Distinct().Order());
            grid.GroupBy(k => Math.Min((int)Math.Floor(model.ViewX(k)), 799))
                .ShouldAllBe(column => column.Count() <= 2);
        }

        var full = ModelOf(ParametersOf((Lab02.ObservationsId, 100_000), (Lab02.SequencesId, 1), Axis(axis)), 99_999);
        full.PointsPerPath.ShouldBeLessThanOrEqualTo(Lab02ChartModel.GridMaxPoints + 1);
    }

    [Fact]
    public void Grid_Log_HasEveryIntegerKWhereColumnsAreWiderThanOneStep()
    {
        var model = Lab02ChartModel.NotComputed(ParametersOf((Lab02.ObservationsId, 100_000)), 0);
        var grid = model.Grid.ToHashSet();

        var dense = 0;
        for (var k = 1; k < 100_000 && model.ViewX(k + 1) - model.ViewX(k) >= 1; k++)
        {
            grid.ShouldContain(k);
            grid.ShouldContain(k + 1);
            dense = k;
        }

        dense.ShouldBeGreaterThan(50);
        Enumerable.Range(1, 100).ShouldAllBe(k => grid.Contains(k));
    }

    [Fact]
    public void Grid_AlwaysHasKOneAndAppendsProgress()
    {
        foreach (var axis in new[] { Lab02XAxis.Log, Lab02XAxis.Linear })
        {
            var parameters = ParametersOf((Lab02.ObservationsId, 5_000), Axis(axis));
            var grid = Lab02ChartModel.GridFor(axis, 5_000);
            var progress = Enumerable.Range(2, 4_998).First(k => k > 2_500 && !grid.Contains(k));

            var model = ModelOf(parameters, progress);

            grid[0].ShouldBe(1);
            grid[^1].ShouldBe(5_000);
            model.PathK(0).ShouldBe(1);
            model.PathK(model.PointsPerPath - 1).ShouldBe(progress);
            model.PointsPerPath.ShouldBe(grid.Count(k => k <= progress) + 1);
            ModelOf(parameters, 1).PointsPerPath.ShouldBe(1);
        }
    }

    [Fact]
    public void Update_ProgressBetweenGridPoints_ChangesOnlyTheProgressPoint()
    {
        var parameters = ParametersOf((Lab02.SequencesId, 3));
        var computation = Filled(parameters);
        var grid = Lab02ChartModel.GridFor(Lab02XAxis.Log, 2_000);
        var at = Enumerable.Range(0, grid.Length - 1).First(i => grid[i] > 1_000 && grid[i + 1] - grid[i] >= 3);
        var model = Lab02ChartModel.Reusable().Update(computation.Snapshot(grid[at] + 1), parameters, Seed.Default, computation);
        var before = Enumerable.Range(0, 3).Select(j => model.Path(j).ToArray()).ToArray();
        computation.Reads.Clear();

        model.Update(computation.Snapshot(grid[at] + 2), parameters, Seed.Default, computation);

        computation.Reads.Count.ShouldBe(3);
        computation.Reads.ShouldAllBe(read => read.K == grid[at] + 2);
        model.PointsPerPath.ShouldBe(before[0].Length);
        for (var j = 0; j < 3; j++)
        {
            var after = model.Path(j);
            after.Take(after.Count - 1).ShouldBe(before[j].Take(before[j].Length - 1));
            after[^1].ShouldBe(new ChartPoint(grid[at] + 2, computation.RunningMean(j, grid[at] + 2)));
        }
    }

    [Fact]
    public void Update_ProgressCrossesGridPoints_AppendsOnlyNewlyCoveredPoints()
    {
        foreach (var axis in new[] { Lab02XAxis.Log, Lab02XAxis.Linear })
        {
            var parameters = ParametersOf((Lab02.SequencesId, 2), Axis(axis));
            var computation = Filled(parameters);
            var grid = Lab02ChartModel.GridFor(axis, 2_000);
            var errorGrid = Lab02ChartModel.GridFor(Lab02XAxis.Log, 2_000);
            const int From = 801;
            const int To = 997;
            var model = Lab02ChartModel.Reusable().Update(computation.Snapshot(From), parameters, Seed.Default, computation);
            computation.Reads.Clear();

            model.Update(computation.Snapshot(To), parameters, Seed.Default, computation);

            var expected = grid.Where(k => k > From && k <= To).Append(To).Distinct().ToList();
            if (axis == Lab02XAxis.Linear)
            {
                expected.AddRange(errorGrid.Where(k => k > From && k <= To).Append(To).Distinct());
            }

            computation.Reads.Select(read => read.K).Order().ShouldBe(
                expected.SelectMany(k => new[] { k, k }).Order());
            ShouldBeTheChartOf(model, Lab02ChartModel.From(computation.Snapshot(To), parameters, computation));
        }
    }

    // ------------------------------------------------------------------------------ line and band

    [Fact]
    public void Band_IsLinePlusMinusHalfWidthAtEachK()
    {
        var parameters = ParametersOf(Dist(Lab02Distribution.Exponential), (Lab02.ExponentialRateId, 2));
        var computation = Filled(parameters);
        var snapshot = computation.Snapshot(2_000);

        var model = Lab02ChartModel.From(snapshot, parameters, computation);

        model.HasLine.ShouldBeTrue();
        model.HasBand.ShouldBeTrue();
        model.Mean.ShouldBe(0.5, 1e-15);
        var band = model.Band();
        band.Count.ShouldBe(model.Grid.Count);
        for (var i = 0; i < band.Count; i++)
        {
            var half = Lab02.BandZ * 0.5 / Math.Sqrt(model.Grid[i]);
            band[i].K.ShouldBe(model.Grid[i]);
            band[i].Lower.ShouldBe(0.5 - half, 1e-12);
            band[i].Upper.ShouldBe(0.5 + half, 1e-12);
        }

        model.BandHalfWidth(model.Grid.Count - 1).ShouldBe(snapshot.BandHalfWidth.Value, 1e-12);
    }

    [Fact]
    public void Band_Off_IsAbsent()
    {
        var model = ModelOf(ParametersOf(BandOff), 1_000);

        model.HasLine.ShouldBeTrue();
        model.HasBand.ShouldBeFalse();
        model.Band().ShouldBeEmpty();
        model.Legend(En.Lab02).ShouldNotContain(entry => entry.Role == Lab02LegendRole.Band);
        var (geometry, layout) = model.Pack();
        layout[Lab02ChartModel.HasBandIndex].ShouldBe(0);
        geometry.Length.ShouldBe(layout[Lab02ChartModel.BandOffsetIndex]);

        // A band change applies at once to a held model, without reading the run.
        var parameters = ParametersOf();
        var computation = Filled(parameters);
        var held = Lab02ChartModel.Reusable().Update(computation.Snapshot(1_000), parameters, Seed.Default, computation);
        computation.Reads.Clear();
        held.WithBand(false).HasBand.ShouldBeFalse();
        held.Band().ShouldBeEmpty();
        held.Pack().Layout[Lab02ChartModel.HasBandIndex].ShouldBe(0);
        held.WithBand(true).Band().Count.ShouldBe(held.Grid.Count);
        computation.Reads.ShouldBeEmpty();
    }

    // DEC-397: at σ = 0 turning the band on draws no band and lists none, at n = 1 and above.
    [Theory]
    [InlineData(1)]
    [InlineData(200)]
    public void WithBand_SigmaZero_HasNoBandAndNoLegendEntry(int observations)
    {
        var parameters = ParametersOf(
            Dist(Lab02Distribution.Binomial), (Lab02.TrialsId, 20), (Lab02.ProbabilityId, 1), (Lab02.ObservationsId, observations));
        var computation = Filled(parameters);
        var held = Lab02ChartModel.Reusable().Update(computation.Snapshot(observations), parameters, Seed.Default, computation);

        held.WithBand(true).HasBand.ShouldBeFalse();
        held.Band().ShouldBeEmpty();
        held.Legend(En.Lab02).ShouldNotContain(entry => entry.Role == Lab02LegendRole.Band);
        held.Pack().Layout[Lab02ChartModel.HasBandIndex].ShouldBe(0);
    }

    [Fact]
    public void Cauchy_HasNoLineAndNoBand()
    {
        var model = ModelOf(ParametersOf(Dist(Lab02Distribution.Cauchy)), 1_000);

        model.HasLine.ShouldBeFalse();
        model.HasBand.ShouldBeFalse();
        model.HasReference.ShouldBeFalse();
        double.IsNaN(model.Mean).ShouldBeTrue();
        double.IsNaN(model.Sigma).ShouldBeTrue();
        model.Band().ShouldBeEmpty();
        model.PointsPerPath.ShouldBeGreaterThan(0);
        model.Legend(En.Lab02).Select(entry => entry.Role).ShouldBe([Lab02LegendRole.Highlight, Lab02LegendRole.Others]);
        var layout = model.Pack().Layout;
        layout[Lab02ChartModel.HasLineIndex].ShouldBe(0);
        layout[Lab02ChartModel.HasBandIndex].ShouldBe(0);
    }

    // -------------------------------------------------------------------------------------- ranges

    [Fact]
    public void Cauchy_YRange_IsClippedNotFittedToExtremes()
    {
        var parameters = ParametersOf(
            Dist(Lab02Distribution.Cauchy), (Lab02.CauchyLocationId, 1), (Lab02.CauchyScaleId, 2), (Lab02.SequencesId, 50));

        foreach (var seed in new[] { Seed.Default, OtherSeed })
        {
            var model = ModelOf(parameters, 2_000, seed);

            model.YMin.ShouldBe(-19);
            model.YMax.ShouldBe(21);
        }

        var extremes = ModelOf(parameters, 2_000);
        var values = Enumerable.Range(0, 50).SelectMany(j => extremes.Path(j)).Select(point => point.Y).ToArray();
        (values.Min() < -19 || values.Max() > 21).ShouldBeTrue();
    }

    [Fact]
    public void YRange_IndependentOfProgress()
    {
        var parameters = ParametersOf(Dist(Lab02Distribution.Poisson));
        var computation = Filled(parameters);
        var reference = Lab02ChartModel.From(computation.Snapshot(0), parameters, computation);

        foreach (var progress in new[] { 1, 10, 333, 2_000 })
        {
            var model = Lab02ChartModel.From(computation.Snapshot(progress), parameters, computation);

            model.YMin.ShouldBe(reference.YMin);
            model.YMax.ShouldBe(reference.YMax);
            model.ErrorYMin.ShouldBe(reference.ErrorYMin);
            model.ErrorYMax.ShouldBe(reference.ErrorYMax);
            model.XMax.ShouldBe(reference.XMax);
        }

        Lab02ChartModel.NotComputed(parameters, 77).YMax.ShouldBe(reference.YMax);
    }

    [Fact]
    public void YRange_Exponential_StartsAtSupportZeroAndEndsAtBandTopRoundedOutward()
    {
        // Raw E[X] ∓ 1.1·1.96σ = -1.156 .. 3.156: the low end is clamped to the support bound 0
        // exactly; the high end, over a step of 1, is rounded outward to 1 decimal.
        var model = Lab02ChartModel.NotComputed(ParametersOf(Dist(Lab02Distribution.Exponential), (Lab02.ExponentialRateId, 1)), 0);

        model.YMin.ShouldBe(0);
        model.YMax.ShouldBe(3.2);
    }

    [Fact]
    public void YRange_Normal_IsBandWithHeadroomRoundedOutward()
    {
        var model = Lab02ChartModel.NotComputed(ParametersOf(Dist(Lab02Distribution.Normal), (Lab02.MuId, 0), (Lab02.SigmaId, 1)), 0);

        model.YMin.ShouldBe(-2.2);
        model.YMax.ShouldBe(2.2);

        // E[X] = 0.3: -1.856 .. 2.456 over a step of 1, each end outward to 1 decimal.
        var shifted = Lab02ChartModel.NotComputed(ParametersOf(Dist(Lab02Distribution.Normal), (Lab02.MuId, 0.3), (Lab02.SigmaId, 1)), 0);
        shifted.YMin.ShouldBe(-1.9);
        shifted.YMax.ShouldBe(2.5);

        // σ = 0.5: ±1.078 over a step of 0.5, rounded outward to 2 decimals.
        var narrow = Lab02ChartModel.NotComputed(ParametersOf(Dist(Lab02Distribution.Normal), (Lab02.MuId, 0), (Lab02.SigmaId, 0.5)), 0);
        narrow.YMin.ShouldBe(-1.08);
        narrow.YMax.ShouldBe(1.08);
    }

    [Fact]
    public void YRange_Uniform_IsTheSupport()
    {
        // The band at k = 1 (0.5 ∓ 0.566) already passes both bounds: both ends are the support.
        var model = Lab02ChartModel.NotComputed(ParametersOf(Dist(Lab02Distribution.Uniform), (Lab02.AId, 0), (Lab02.BId, 1)), 0);
        model.YMin.ShouldBe(0);
        model.YMax.ShouldBe(1);

        var shifted = Lab02ChartModel.NotComputed(ParametersOf(Dist(Lab02Distribution.Uniform), (Lab02.AId, -3), (Lab02.BId, 7)), 0);
        shifted.YMin.ShouldBe(-3);
        shifted.YMax.ShouldBe(7);
    }

    [Fact]
    public void YRange_Binomial_ClampedToTrials()
    {
        // E[X] = 18, σ = √1.8: the raw high 20.89 passes the trials and is the bound 20 exactly; the
        // low 15.107 is rounded outward over a step of 1 to 15.1.
        var high = Lab02ChartModel.NotComputed(ParametersOf(Dist(Lab02Distribution.Binomial), (Lab02.TrialsId, 20), (Lab02.ProbabilityId, 0.9)), 0);
        high.YMin.ShouldBe(15.1);
        high.YMax.ShouldBe(20);

        // E[X] = 10, σ = √5: neither end reaches a bound; 5.178 .. 14.822 over a step of 2.
        var middle = Lab02ChartModel.NotComputed(ParametersOf(Dist(Lab02Distribution.Binomial), (Lab02.TrialsId, 20), (Lab02.ProbabilityId, 0.5)), 0);
        middle.YMin.ShouldBe(5.1);
        middle.YMax.ShouldBe(14.9);
    }

    [Theory]
    [InlineData(Lab02Distribution.Normal, Lab02.SigmaId, 1)]
    [InlineData(Lab02Distribution.Normal, Lab02.SigmaId, 0.05)]
    [InlineData(Lab02Distribution.Normal, Lab02.SigmaId, 5)]
    [InlineData(Lab02Distribution.Uniform, Lab02.BId, 1)]
    [InlineData(Lab02Distribution.Uniform, Lab02.BId, 10)]
    [InlineData(Lab02Distribution.Exponential, Lab02.ExponentialRateId, 1)]
    [InlineData(Lab02Distribution.Exponential, Lab02.ExponentialRateId, 0.1)]
    [InlineData(Lab02Distribution.Exponential, Lab02.ExponentialRateId, 5)]
    [InlineData(Lab02Distribution.Binomial, Lab02.ProbabilityId, 0.3)]
    [InlineData(Lab02Distribution.Binomial, Lab02.ProbabilityId, 0.5)]
    [InlineData(Lab02Distribution.Binomial, Lab02.ProbabilityId, 0.02)]
    [InlineData(Lab02Distribution.Binomial, Lab02.ProbabilityId, 0.97)]
    [InlineData(Lab02Distribution.Poisson, Lab02.PoissonRateId, 4)]
    [InlineData(Lab02Distribution.Poisson, Lab02.PoissonRateId, 1.5)]
    [InlineData(Lab02Distribution.Poisson, Lab02.PoissonRateId, 0.1)]
    [InlineData(Lab02Distribution.Poisson, Lab02.PoissonRateId, 50)]
    public void YRange_EveryCatalogueDistribution_BandAtKOneCoversAtLeast80Percent(
        Lab02Distribution distribution, string parameter, double value)
    {
        var model = Lab02ChartModel.NotComputed(ParametersOf(Dist(distribution), (parameter, value)), 0);

        var half = Lab02.BandZ * model.Sigma;
        var lower = Math.Max(model.Mean - half, model.YMin);
        var upper = Math.Min(model.Mean + half, model.YMax);
        ((upper - lower) / (model.YMax - model.YMin)).ShouldBeGreaterThanOrEqualTo(0.8);
    }

    [Theory]
    [InlineData(Lab02Distribution.Normal)]
    [InlineData(Lab02Distribution.Uniform)]
    [InlineData(Lab02Distribution.Exponential)]
    [InlineData(Lab02Distribution.Binomial)]
    [InlineData(Lab02Distribution.Poisson)]
    public void YRange_BandOff_SameAsBandOn(Lab02Distribution distribution)
    {
        var on = Lab02ChartModel.NotComputed(ParametersOf(Dist(distribution)), 0);
        var off = Lab02ChartModel.NotComputed(ParametersOf(Dist(distribution), BandOff), 0);

        on.HasBand.ShouldBeTrue();
        off.HasBand.ShouldBeFalse();
        (off.YMin, off.YMax).ShouldBe((on.YMin, on.YMax));
        (off.ErrorYMin, off.ErrorYMax).ShouldBe((on.ErrorYMin, on.ErrorYMax));
    }

    [Fact]
    public void YRange_ZeroSigma_HasNonZeroSpan()
    {
        var model = ModelOf(ParametersOf(Dist(Lab02Distribution.Binomial), (Lab02.TrialsId, 20), (Lab02.ProbabilityId, 1)), 100);

        model.Sigma.ShouldBe(0);
        model.YMax.ShouldBeGreaterThan(model.YMin);
        model.YMin.ShouldBeLessThanOrEqualTo(20);
        model.YMax.ShouldBeGreaterThanOrEqualTo(20);
        double.IsFinite(model.ViewY(20)).ShouldBeTrue();
    }

    [Fact]
    public void MappedCoordinates_AreClamped()
    {
        var model = ModelOf(ParametersOf(Dist(Lab02Distribution.Cauchy)), 100);
        var normal = ModelOf(ParametersOf(), 100);
        var bound = Lab02ChartModel.MaxOverflow;

        model.ViewY(1e300).ShouldBe(-bound);
        model.ViewY(-1e300).ShouldBe(Lab02ChartModel.ViewBoxHeight + bound);
        model.ViewX(0).ShouldBe(-bound);
        ModelOf(ParametersOf(Axis(Lab02XAxis.Linear)), 100).ViewX(1e300).ShouldBe(Lab02ChartModel.ViewBoxWidth + bound);
        normal.ErrorViewY(0).ShouldBe(Lab02ChartModel.ErrorViewBoxHeight + bound);
        normal.ErrorViewY(double.PositiveInfinity).ShouldBe(-bound);
        normal.ErrorViewX(0).ShouldBe(-bound);
        for (var j = 0; j < model.PathCount; j++)
        {
            model.Path(j).ShouldAllBe(point => Math.Abs(model.ViewY(point.Y)) <= Lab02ChartModel.ViewBoxHeight + bound);
        }
    }

    // DEC-397: at σ = 0 the zero-width band is not drawn or listed in the legend, at any n; the
    // band setting stays on.
    [Fact]
    public void DegenerateSource_HasNoBand_RunningMeansOnTheLine()
    {
        var model = ModelOf(ParametersOf(Dist(Lab02Distribution.Binomial), (Lab02.TrialsId, 20), (Lab02.ProbabilityId, 1)), 2_000);

        model.HasBand.ShouldBeFalse();
        model.Band().ShouldBeEmpty();
        model.Legend(En.Lab02).ShouldNotContain(entry => entry.Role == Lab02LegendRole.Band);
        model.Pack().Layout[Lab02ChartModel.HasBandIndex].ShouldBe(0);
        model.Mean.ShouldBe(20);
        for (var j = 0; j < model.PathCount; j++)
        {
            model.Path(j).ShouldAllBe(point => point.Y == 20);
        }
    }

    [Fact]
    public void XAxis_Log_TicksAreDecades()
    {
        var model = Lab02ChartModel.NotComputed(ParametersOf((Lab02.ObservationsId, 100_000)), 0);

        model.XTicks().ShouldBe([1, 10, 100, 1_000, 10_000, 100_000]);
        model.ErrorXTicks().ShouldBe([1, 10, 100, 1_000, 10_000, 100_000]);
        (model.ViewX(100) - model.ViewX(10)).ShouldBe(model.ViewX(10) - model.ViewX(1), 1e-9);
        Lab02ChartModel.NotComputed(ParametersOf((Lab02.ObservationsId, 2_000)), 0).XTicks().ShouldBe([1, 10, 100, 1_000]);
    }

    [Fact]
    public void XAxis_Log_ObservationsOne_HasNonEmptyDomain()
    {
        var model = ModelOf(ParametersOf((Lab02.ObservationsId, 1)), 1);

        model.XMin.ShouldBe(0);
        model.XMax.ShouldBe(2);
        model.ErrorXMax.ShouldBe(2);
        model.Grid.ShouldBe([1]);
        model.ViewX(1).ShouldBe(400);
        model.ViewX(2).ShouldBe(Lab02ChartModel.ViewBoxWidth);
        model.PointsPerPath.ShouldBe(1);
        model.XTicks().ShouldBe([0, 1, 2]);
    }

    // ---------------------------------------------------------------- one point and n = 1 (rules 7, 8)

    [Fact]
    public void Paths_OnePointDrawn_PointsPerPathIsOneAtAnyN()
    {
        foreach (var n in new[] { 1, 2, 2_000 })
        {
            foreach (var axis in new[] { Lab02XAxis.Log, Lab02XAxis.Linear })
            {
                var model = ModelOf(ParametersOf((Lab02.ObservationsId, n), Axis(axis)), 1);

                model.PointsPerPath.ShouldBe(1);
                model.PathK(0).ShouldBe(1);
                model.Pack().Layout[Lab02ChartModel.PointsPerPathIndex].ShouldBe(1);
            }
        }
    }

    [Fact]
    public void ObservationsOne_XAxisIsLinearZeroToTwo_WhateverTheSetting()
    {
        foreach (var axis in new[] { Lab02XAxis.Log, Lab02XAxis.Linear })
        {
            var parameters = ParametersOf((Lab02.ObservationsId, 1), Axis(axis));

            foreach (var model in new[] { ModelOf(parameters, 1), Lab02ChartModel.NotComputed(parameters, 0, caption: false) })
            {
                parameters.XAxis.ShouldBe(axis);
                model.XAxis.ShouldBe(Lab02XAxis.Linear);
                model.XMin.ShouldBe(0);
                model.XMax.ShouldBe(2);
                model.ErrorXMin.ShouldBe(1);
                model.ErrorXMax.ShouldBe(2);
                model.Grid.ShouldBe([1]);
                model.XTicks().ShouldBe([0, 1, 2]);
                model.ViewX(1).ShouldBe(Lab02ChartModel.ViewBoxWidth / 2);
                model.Pack().Layout[Lab02ChartModel.XAxisIndex].ShouldBe((int)Lab02XAxis.Linear);
            }
        }

        // From n = 2 the setting applies again.
        ModelOf(ParametersOf((Lab02.ObservationsId, 2), Axis(Lab02XAxis.Log)), 1).XAxis.ShouldBe(Lab02XAxis.Log);
    }

    [Fact]
    public void ObservationsOne_ErrorChartHasNoPointsNoReference_AndTooFewMessage()
    {
        foreach (var progress in new[] { 0, 1 })
        {
            var model = ModelOf(ParametersOf((Lab02.ObservationsId, 1)), progress);

            model.HasLine.ShouldBeTrue();
            model.HasTooFewObservations.ShouldBeTrue();
            model.ErrorPointsPerPath.ShouldBe(0);
            model.ErrorPath(0).ShouldBeEmpty();
            model.HasReference.ShouldBeFalse();
            model.Legend(En.Lab02).ShouldNotContain(entry => entry.Role == Lab02LegendRole.Reference);
            model.ErrorMessage.ShouldBe(Lab02ErrorMessage.None);
            model.ErrorMessageText(En.Lab, En.Lab02).ShouldBe(En.Lab02.TooFewObservations);
            model.ErrorMessageText(En.Lab, En.Lab02).ShouldBe("Needs at least 2 observations to show a trend.");
        }

        var two = ModelOf(ParametersOf((Lab02.ObservationsId, 2)), 2);
        two.HasTooFewObservations.ShouldBeFalse();
        two.HasReference.ShouldBeTrue();
        two.ErrorMessageText(En.Lab, En.Lab02).ShouldBeNull();
    }

    [Fact]
    public void ObservationsOne_Cauchy_KeepsUndefinedMessage()
    {
        var model = ModelOf(ParametersOf(Dist(Lab02Distribution.Cauchy), (Lab02.ObservationsId, 1)), 1);

        model.HasTooFewObservations.ShouldBeFalse();
        model.ErrorPointsPerPath.ShouldBe(0);
        model.HasReference.ShouldBeFalse();
        model.ErrorMessage.ShouldBe(Lab02ErrorMessage.Undefined);
        model.ErrorMessageText(En.Lab, En.Lab02).ShouldBe(En.Lab.ForUndefined(new NoFiniteMean()));
    }

    [Fact]
    public void Pack_ObservationsOne_LayoutValuesInsideTheTable()
    {
        foreach (var axis in new[] { Lab02XAxis.Log, Lab02XAxis.Linear })
        {
            foreach (var parameters in new[]
            {
                ParametersOf((Lab02.ObservationsId, 1), Axis(axis)),
                ParametersOf((Lab02.ObservationsId, 1), Axis(axis), BandOff),
                ParametersOf((Lab02.ObservationsId, 1), Axis(axis), Dist(Lab02Distribution.Cauchy)),
            })
            {
                var model = ModelOf(parameters, 1);

                var (geometry, layout) = model.Pack();

                layout.Length.ShouldBe(StageLayout.LayoutLength);
                layout[Lab02ChartModel.XAxisIndex].ShouldBe(1);
                layout[Lab02ChartModel.ObservationsIndex].ShouldBe(1);
                layout[Lab02ChartModel.ErrorPointsPerPathIndex].ShouldBe(0);
                layout[Lab02ChartModel.ErrorMessageIndex].ShouldBeOneOf(
                    (int)Lab02ErrorMessage.None, (int)Lab02ErrorMessage.Undefined);
                layout[Lab02ChartModel.ErrorMessageIndex].ShouldBe(
                    parameters.Distribution == Lab02Distribution.Cauchy ? (int)Lab02ErrorMessage.Undefined : (int)Lab02ErrorMessage.None);
                layout[Lab02ChartModel.GridCountIndex].ShouldBe(1);
                layout[Lab02ChartModel.ErrorGridCountIndex].ShouldBe(1);
                layout[23].ShouldBe(0);
                geometry[0].ShouldBe(0);
                geometry[1].ShouldBe(2);
                geometry[4].ShouldBe(1);
                geometry[5].ShouldBe(2);

                ShouldBeTheChartOf(Lab02ChartModel.Unpack(geometry, layout), model);
            }
        }
    }

    // --------------------------------------------------------------------------------- end labels

    [Fact]
    public void XLabelTicks_LogAxisAtNonDecadeN_EndsWithN()
    {
        var model = Lab02ChartModel.NotComputed(ParametersOf((Lab02.ObservationsId, 2_000)), 0);

        model.XLabelTicks().ShouldBe([1, 10, 100, 1_000, 2_000]);
        model.ErrorXLabelTicks().ShouldBe([1, 10, 100, 1_000, 2_000]);
        Lab02ChartModel.NotComputed(ParametersOf((Lab02.ObservationsId, 100_000)), 0)
            .XLabelTicks().ShouldBe([1, 10, 100, 1_000, 10_000, 100_000]);
    }

    [Fact]
    public void XLabelTicks_LinearAxis_StartsWithOne()
    {
        var model = Lab02ChartModel.NotComputed(ParametersOf((Lab02.ObservationsId, 2_000), Axis(Lab02XAxis.Linear)), 0);

        model.XTicks().ShouldBe([500, 1_000, 1_500, 2_000]);
        model.XLabelTicks().ShouldBe([1, 500, 1_000, 1_500, 2_000]);
    }

    [Fact]
    public void YLabelTicks_Normal_HasBothEnds()
    {
        // E[X] = 0.3: the axis -1.9 .. 2.5 has its nearest grid ticks -1 and 2 more than 5 % away.
        var shifted = Lab02ChartModel.NotComputed(ParametersOf(Dist(Lab02Distribution.Normal), (Lab02.MuId, 0.3)), 0);
        shifted.YLabelTicks().ShouldBe([-1.9, -1, 0, 1, 2, 2.5]);

        // Standard normal: -2.2 .. 2.2 with the grid ticks ±2 within 5 % of the ends (DS-20).
        var standard = Lab02ChartModel.NotComputed(ParametersOf(Dist(Lab02Distribution.Normal)), 0);
        var labels = standard.YLabelTicks();
        var near = 0.05 * (standard.YMax - standard.YMin);
        (labels[0] - standard.YMin).ShouldBeLessThanOrEqualTo(near);
        (standard.YMax - labels[^1]).ShouldBeLessThanOrEqualTo(near);
    }

    [Fact]
    public void ErrorYLabelTicks_Default_HasBothEnds()
    {
        var model = Lab02ChartModel.NotComputed(ParametersOf(), 0);

        var labels = model.ErrorYLabelTicks();
        labels.Count.ShouldBe(4);
        labels[0].ShouldBe(model.ErrorYMin);
        labels[1].ShouldBe(0.1);
        labels[2].ShouldBe(1);
        labels[3].ShouldBe(model.ErrorYMax);
        ChartTicks.EndLabel(labels[0], count: false).ShouldBe("0.0153");
        ChartTicks.EndLabel(labels[3], count: false).ShouldBe("1.46");
    }

    [Fact]
    public void GridTicks_NeverIncludeAddedEnds()
    {
        var models = new[]
        {
            Lab02ChartModel.NotComputed(ParametersOf(), 0),
            Lab02ChartModel.NotComputed(ParametersOf(Axis(Lab02XAxis.Linear)), 0),
            Lab02ChartModel.NotComputed(ParametersOf(Dist(Lab02Distribution.Normal), (Lab02.MuId, 0.3)), 0),
        };

        foreach (var model in models)
        {
            AssertGridIsLabelsWithoutAddedEnds(model.XTicks(), model.XLabelTicks());
            AssertGridIsLabelsWithoutAddedEnds(model.YTicks(), model.YLabelTicks());
            AssertGridIsLabelsWithoutAddedEnds(model.ErrorXTicks(), model.ErrorXLabelTicks());
            AssertGridIsLabelsWithoutAddedEnds(model.ErrorYTicks(), model.ErrorYLabelTicks());
        }

        var standard = models[0];
        standard.XTicks().ShouldNotContain(standard.XMax);
        standard.YTicks().ShouldNotContain(standard.YMax);
        standard.ErrorYTicks().ShouldNotContain(standard.ErrorYMin);
        standard.ErrorYTicks().ShouldNotContain(standard.ErrorYMax);
    }

    // The label list is the grid list with at most an added first and an added last value.
    private static void AssertGridIsLabelsWithoutAddedEnds(IReadOnlyList<double> grid, IReadOnlyList<double> labels)
    {
        var start = grid.Contains(labels[0]) ? 0 : 1;
        var end = grid.Contains(labels[^1]) ? labels.Count : labels.Count - 1;
        labels.Skip(start).Take(end - start).ShouldBe(grid);
    }

    // --------------------------------------------------------------------------------- Error chart

    [Fact]
    public void ErrorChart_GridIsLogForObservationsWhateverTheXAxis()
    {
        var log = ModelOf(ParametersOf((Lab02.ObservationsId, 10_000)), 5_000);
        var linear = ModelOf(ParametersOf((Lab02.ObservationsId, 10_000), Axis(Lab02XAxis.Linear)), 5_000);

        log.ErrorGrid.ShouldBe(log.Grid);
        linear.ErrorGrid.ShouldBe(Lab02ChartModel.GridFor(Lab02XAxis.Log, 10_000));
        linear.Grid.ShouldBe(Lab02ChartModel.GridFor(Lab02XAxis.Linear, 10_000));
        linear.ErrorK(linear.ErrorPointsPerPath - 1).ShouldBe(5_000);
    }

    [Fact]
    public void ErrorChart_XAxisToggle_LeavesErrorGeometryUnchanged()
    {
        var logParameters = ParametersOf((Lab02.SequencesId, 4));
        var linearParameters = ParametersOf((Lab02.SequencesId, 4), Axis(Lab02XAxis.Linear));
        var computation = Filled(logParameters);
        var snapshot = computation.Snapshot(1_500);

        var log = Lab02ChartModel.From(snapshot, logParameters, computation);
        var linear = Lab02ChartModel.From(snapshot, linearParameters, computation);

        linear.ErrorGrid.ShouldBe(log.ErrorGrid);
        linear.ErrorPointsPerPath.ShouldBe(log.ErrorPointsPerPath);
        linear.ErrorMessage.ShouldBe(log.ErrorMessage);
        linear.ErrorXMax.ShouldBe(log.ErrorXMax);
        linear.ErrorYMin.ShouldBe(log.ErrorYMin);
        linear.ErrorYMax.ShouldBe(log.ErrorYMax);
        for (var j = 0; j < 4; j++)
        {
            linear.ErrorPath(j).ShouldBe(log.ErrorPath(j));
        }
    }

    [Fact]
    public void ErrorChart_IsLogLogWithReferenceLine()
    {
        var model = ModelOf(ParametersOf(Dist(Lab02Distribution.Normal), (Lab02.SigmaId, 2)), 2_000);

        (model.ErrorViewX(100) - model.ErrorViewX(10)).ShouldBe(model.ErrorViewX(10) - model.ErrorViewX(1), 1e-9);
        (model.ErrorViewY(0.01) - model.ErrorViewY(0.1)).ShouldBe(model.ErrorViewY(0.1) - model.ErrorViewY(1), 1e-9);
        model.ErrorYTicks().ShouldAllBe(tick => Math.Abs(Math.Log10(tick) - Math.Round(Math.Log10(tick))) < 1e-12);
        model.HasReference.ShouldBeTrue();
        model.Reference(16).ShouldBe(0.5, 1e-15);
        model.Legend(En.Lab02).ShouldContain(new Lab02LegendEntry(Lab02LegendRole.Reference, En.Lab02.LegendReference));
        for (var j = 0; j < model.PathCount; j++)
        {
            for (var i = 0; i < model.ErrorPointsPerPath; i++)
            {
                model.ErrorValue(j, i).ShouldBe(Math.Abs(model.PathY(j, i) - model.Mean));
            }
        }
    }

    [Fact]
    public void ErrorChart_BandOff_KeepsReferenceLine()
    {
        var model = ModelOf(ParametersOf(Dist(Lab02Distribution.Normal), BandOff, (Lab02.MuId, 1), (Lab02.SigmaId, 3)), 500);

        model.HasBand.ShouldBeFalse();
        model.HasReference.ShouldBeTrue();
        model.Legend(En.Lab02).ShouldContain(entry => entry.Role == Lab02LegendRole.Reference);
        var geometry = model.Pack().Geometry;
        geometry[Lab02ChartModel.MeanGeometryIndex].ShouldBe(1);
        geometry[Lab02ChartModel.SigmaGeometryIndex].ShouldBe(3);
    }

    [Theory]
    [InlineData(47, 1)]
    [InlineData(100, 0.05)]
    [InlineData(2_000, 1)]
    [InlineData(2_000, 5)]
    [InlineData(100_000, 1)]
    [InlineData(100_000, 0.05)]
    public void ErrorYRange_ReferenceCoversAtLeast80Percent_ForNFrom47ToHundredThousand(int n, double sigma)
    {
        var model = Lab02ChartModel.NotComputed(
            ParametersOf(Dist(Lab02Distribution.Normal), (Lab02.SigmaId, sigma), (Lab02.ObservationsId, n)), 0);

        // The reference σ/√k runs from σ at k = 1 down to σ/√n, inside the axis.
        var top = Math.Log10(model.Reference(1));
        var bottom = Math.Log10(model.Reference(n));
        var low = Math.Log10(model.ErrorYMin);
        var high = Math.Log10(model.ErrorYMax);
        low.ShouldBeLessThan(bottom);
        high.ShouldBeGreaterThan(top);
        ((top - bottom) / (high - low)).ShouldBeGreaterThanOrEqualTo(0.8);
        (top - high).ShouldBe(low - bottom, 1e-12);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(10)]
    [InlineData(46)]
    public void ErrorYRange_NUpTo46_IsOneDecadeCentredOnReference(int n)
    {
        var model = Lab02ChartModel.NotComputed(
            ParametersOf(Dist(Lab02Distribution.Normal), (Lab02.SigmaId, 2), (Lab02.ObservationsId, n)), 0);

        var low = Math.Log10(model.ErrorYMin);
        var high = Math.Log10(model.ErrorYMax);
        (high - low).ShouldBe(1, 1e-12);
        ((low + high) / 2).ShouldBe((Math.Log10(model.Reference(1)) + Math.Log10(model.Reference(n))) / 2, 1e-12);
    }

    [Fact]
    public void ErrorYRange_ZeroSigma_KeepsFallback()
    {
        var zero = Lab02ChartModel.NotComputed(
            ParametersOf(Dist(Lab02Distribution.Binomial), (Lab02.TrialsId, 20), (Lab02.ProbabilityId, 1)), 0);
        var cauchy = Lab02ChartModel.NotComputed(ParametersOf(Dist(Lab02Distribution.Cauchy)), 0);

        zero.Sigma.ShouldBe(0);
        (zero.ErrorYMin, zero.ErrorYMax).ShouldBe((0.01, 1.0));
        (cauchy.ErrorYMin, cauchy.ErrorYMax).ShouldBe((0.01, 1.0));
    }

    [Fact]
    public void ErrorYRange_IndependentOfProgress()
    {
        var parameters = ParametersOf(Dist(Lab02Distribution.Normal), (Lab02.SigmaId, 2), (Lab02.ObservationsId, 500));
        var computation = Filled(parameters);
        var reference = Lab02ChartModel.NotComputed(parameters, 0);

        foreach (var progress in new[] { 0, 1, 10, 333, 500 })
        {
            var model = Lab02ChartModel.From(computation.Snapshot(progress), parameters, computation);

            model.ErrorYMin.ShouldBe(reference.ErrorYMin);
            model.ErrorYMax.ShouldBe(reference.ErrorYMax);
            model.ErrorYTicks().ShouldBe(reference.ErrorYTicks());
        }
    }

    [Fact]
    public void ErrorYTicks_ShortAxis_HasTwoAndFiveMultiples()
    {
        // σ = 1, n = 10: one decade from 10^-0.75 (0.178) to 10^0.25 (1.78), with only 1 inside.
        var model = Lab02ChartModel.NotComputed(
            ParametersOf(Dist(Lab02Distribution.Normal), (Lab02.SigmaId, 1), (Lab02.ObservationsId, 10)), 0);

        model.ErrorYTicks().ShouldBe([0.2, 0.5, 1]);
    }

    [Fact]
    public void ErrorChart_ZeroError_IsNotDrawn()
    {
        var model = ModelOf(
            ParametersOf(Dist(Lab02Distribution.Binomial), (Lab02.TrialsId, 20), (Lab02.ProbabilityId, 0.5), (Lab02.SequencesId, 50)),
            2_000);

        var gaps = Enumerable.Range(0, 50)
            .SelectMany(j => Enumerable.Range(0, model.ErrorPointsPerPath).Where(i => model.IsErrorGap(j, i)).Select(i => (j, i)))
            .ToList();

        gaps.ShouldNotBeEmpty();
        model.ErrorMessage.ShouldBe(Lab02ErrorMessage.None);
        var (path, point) = gaps[0];
        model.ErrorValue(path, point).ShouldBe(0);
        var segments = model.ErrorSegments(path);
        segments.SelectMany(segment => segment).ShouldAllBe(p => p.Y != 0);
        segments.Sum(segment => segment.Count).ShouldBe(
            Enumerable.Range(0, model.ErrorPointsPerPath).Count(i => !model.IsErrorGap(path, i)));
    }

    [Fact]
    public void ErrorChart_AllErrorsZero_ShowsNothingToShowMessage()
    {
        var model = ModelOf(ParametersOf(Dist(Lab02Distribution.Binomial), (Lab02.TrialsId, 20), (Lab02.ProbabilityId, 1)), 2_000);

        model.ErrorPointsPerPath.ShouldBeGreaterThan(0);
        model.ErrorMessage.ShouldBe(Lab02ErrorMessage.AllZero);
        model.ErrorMessageText(En.Lab, En.Lab02).ShouldBe("Every error is 0: nothing to show on a log scale.");
        model.ErrorSegments(0).ShouldBeEmpty();
    }

    [Fact]
    public void ErrorChart_ProgressZero_IsEmptyWithNoMessage()
    {
        foreach (var parameters in new[]
        {
            ParametersOf(),
            ParametersOf(Dist(Lab02Distribution.Binomial), (Lab02.ProbabilityId, 1), Axis(Lab02XAxis.Linear)),
        })
        {
            var model = ModelOf(parameters, 0);

            model.ErrorPointsPerPath.ShouldBe(0);
            model.ErrorMessage.ShouldBe(Lab02ErrorMessage.None);
            model.ErrorMessageText(En.Lab, En.Lab02).ShouldBeNull();
        }
    }

    [Fact]
    public void ErrorChart_Cauchy_IsEmptyWithUndefinedMessage()
    {
        foreach (var axis in new[] { Lab02XAxis.Log, Lab02XAxis.Linear })
        {
            var model = ModelOf(ParametersOf(Dist(Lab02Distribution.Cauchy), Axis(axis)), 1_000);

            model.ErrorPointsPerPath.ShouldBe(0);
            model.ErrorMessage.ShouldBe(Lab02ErrorMessage.Undefined);
            model.ErrorMessageText(En.Lab, En.Lab02).ShouldBe(En.Lab.ForUndefined(new NoFiniteMean()));
            model.ErrorMessageText(En.Lab, En.Lab02).ShouldBe("Undefined - LLN does not apply.");
        }
    }

    // -------------------------------------------------------------------------------------- legend

    [Fact]
    public void Legend_SequenceOneAndOtherSequences()
    {
        var model = ModelOf(ParametersOf((Lab02.SequencesId, 5)), 100);

        model.Legend(En.Lab02).ShouldBe(
        [
            new Lab02LegendEntry(Lab02LegendRole.Highlight, "Sequence 1"),
            new Lab02LegendEntry(Lab02LegendRole.Others, "Other sequences"),
            new Lab02LegendEntry(Lab02LegendRole.Mean, En.Lab02.LegendMean),
            new Lab02LegendEntry(Lab02LegendRole.Band, "≈ 95 % band (normal approximation)"),
            new Lab02LegendEntry(Lab02LegendRole.Reference, "Typical error σ/√k"),
        ]);
    }

    [Fact]
    public void Legend_OneSequence_HasNoOtherSequencesEntry()
    {
        var model = ModelOf(ParametersOf((Lab02.SequencesId, 1)), 100);

        model.Legend(En.Lab02).ShouldContain(entry => entry.Role == Lab02LegendRole.Highlight);
        model.Legend(En.Lab02).ShouldNotContain(entry => entry.Role == Lab02LegendRole.Others);
    }

    // ------------------------------------------------------------------------ empty and above level

    [Fact]
    public void ProgressZero_HasLineBandAndNoPaths()
    {
        var model = ModelOf(ParametersOf(), 0);

        model.PointsPerPath.ShouldBe(0);
        model.PathCount.ShouldBe(5);
        model.Path(0).ShouldBeEmpty();
        model.HasLine.ShouldBeTrue();
        model.HasBand.ShouldBeTrue();
        model.Band().Count.ShouldBe(model.Grid.Count);
        model.HasCaption.ShouldBeFalse();
        model.Pack().Layout[Lab02ChartModel.PointsPerPathIndex].ShouldBe(0);
    }

    [Fact]
    public void AboveLevel_Prerender_HasAxesLineBandCaptionAndNoPaths()
    {
        var parameters = ParametersOf((Lab02.ObservationsId, 100_000), (Lab02.SequencesId, 50));
        ((long)parameters.Observations * parameters.Sequences).ShouldBeGreaterThan(Lab02.WorkWarningLevel);

        var model = Lab02ChartModel.NotComputed(parameters, 100_000);

        model.HasCaption.ShouldBeTrue();
        model.Caption(En.Lab).ShouldBe(En.Lab.AboveLevelCaption);
        model.PointsPerPath.ShouldBe(0);
        model.ErrorPointsPerPath.ShouldBe(0);
        model.HasLine.ShouldBeTrue();
        model.HasBand.ShouldBeTrue();
        model.Band().Count.ShouldBe(model.Grid.Count);
        model.XTicks().ShouldNotBeEmpty();
        model.YTicks().ShouldNotBeEmpty();
        model.ErrorXTicks().ShouldNotBeEmpty();
        model.ErrorYTicks().ShouldNotBeEmpty();
        model.ErrorMessage.ShouldBe(Lab02ErrorMessage.None);
        model.TagKind.ShouldBe(StageTagKind.None);
        model.Pack().Layout[Lab02ChartModel.HasCaptionIndex].ShouldBe(1);
    }

    [Fact]
    public void AboveLevel_PrerenderCauchy_HasNoLineNoBand()
    {
        var model = Lab02ChartModel.NotComputed(
            ParametersOf(Dist(Lab02Distribution.Cauchy), (Lab02.ObservationsId, 100_000), (Lab02.SequencesId, 50)), 0);

        model.HasCaption.ShouldBeTrue();
        model.HasLine.ShouldBeFalse();
        model.HasBand.ShouldBeFalse();
        model.Band().ShouldBeEmpty();
        model.PointsPerPath.ShouldBe(0);
        model.ErrorMessage.ShouldBe(Lab02ErrorMessage.Undefined);
    }

    // ---------------------------------------------------------------------------------------- pack

    [Fact]
    public void Pack_GeometryIsGridThenPathMajorYThenBandHalfWidths()
    {
        var parameters = ParametersOf((Lab02.SequencesId, 3));
        var model = ModelOf(parameters, 900);
        var g = model.Grid.Count;
        var p = model.PointsPerPath;

        var (geometry, layout) = model.Pack();

        layout[Lab02ChartModel.GridCountIndex].ShouldBe(g);
        layout[Lab02ChartModel.PointsPerPathIndex].ShouldBe(p);
        var gridOffset = layout[Lab02ChartModel.GridOffsetIndex];
        var yOffset = layout[Lab02ChartModel.YOffsetIndex];
        var bandOffset = layout[Lab02ChartModel.BandOffsetIndex];
        gridOffset.ShouldBe(Lab02ChartModel.GeometryHeaderLength);
        yOffset.ShouldBe(gridOffset + g);
        bandOffset.ShouldBe(yOffset + (3 * p));
        geometry.Length.ShouldBe(bandOffset + g);
        for (var i = 0; i < g; i++)
        {
            geometry[gridOffset + i].ShouldBe(model.Grid[i]);
            geometry[bandOffset + i].ShouldBe(model.BandHalfWidth(i));
        }

        for (var j = 0; j < 3; j++)
        {
            for (var i = 0; i < p; i++)
            {
                geometry[yOffset + (j * p) + i].ShouldBe(model.PathY(j, i));
            }
        }

        geometry[0].ShouldBe(model.XMin);
        geometry[1].ShouldBe(model.XMax);
        geometry[2].ShouldBe(model.YMin);
        geometry[3].ShouldBe(model.YMax);
        geometry[4].ShouldBe(model.ErrorXMin);
        geometry[5].ShouldBe(model.ErrorXMax);
        geometry[6].ShouldBe(model.ErrorYMin);
        geometry[7].ShouldBe(model.ErrorYMax);
    }

    [Fact]
    public void Pack_HeaderCarriesMeanAndSigma()
    {
        var geometry = ModelOf(ParametersOf(Dist(Lab02Distribution.Normal), (Lab02.MuId, -1.5), (Lab02.SigmaId, 0.25)), 10).Pack().Geometry.ToArray();
        geometry[Lab02ChartModel.MeanGeometryIndex].ShouldBe(-1.5);
        geometry[Lab02ChartModel.SigmaGeometryIndex].ShouldBe(0.25);

        var cauchy = ModelOf(ParametersOf(Dist(Lab02Distribution.Cauchy)), 10).Pack().Geometry.ToArray();
        double.IsNaN(cauchy[Lab02ChartModel.MeanGeometryIndex]).ShouldBeTrue();
        double.IsNaN(cauchy[Lab02ChartModel.SigmaGeometryIndex]).ShouldBeTrue();
    }

    [Fact]
    public void Pack_XAxisLog_SharesOneGridBlock()
    {
        var model = ModelOf(ParametersOf((Lab02.SequencesId, 2)), 1_000);

        var (geometry, layout) = model.Pack();

        layout[Lab02ChartModel.ErrorGridOffsetIndex].ShouldBe(layout[Lab02ChartModel.GridOffsetIndex]);
        layout[Lab02ChartModel.ErrorYOffsetIndex].ShouldBe(layout[Lab02ChartModel.YOffsetIndex]);
        layout[Lab02ChartModel.ErrorGridCountIndex].ShouldBe(layout[Lab02ChartModel.GridCountIndex]);
        layout[Lab02ChartModel.ErrorPointsPerPathIndex].ShouldBe(layout[Lab02ChartModel.PointsPerPathIndex]);
        geometry.Length.ShouldBe(layout[Lab02ChartModel.BandOffsetIndex] + model.Grid.Count);
    }

    [Fact]
    public void Pack_XAxisLinear_AddsLogGridAndErrorBlock()
    {
        var parameters = ParametersOf((Lab02.SequencesId, 2), Axis(Lab02XAxis.Linear));
        var computation = Filled(parameters);
        var model = Lab02ChartModel.From(computation.Snapshot(1_000), parameters, computation);
        var logGrid = Lab02ChartModel.GridFor(Lab02XAxis.Log, 2_000);

        var (geometry, layout) = model.Pack();

        var errorGridOffset = layout[Lab02ChartModel.ErrorGridOffsetIndex];
        var errorYOffset = layout[Lab02ChartModel.ErrorYOffsetIndex];
        var pe = layout[Lab02ChartModel.ErrorPointsPerPathIndex];
        errorGridOffset.ShouldBe(layout[Lab02ChartModel.BandOffsetIndex] + model.Grid.Count);
        layout[Lab02ChartModel.ErrorGridCountIndex].ShouldBe(logGrid.Length);
        errorYOffset.ShouldBe(errorGridOffset + logGrid.Length);
        pe.ShouldBe(logGrid.Count(k => k <= 1_000) + (logGrid.Contains(1_000) ? 0 : 1));
        geometry.Length.ShouldBe(errorYOffset + (2 * pe));
        geometry.Slice(errorGridOffset, logGrid.Length).ToArray().ShouldBe(logGrid.Select(k => (double)k).ToArray());
        for (var j = 0; j < 2; j++)
        {
            for (var i = 0; i < pe; i++)
            {
                geometry[errorYOffset + (j * pe) + i].ShouldBe(computation.RunningMean(j, model.ErrorK(i)));
            }
        }
    }

    [Fact]
    public void Pack_LayoutCarriesErrorMessageKind()
    {
        ModelOf(ParametersOf(), 100).Pack().Layout[Lab02ChartModel.ErrorMessageIndex].ShouldBe(0);
        ModelOf(ParametersOf(Dist(Lab02Distribution.Binomial), (Lab02.ProbabilityId, 1)), 100)
            .Pack().Layout[Lab02ChartModel.ErrorMessageIndex].ShouldBe(1);
        ModelOf(ParametersOf(Dist(Lab02Distribution.Cauchy)), 100).Pack().Layout[Lab02ChartModel.ErrorMessageIndex].ShouldBe(2);
        ((int)Lab02ErrorMessage.AllZero).ShouldBe(1);
        ((int)Lab02ErrorMessage.Undefined).ShouldBe(2);
    }

    [Fact]
    public void Pack_RoundTripsThroughLayoutV3()
    {
        var model = Lab02ChartModel.Reusable();
        foreach (var (parameters, progress, ready) in new[]
        {
            (ParametersOf((Lab02.SequencesId, 3)), 1_000, (int?)null),
            (ParametersOf((Lab02.SequencesId, 3)), 1_500, null),
            (ParametersOf((Lab02.SequencesId, 3), Axis(Lab02XAxis.Linear)), 1_500, null),
            (ParametersOf((Lab02.SequencesId, 2), BandOff), 700, null),
            (ParametersOf(Dist(Lab02Distribution.Cauchy), Axis(Lab02XAxis.Linear)), 400, null),
            (ParametersOf(Dist(Lab02Distribution.Binomial), (Lab02.ProbabilityId, 1)), 50, null),
            (ParametersOf((Lab02.ObservationsId, 1)), 1, null),
            (ParametersOf(), 0, null),
            (ParametersOf((Lab02.SequencesId, 4)), 1_800, 600),
        })
        {
            var computation = Filled(parameters, ready: ready);
            var snapshot = ready is null ? computation.Snapshot(progress) : computation.Provisional(progress);

            var (geometry, layout) = model.Update(snapshot, parameters, Seed.Default, computation).Pack();

            layout[StageLayout.VersionIndex].ShouldBe(18);
            layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindPaths);
            var expected = Lab02ChartModel.From(snapshot, parameters, computation);
            ShouldBeTheChartOf(Lab02ChartModel.Unpack(geometry, layout), expected);
            ShouldBeTheChartOf(model.Copy(), expected);
        }

        var notComputed = Lab02ChartModel.NotComputed(ParametersOf((Lab02.ObservationsId, 100_000), (Lab02.SequencesId, 50)), 10);
        var (g, l) = notComputed.Pack();
        ShouldBeTheChartOf(Lab02ChartModel.Unpack(g, l), notComputed);
        ShouldBeTheChartOf(notComputed.Copy(), notComputed);
        var shortGeometry = g[..^1].ToArray();
        var packedLayout = l.ToArray();
        Should.Throw<ArgumentException>(() => Lab02ChartModel.Unpack(shortGeometry, packedLayout));
    }

    [Fact]
    public void Pack_PathsLayout_CarriesObservationsAndXAxisForGridIdentity()
    {
        var log = ModelOf(ParametersOf((Lab02.ObservationsId, 5_000)), 100).Pack().Layout.ToArray();
        var linear = ModelOf(ParametersOf((Lab02.ObservationsId, 5_000), Axis(Lab02XAxis.Linear)), 100).Pack().Layout.ToArray();
        var otherN = ModelOf(ParametersOf((Lab02.ObservationsId, 2_000)), 100).Pack().Layout.ToArray();
        var otherM = ModelOf(ParametersOf((Lab02.ObservationsId, 5_000), (Lab02.SequencesId, 9)), 100).Pack().Layout.ToArray();

        Lab02ChartModel.XAxisIndex.ShouldBe(5);
        Lab02ChartModel.ObservationsIndex.ShouldBe(7);
        log[Lab02ChartModel.ObservationsIndex].ShouldBe(5_000);
        log[Lab02ChartModel.XAxisIndex].ShouldBe((int)Lab02XAxis.Log);
        linear[Lab02ChartModel.XAxisIndex].ShouldBe((int)Lab02XAxis.Linear);
        otherN[Lab02ChartModel.ObservationsIndex].ShouldBe(2_000);
        otherM[Lab02ChartModel.ObservationsIndex].ShouldBe(log[Lab02ChartModel.ObservationsIndex]);
        otherM[Lab02ChartModel.XAxisIndex].ShouldBe(log[Lab02ChartModel.XAxisIndex]);
        otherM[Lab02ChartModel.PathCountIndex].ShouldNotBe(log[Lab02ChartModel.PathCountIndex]);
    }

    // ------------------------------------------------------------------------------------- helpers

    internal static void ShouldBeTheChartOf(Lab02ChartModel actual, Lab02ChartModel expected)
    {
        actual.Observations.ShouldBe(expected.Observations);
        actual.XAxis.ShouldBe(expected.XAxis);
        actual.PathCount.ShouldBe(expected.PathCount);
        actual.PointsPerPath.ShouldBe(expected.PointsPerPath);
        actual.ErrorPointsPerPath.ShouldBe(expected.ErrorPointsPerPath);
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.HasCaption.ShouldBe(expected.HasCaption);
        actual.HasLine.ShouldBe(expected.HasLine);
        actual.HasBand.ShouldBe(expected.HasBand);
        actual.Mean.ShouldBe(expected.Mean);
        actual.Sigma.ShouldBe(expected.Sigma);
        actual.XMin.ShouldBe(expected.XMin);
        actual.XMax.ShouldBe(expected.XMax);
        actual.YMin.ShouldBe(expected.YMin);
        actual.YMax.ShouldBe(expected.YMax);
        actual.ErrorXMin.ShouldBe(expected.ErrorXMin);
        actual.ErrorXMax.ShouldBe(expected.ErrorXMax);
        actual.ErrorYMin.ShouldBe(expected.ErrorYMin);
        actual.ErrorYMax.ShouldBe(expected.ErrorYMax);
        actual.ErrorMessage.ShouldBe(expected.ErrorMessage);
        actual.Grid.ShouldBe(expected.Grid);
        actual.ErrorGrid.ShouldBe(expected.ErrorGrid);
        actual.Band().ShouldBe(expected.Band());
        actual.Legend(En.Lab02).ShouldBe(expected.Legend(En.Lab02));
        for (var j = 0; j < expected.PathCount; j++)
        {
            actual.Path(j).ShouldBe(expected.Path(j));
            actual.ErrorPath(j).ShouldBe(expected.ErrorPath(j));
        }
    }

    // The default computation, recording every running mean the model reads.
    internal sealed class CountingComputation : ILab02Computation
    {
        private readonly Lab02RunComputation _inner = new();

        public List<(int Sequence, int K)> Reads { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public int Sequences => _inner.Sequences;

        public void Retarget(Lab02Parameters parameters, Seed seed) => _inner.Retarget(parameters, seed);

        public int Fill(int target, int maxItems) => _inner.Fill(target, maxItems);

        public Lab02Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab02Snapshot Provisional(int progress) => _inner.Provisional(progress);

        public double RunningMean(int sequence, int k)
        {
            Reads.Add((sequence, k));
            return _inner.RunningMean(sequence, k);
        }
    }
}
