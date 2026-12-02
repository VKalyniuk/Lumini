using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;
using Kmg.Lumini.Quant.Web.UnitTests.Text.YTitles;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// The y titles' widths (spec Q-025, DEC-190; LAB06-LAB15 specs Q-026, Q-029, Q-031, Q-035, Q-036, Q-038, Q-040, Q-064, Q-066, Q-069): every y title has a one-line
// width L and best two- and three-line widths W2 and W3, rounded up to 0.05em, from which
// ChartYTitle's column steps from one line to two and from two to three, and its span takes its
// widest wrapped line.
public class ChartTitleWidthsTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly Lab01ChartText Lab01Chart = new();

    // Every lab's y titles in every supported language, from the selector files (spec Q-060, R12).
    private static readonly string[] YTitles = [.. YTitleSelectors.InEveryLanguage()];

    // The narrowest chart wrapper: at a 320 px viewport every LAB01-LAB05 chart is full width
    // (the small charts stack below 768 px), 250 px wide (measured on LAB01, task 1). The wrapper
    // is the viewport less 70 px at every phone width.
    private const double ContainerAt320Rem = 250 / 16.0;

    // LAB01's y-label column at the defaults: four mono characters ("0.05").
    private const double Lab01YLabelRem = 4 * Lab01ChartModel.CharRem;

    private static bool RoundedTo005(double value) => Math.Abs((value / 0.05) - Math.Round(value / 0.05)) < 1e-9;

    [Fact]
    public void ChartTitleWidths_EveryYTitle_HasWidth()
    {
        foreach (var title in YTitles)
        {
            var width = ChartTitleWidths.For(title);
            width.OneLineEm.ShouldBeGreaterThan(0, title);
            width.TwoLineEm.ShouldBeGreaterThan(0, title);
            width.ThreeLineEm.ShouldBeGreaterThan(0, title);
            RoundedTo005(width.OneLineEm).ShouldBeTrue($"{title}: L not rounded to 0.05em");
            RoundedTo005(width.TwoLineEm).ShouldBeTrue($"{title}: W2 not rounded to 0.05em");
            RoundedTo005(width.ThreeLineEm).ShouldBeTrue($"{title}: W3 not rounded to 0.05em");

            // The best two-line break is never wider than one line, nor narrower than half of it.
            width.TwoLineEm.ShouldBeLessThanOrEqualTo(width.OneLineEm, title);
            width.TwoLineEm.ShouldBeGreaterThanOrEqualTo(width.OneLineEm / 2, title);

            // A title of n characters is at least a narrow character per character wide, so no
            // entry is a placeholder.
            width.OneLineEm.ShouldBeGreaterThanOrEqualTo(title.Length * 0.2, title);
        }

        // A title with no space has no two-line break: W2 is L.
        var density = ChartTitleWidths.For(Lab01Chart.AxisYDensity);
        density.TwoLineEm.ShouldBe(density.OneLineEm);

        // The table holds no title the charts do not use.
        ChartTitleWidths.All.Keys.ShouldBe(YTitles.Distinct(), ignoreOrder: true);
        Should.Throw<ArgumentOutOfRangeException>(() => ChartTitleWidths.For("Not a y title"));
    }

    // Spec Q-060, R12 (replacing Q-059 R19's LAB01-only check): every lab's y title, selected from
    // every language's bundle, has a width measured in the browser; a translated title is its own
    // key. LAB01's Spanish and Ukrainian titles differ from the English.
    [Fact]
    public void ChartTitleWidths_EveryLanguageYTitle_HasWidth()
    {
        YTitleSelectors.All.Count.ShouldBe(15);
        foreach (var language in QuantLanguage.Supported)
        {
            var bundle = QuantText.For(language);
            foreach (var title in YTitleSelectors.All.SelectMany(lab => lab.Titles).Select(select => select(bundle)))
            {
                ChartTitleWidths.All.ContainsKey(title).ShouldBeTrue($"{language}: \"{title}\" has no measured width");
                var width = ChartTitleWidths.For(title);
                width.OneLineEm.ShouldBeGreaterThanOrEqualTo(width.TwoLineEm, title);
                width.TwoLineEm.ShouldBeGreaterThanOrEqualTo(width.ThreeLineEm, title);
                width.ThreeLineEm.ShouldBeGreaterThan(0, title);
                RoundedTo005(width.OneLineEm).ShouldBeTrue(title);
            }
        }

        string[] lab01 =
        [
            .. QuantLanguage.Supported.Select(language => QuantText.For(language).Lab01Chart).SelectMany(chart =>
                new[] { chart.AxisYDensity, chart.AxisYFrequency, chart.AxisYProbabilityMass }),
        ];
        lab01.ShouldBeUnique();
        ChartTitleWidths.For(QuantText.For(QuantLanguage.Es).Lab01Chart.AxisYFrequency).ShouldBe(new(8.7, 5.1, 5.1));
        ChartTitleWidths.For(QuantText.For(QuantLanguage.Uk).Lab01Chart.AxisYFrequency).ShouldBe(new(8.3, 4.35, 4.35));
    }

    [Fact]
    public void ChartTitleWidths_EveryEntry_WidthsDescend()
    {
        // L >= W2 >= W3 > 0: a break into more lines is never wider, and a title of fewer than
        // three words has no three-line break, so W3 is W2.
        foreach (var (title, width) in ChartTitleWidths.All)
        {
            width.TwoLineEm.ShouldBeLessThanOrEqualTo(width.OneLineEm, title);
            width.ThreeLineEm.ShouldBeLessThanOrEqualTo(width.TwoLineEm, title);
            width.ThreeLineEm.ShouldBeGreaterThan(0, title);
            if (title.Split(' ').Length < 3)
            {
                width.ThreeLineEm.ShouldBe(width.TwoLineEm, title);
            }
        }

        // The frequency title's best three-line break is narrower than its best two-line one.
        var frequency = ChartTitleWidths.For(Lab01Chart.AxisYFrequency);
        frequency.ThreeLineEm.ShouldBeLessThan(frequency.TwoLineEm);
    }

    // Spec Q-047 V2: the LAB06 and LAB07 entries are ui-check's ytitle-measured widths, script off
    // at 360 px, rounded up to 0.05em. LAB06's time chart and LAB07's spread chart share the
    // "Density" entry.
    [Fact]
    public void ChartTitleWidths_Lab06AndLab07Entries_MatchMeasuredValues()
    {
        (string Title, ChartTitleWidth Width)[] measured =
        [
            (En.Lab06.StageAxisY, new(4.6, 3.8, 3.8)),                               // 4.583, 3.766, 3.766
            (En.Lab06.PositionsAxisY, new(4.9, 4.9, 4.9)),                           // 4.8996
            (En.Lab06.TimeAxisY, new(3.55, 3.55, 3.55)),                             // 3.507
            (En.Lab07.SquareAxisY(Lab07Estimator.HitOrMiss), new(1.1, 1.1, 1.1)),    // 1.069
            (En.Lab07.SquareAxisY(Lab07Estimator.MeanValue), new(7.5, 4.25, 3.1)),   // 7.493, 4.204, 3.089
            (Lab07Text.ConvergenceAxisY, new(0.75, 0.75, 0.75)),                      // 0.715
            (En.Lab07.SpreadAxisY, new(3.55, 3.55, 3.55)),                           // 3.507
        ];

        foreach (var (title, width) in measured)
        {
            ChartTitleWidths.For(title).ShouldBe(width, title);
        }
    }

    // Spec Q-050 G3: the LAB08 and LAB09 entries are ui-check's ytitle-measured widths, script off
    // at 360 px (LAB08 also at incr=on, LAB09 at raw=on), rounded up to 0.05em. LAB08's
    // distribution and increments charts share the "Density" entry; the decomposition's W2 is
    // raised to half its L.
    [Fact]
    public void ChartTitleWidths_Lab08AndLab09Entries_MatchMeasuredValues()
    {
        (string Title, ChartTitleWidth Width)[] measured =
        [
            (En.Lab08.PathsAxisY, new(3.15, 2.35, 2.35)),                // 3.138, 2.321, 2.321
            (En.Lab08.DistributionAxisY, new(3.55, 3.55, 3.55)),         // 3.507
            (En.Lab08.IncrementsAxisY, new(3.55, 3.55, 3.55)),           // 3.507
            (En.Lab08.MomentsAxisY, new(15.5, 8.3, 5.85)),               // 15.481, 8.290, 5.836
            (En.Lab09.ScatterAxisY(raw: false), new(16.85, 9.2, 6.15)),  // 16.820, 9.198, 6.114
            (En.Lab09.ScatterAxisY(raw: true), new(12.65, 6.7, 5.2)),    // 12.648, 6.695, 5.169
            (En.Lab09.SmlAxisY(raw: false), new(16, 9.1, 6.05)),         // 15.989, 9.094, 6.010
            (En.Lab09.SmlAxisY(raw: true), new(12.55, 6.7, 5.2)),        // 12.545, 6.695, 5.169
            (En.Lab09.DecompositionAxisY, new(12.15, 6.1, 4.3)),         // 12.125, 5.994, 4.257; W2 >= L/2
        ];

        foreach (var (title, width) in measured)
        {
            ChartTitleWidths.For(title).ShouldBe(width, title);
        }
    }

    // LAB14's SSE map title "Slope c₁" (spec Q-066, review round 1, R1-1): ui-check measured its
    // two- and three-line widths at 2.618em, rounded up to 0.05em; the one-line width stays the
    // estimate.
    [Fact]
    public void ChartTitleWidths_Lab14MapEntry_MatchesMeasuredValues() =>
        ChartTitleWidths.For(En.Lab14.MapAxisY).ShouldBe(new ChartTitleWidth(4, 2.65, 2.65)); // -, 2.618, 2.618

    // LAB15's "Implied volatility" (spec Q-069, review round 1, R1-6): measured in the browser at
    // 7.401em on one line and 3.883em for "volatility", rounded up to 0.05em; the estimated 9em
    // gave the SVG's smile a second title line the canvas does not draw (handoff-height at 320 px).
    [Fact]
    public void ChartTitleWidths_Lab15VolatilityEntry_MatchesMeasuredValues() =>
        ChartTitleWidths.For(En.Lab15.VolatilityAxisY).ShouldBe(new ChartTitleWidth(7.45, 3.9, 3.9)); // 7.401, 3.883, 3.883

    // LAB15's "Spot S" (spec Q-070, review round 1, R1-4): ui-check measured 3.018em on one line
    // and 2.201em for "Spot", rounded up to 0.05em; the estimated 3em and 2em wrapped the title in a
    // one-line column, outside its span (F08 ytitle-in-span, ytitle-width-table at 320-768 px).
    [Fact]
    public void ChartTitleWidths_Lab15SpotEntry_MatchesMeasuredValues() =>
        ChartTitleWidths.For(En.Lab15.SpotAxisY).ShouldBe(new ChartTitleWidth(3.05, 2.25, 2.25)); // 3.018, 2.201, 2.201

    // One row per chart that carries a y title: its title, its worst-case y-label gutter in mono
    // characters, its plot's height per width (viewBox) and its least plot height in rem (0: none).
    // A gutter its parameter ranges cannot bound keeps the 6 characters ("-0.025") assumed since
    // task 1. Each chart's title is a selector, so a translation by the recipe gets its rows
    // without a test edit: ChartRows evaluates every chart in every language (spec Q-060, R12).
    private static readonly ChartList Charts = new()
    {
        // Densities scale with the parameters (sigma, lambda, b - a): not bounded.
        { "LAB01 histogram", t => t.Lab01Chart.AxisYDensity, 6, 0.5, 0 },
        // Continuous only (a discrete source shows probability mass), bins 10..100 (Lab01.cs:89):
        // the overlay's highest bin share is at least about half the mass over 100 bins, so YMax
        // >= 1.1 * 0.005 and the step is at least 0.002 (ChartTicks.NiceStep), "0.002" 5 chars;
        // YMax <= 1.1 gives a step of at most 0.5.
        { "LAB01 histogram", t => t.Lab01Chart.AxisYFrequency, 5, 0.5, 0 },
        // A pmf's mode can be small (wide supports): not bounded.
        { "LAB01 histogram", t => t.Lab01Chart.AxisYProbabilityMass, 6, 0.5, 0 },
        // One gutter for both LAB02 charts, the Error chart's decades reaching any small error:
        // not bounded.
        { "LAB02 running means", t => t.Lab02.RunningMeansAxisY, 6, 0.5, 0 },
        { "LAB02 error", t => t.Lab02.ErrorAxisY, 6, 0.25, 0 },
        // One gutter for both LAB03 charts (Lab03ChartModel.YLabelChars), densities and pmfs that
        // scale with the parameters: not bounded. The Source plot is at least SourceMinPlotRem tall.
        { "LAB03 histogram", t => t.Lab03.HistogramAxisY, 6, 0.5, 0 },
        { "LAB03 source, continuous", t => t.Lab03.SourceAxisY(isDiscrete: false), 6, 0.25, Lab03ChartModel.SourceMinPlotRem },
        { "LAB03 source, discrete", t => t.Lab03.SourceAxisY(isDiscrete: true), 6, 0.25, Lab03ChartModel.SourceMinPlotRem },
        // No y labels: the miss column and its gap stand in the gutter's place, 0.5rem + "miss" as
        // 4 mono characters = 2.3rem (Lab04StageSvg's MissColumnRem), within 6 characters; the plot
        // is at least 250 px (min-h-[250px]).
        { "LAB04 stack", t => t.Lab04.StackAxisY, 6, 0.5, 250 / 16.0 },
        // Narrow, coverage shares the gutter with bias, whose variances scale with sigma: not
        // bounded (coverage's own [0, 1] ticks are 3 chars).
        { "LAB04 coverage", t => t.Lab04.CoverageAxisY, 6, 0.5, 0 },
        { "LAB04 bias", t => t.Lab04.BiasAxisY, 6, 0.5, 0 },
        // The test statistic's histogram densities: not bounded.
        { "LAB05 tests", t => t.Lab05.StageAxisY, 6, 0.5, 0 },
        // PowerYMin 0, PowerYMax 1 (Lab05ChartModel.cs): ticks 0, 0.2, ..., 1, "0.2" 3 chars.
        { "LAB05 power", t => t.Lab05.PowerAxisY, 3, 0.5, 0 },
        // LAB06 and LAB07 (spec Q-026): positions and walk densities scale with the parameters: not
        // bounded. LAB07's square is half the wrapper wide from 768 px, full below: its span is
        // taken at the half (400 / 800).
        { "LAB06 paths", t => t.Lab06.StageAxisY, 6, 0.5, 0 },
        { "LAB06 positions", t => t.Lab06.PositionsAxisY, 6, 0.5, 0 },
        { "LAB06 time above 0", t => t.Lab06.TimeAxisY, 6, 0.5, 0 },
        { "LAB07 square, hit or miss", t => t.Lab07.SquareAxisY(Lab07Estimator.HitOrMiss), 6, 0.5, 0 },
        { "LAB07 square, mean value", t => t.Lab07.SquareAxisY(Lab07Estimator.MeanValue), 6, 0.5, 0 },
        { "LAB07 convergence", _ => Lab07Text.ConvergenceAxisY, 6, 0.5, 0 },
        { "LAB07 spread", t => t.Lab07.SpreadAxisY, 6, 0.5, 0 },
        // LAB08 (spec Q-029, SR-1): prices, densities and the moments of W scale with the
        // parameters: not bounded. The distribution chart is full width; the increments and
        // moments charts are the small pair (SmallPlotHeight 400 of 800), full width below 768 px,
        // so at 320 px the moments title must fit in three lines over a plot half as tall as wide.
        { "LAB08 paths", t => t.Lab08.PathsAxisY, 6, 0.5, 0 },
        // The distribution chart is 800 x 200, as the LAB02 error chart is.
        { "LAB08 distribution", t => t.Lab08.DistributionAxisY, 6, Lab08ChartModel.DistributionViewBoxHeight / Lab08ChartModel.ViewBoxWidth, 0 },
        { "LAB08 increments", t => t.Lab08.IncrementsAxisY, 6, 0.5, 0 },
        { "LAB08 moments", t => t.Lab08.MomentsAxisY, 6, 0.5, 0 },
        // LAB09 (spec Q-031): returns and variances in percent scale with the parameters: not
        // bounded. The scatter is the 2:1 main plot; the decomposition and the SML are the small
        // pair (SmallPlotHeight 400 of 800), full width below 768 px.
        { "LAB09 scatter, excess", t => t.Lab09.ScatterAxisY(raw: false), 6, 0.5, 0 },
        { "LAB09 scatter, raw", t => t.Lab09.ScatterAxisY(raw: true), 6, 0.5, 0 },
        { "LAB09 decomposition", t => t.Lab09.DecompositionAxisY, 6, 0.5, 0 },
        { "LAB09 SML, excess", t => t.Lab09.SmlAxisY(raw: false), 6, 0.5, 0 },
        { "LAB09 SML, raw", t => t.Lab09.SmlAxisY(raw: true), 6, 0.5, 0 },
        // LAB10 (spec Q-035): option values and densities scale with the parameters: not bounded.
        // The Price chart is the 2:1 main plot; the convergence plot stands over the full-width
        // histogram of S_T, taken at LAB08's distribution chart's 800 x 200.
        { "LAB10 price", t => t.Lab10.PriceAxisY, 6, 0.5, 0 },
        { "LAB10 convergence", t => t.Lab10.ConvergenceAxisY, 6, 0.5, 0 },
        { "LAB10 distribution", t => t.Lab10.DistributionAxisY, 6, 0.25, 0 },
        // LAB10's Hedging tab (spec Q-036): prices, values and errors scale with the parameters: not
        // bounded; delta is fixed to [0, 1] or [-1, 0], "-0.5" 4 chars. The three rows share the
        // time axis in heights 3:3:2, taken as 800 x 300, 300 and 200; the hedge error histogram and
        // the spread chart are the small pair (SmallPlotHeight 400 of 800), full width below 768 px.
        { "LAB10 hedge price", t => t.Lab10.HedgePriceAxisY, 6, 0.375, 0 },
        { "LAB10 hedge value", t => t.Lab10.HedgeValueAxisY, 6, 0.375, 0 },
        { "LAB10 hedge delta", t => t.Lab10.HedgeDeltaAxisY, 4, 0.25, 0 },
        { "LAB10 hedge error", t => t.Lab10.HedgeErrorAxisY, 6, 0.5, 0 },
        { "LAB10 spread", t => t.Lab10.SpreadAxisY, 6, 0.5, 0 },
        // LAB11 (spec Q-038): the heatmap's maturity axis is fixed to [0, 2] by 0.5, "1.5" 3 chars; the
        // slice's volatility range scales with the parameters: not bounded. Both are taken as the 2:1
        // main plot, the slice chart at full width below the heatmap; the heatmap's plot is at least
        // HeatmapMinPlotRem tall. The colour scale's titles (review UI-4) stand right of the heatmap
        // and share its span.
        { "LAB11 heatmap", t => t.Lab11.HeatmapAxisY, 3, 0.5, Lab11ChartModel.HeatmapMinPlotRem },
        { "LAB11 slice", t => t.Lab11.SliceAxisY, 6, 0.5, 0 },
        { "LAB11 colour scale, volatility", t => t.Lab11.VolatilityScaleTitle, 3, 0.5, Lab11ChartModel.HeatmapMinPlotRem },
        { "LAB11 colour scale, price", t => t.Lab11.PriceScaleTitle, 3, 0.5, Lab11ChartModel.HeatmapMinPlotRem },
        { "LAB11 colour scale, error", t => t.Lab11.ErrorScaleTitle, 3, 0.5, Lab11ChartModel.HeatmapMinPlotRem },
        // LAB12 (spec Q-040): call prices scale with S0, the error chart's log decades ("10⁻¹²") and
        // the integrand's values with the parameters: not bounded. The price chart is the 2:1 main
        // plot; the error and integrand charts are the small pair (SmallPlotHeight 400 of 800), full
        // width below 768 px, each at least SmallPlotMinRem tall (review round 1, D5).
        { "LAB12 price", t => t.Lab12.PriceAxisY, 6, 0.5, 0 },
        { "LAB12 error", t => t.Lab12.ErrorAxisY, 6, 0.5, Lab12ChartModel.SmallPlotMinRem },
        { "LAB12 integrand", _ => Lab12Text.IntegrandAxisY, 6, 0.5, Lab12ChartModel.SmallPlotMinRem },
        // LAB13 (spec Q-064): the joint scatter's Y and the slice's densities scale with sigma_y:
        // not bounded. The scatter is taken as the 2:1 main plot; the slice chart is full width
        // under it, taken at LAB08's distribution chart's 800 x 200.
        { "LAB13 joint", t => t.Lab13.ScatterAxisY, 6, 0.5, 0 },
        { "LAB13 slice", t => t.Lab13.SliceAxisY, 6, 0.25, 0 },
        // LAB14 (spec Q-066): the scatter's y and the residuals scale with the parameters: not
        // bounded; the SSE map's c1 is fixed to [-5, 5], taken as not bounded too. The scatter is
        // the 2:1 main plot; the map and the residual plot are the small pair (SmallPlotHeight 400
        // of 800), full width below 768 px.
        { "LAB14 scatter", t => t.Lab14.ScatterAxisY, 6, 0.5, 0 },
        { "LAB14 SSE map", t => t.Lab14.MapAxisY, 6, 0.5, 0 },
        { "LAB14 residuals", t => t.Lab14.ResidualsAxisY, 6, 0.5, 0 },
        // LAB15 (spec Q-069): implied volatilities in percent scale with the parameters: not
        // bounded; the surface's maturity axis runs to T, at most 3, with ticks down to "0.02" (T
        // 0.1), 4 chars. The smile is the 2:1 main plot; the term structure and the surface are the
        // small pair (SmallPlotHeight 400 of 800), full width below 768 px.
        { "LAB15 smile", t => t.Lab15.VolatilityAxisY, 6, 0.5, 0 },
        { "LAB15 term structure", t => t.Lab15.VolatilityAxisY, 6, 0.5, 0 },
        { "LAB15 surface", t => t.Lab15.MaturityAxis, 4, 0.5, 0 },
        // LAB15's Paths tab (spec Q-070): spots and variances scale with the parameters: not
        // bounded. The spot paths are the 2:1 main plot; the variance paths are full width below,
        // taken at LAB08's distribution chart's 800 x 200.
        { "LAB15 spot paths", t => t.Lab15.SpotAxisY, 6, 0.5, 0 },
        { "LAB15 variance paths", t => t.Lab15.VarianceAxisY, 6, 0.25, 0 },
    };

    // Every chart in every language, a title the same in several languages once: the English row
    // keeps the chart's name, a translated one adds its language code.
    public static TheoryData<string, string, int, double, double> ChartRows { get; } = InEveryLanguage(Charts);

    private static TheoryData<string, string, int, double, double> InEveryLanguage(ChartList charts)
    {
        var rows = new TheoryData<string, string, int, double, double>();
        var seen = new HashSet<(string, string)>();
        foreach (var chart in charts)
        {
            foreach (var language in QuantLanguage.Supported)
            {
                var title = chart.Title(QuantText.For(language));
                if (seen.Add((chart.Chart, title)))
                {
                    var name = language == QuantLanguage.En ? chart.Chart : $"{chart.Chart}, {language.Code}";
                    rows.Add(name, title, chart.YLabelChars, chart.HeightPerWidth, chart.MinPlotRem);
                }
            }
        }

        return rows;
    }

    private sealed class ChartList : List<(string Chart, Func<QuantText, string> Title, int YLabelChars, double HeightPerWidth, double MinPlotRem)>
    {
        public void Add(string chart, Func<QuantText, string> title, int yLabelChars, double heightPerWidth, double minPlotRem) =>
            Add((chart, title, yLabelChars, heightPerWidth, minPlotRem));
    }

    [Fact]
    public void LineCount_Lab12SmallPlotsAt320WithMinPlot_TitleWithinThePlot()
    {
        // Review round 1, D5: at 320 px a small plot half as tall as wide is shorter than the
        // integrand's two-line title, which then runs past the plot's centre (F08 ytitle-in-span);
        // at SmallPlotMinRem the fewest-line break the column takes fits the plot itself.
        var yLabelRem = 6 * Lab01ChartModel.CharRem;
        var integrand = ChartTitleWidths.For(Lab12Text.IntegrandAxisY);
        var natural = (ContainerAt320Rem - (2 * Lab01ChartModel.TitleLineRem) - (2 * Lab01ChartModel.ColumnGapRem) - yLabelRem) * 0.5;
        (integrand.TwoLineEm * ChartYTitle.TitleFontRem).ShouldBeGreaterThan(natural);

        foreach (var title in new[] { En.Lab12.ErrorAxisY, Lab12Text.IntegrandAxisY })
        {
            var width = ChartTitleWidths.For(title);
            var lines = ChartYTitle.LineCount(width, ContainerAt320Rem, yLabelRem, 0.5, Lab12ChartModel.SmallPlotMinRem);
            var extent = lines switch { 1 => width.OneLineEm, 2 => width.TwoLineEm, _ => width.ThreeLineEm };
            (extent * ChartYTitle.TitleFontRem).ShouldBeLessThanOrEqualTo(Lab12ChartModel.SmallPlotMinRem, title);
        }
    }

    [Theory]
    [MemberData(nameof(ChartRows))]
    public void ChartTitleWidths_EveryYTitle_FitsInThreeLinesAt320(
        string chart, string title, int yLabelChars, double heightPerWidth, double minPlotRem)
    {
        // DEC-190 as amended: at most three lines; a title needing more at 320 px is a copy defect.
        // W3 is the widest line of the best three-line break, so W3 <= S3 is exact.
        var width = ChartTitleWidths.For(title);
        var yLabelRem = yLabelChars * Lab01ChartModel.CharRem;
        var span = ChartYTitle.SpanRem(3, ContainerAt320Rem, yLabelRem, heightPerWidth, minPlotRem);

        (width.ThreeLineEm * ChartYTitle.TitleFontRem).ShouldBeLessThanOrEqualTo(span, $"{chart} \"{title}\": longer than three lines at 320 px");
        ChartYTitle.LineCount(width, ContainerAt320Rem, yLabelRem, heightPerWidth, minPlotRem).ShouldBeInRange(1, 3);
    }

    [Fact]
    public void ChartTitleWidths_EveryYTitle_HasAChartRow()
    {
        // Every title in the width table is checked by at least one chart row, and every row's
        // title is in the table.
        var rowTitles = ChartRows.Select(row => row.Data.Item2).ToHashSet();
        ChartTitleWidths.All.Keys.ShouldAllBe(title => rowTitles.Contains(title));
        rowTitles.ShouldAllBe(title => ChartTitleWidths.All.ContainsKey(title));
    }

    [Fact]
    public void LineCount_SourceDiscreteAt320WithMinPlot_FitsInThreeLines()
    {
        // LAB03's discrete Source chart (800 x 200) at 320 px: "Probability" alone (4.9em = 4.29rem)
        // is longer than the plot's natural span, and fits once the plot is SourceMinPlotRem tall.
        var mass = ChartTitleWidths.For(En.Lab03.SourceAxisY(isDiscrete: true));
        var yLabelRem = 6 * Lab01ChartModel.CharRem;

        (mass.ThreeLineEm * ChartYTitle.TitleFontRem).ShouldBeGreaterThan(ChartYTitle.SpanRem(3, ContainerAt320Rem, yLabelRem, 0.25));
        (mass.ThreeLineEm * ChartYTitle.TitleFontRem).ShouldBeLessThanOrEqualTo(
            ChartYTitle.SpanRem(3, ContainerAt320Rem, yLabelRem, 0.25, Lab03ChartModel.SourceMinPlotRem));
        ChartYTitle.LineCount(mass, ContainerAt320Rem, yLabelRem, 0.25, Lab03ChartModel.SourceMinPlotRem).ShouldBeInRange(1, 3);
    }

    [Fact]
    public void Chart_SourceMinPlotRem_CoversLongestWordOfEitherSourceTitle()
    {
        // The least Source plot plus the 1.5rem x-tick row holds the widest line of the best
        // three-line break of either Source title, whatever the width.
        foreach (var discrete in new[] { false, true })
        {
            var width = ChartTitleWidths.For(En.Lab03.SourceAxisY(discrete));
            (width.ThreeLineEm * ChartYTitle.TitleFontRem).ShouldBeLessThanOrEqualTo(Lab03ChartModel.SourceMinPlotRem + 1.5);
        }
    }

    [Fact]
    public void LineCount_WidestTwoLineBreakExceedsS2_TakesThreeLines()
    {
        // LAB01's frequency title at a 330 px viewport: the wrapper is 260 px = 16.25rem, Y 1.8rem,
        // H/W 0.5. S2 = (16.25 - 2 * 1.225 - 1 - 1.8) * 0.5 + 1.5 = 7.0rem, so 2 * S2 = 14.0rem is at
        // least L = 15.85em * 0.875 = 13.87rem: by length alone two lines would do. But the best
        // two-line break, "Frequency (share" over "of observations)", is W2 = 8.05em * 0.875 =
        // 7.04rem, wider than S2: the title takes three lines.
        var frequency = ChartTitleWidths.For(Lab01Chart.AxisYFrequency);
        const double containerRem = 260 / 16.0;
        var s2 = ChartYTitle.SpanRem(2, containerRem, Lab01YLabelRem, 0.5);
        (2 * s2).ShouldBeGreaterThanOrEqualTo(frequency.OneLineEm * ChartYTitle.TitleFontRem);
        (frequency.TwoLineEm * ChartYTitle.TitleFontRem).ShouldBeGreaterThan(s2);

        ChartYTitle.LineCount(frequency, containerRem, Lab01YLabelRem, 0.5).ShouldBe(3);

        // It takes the third line at 320 px too, and one line at 768 px.
        ChartYTitle.LineCount(frequency, ContainerAt320Rem, Lab01YLabelRem, 0.5).ShouldBe(3);
        ChartYTitle.LineCount(frequency, 698 / 16.0, Lab01YLabelRem, 0.5).ShouldBe(1);
    }

    [Fact]
    public void LineCount_OneWordFitsOneLine_StaysOneLine()
    {
        // "Density" (no space, W2 = L) is shorter than S1 at 320 px.
        var density = ChartTitleWidths.For(Lab01Chart.AxisYDensity);

        ChartYTitle.LineCount(density, ContainerAt320Rem, Lab01YLabelRem, 0.5).ShouldBe(1);
    }
}
