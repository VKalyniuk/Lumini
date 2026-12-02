using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging.Abstractions;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB15's SVG stand-in (spec Q-069, *The charts*, *Stage module: the smile kind*, *Held panels*):
// it projects through the model's projection, the module's, and draws a held panel as it draws a
// settled one - no dimming, no tag; the held flags are the canvas's alone. Rendered by the
// in-memory HTML renderer inside the cascading English bundle, no browser.
public class Lab15StageSvgTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static Lab15Parameters Defaults => Lab15Parameters.From(Lab15.Definition.Defaults());

    private static Lab15Parameters With(params (string Id, double Value)[] values)
    {
        var parameters = Lab15.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameters = parameters.With(id, value);
        }

        return Lab15Parameters.From(parameters);
    }

    private static Lab15Snapshot Complete(Lab15Parameters parameters) =>
        new Lab15Run(parameters, Seed.Default).Snapshot(Lab15Run.SmileMax);

    // A frame of parameters with the first ready items computed, drawn at the full progress.
    private static Lab15Snapshot Partial(Lab15Parameters parameters, int ready)
    {
        var run = Lab15Run.Unfilled(parameters, Seed.Default);
        run.Fill(ready, int.MaxValue);
        return run.Provisional(Lab15Run.SmileMax);
    }

    private static string F(double value) => Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);

    [Fact]
    public async Task Svg_ProjectsAsTheModule()
    {
        // The projection the SVG stand-in shares is the module's (core.js clampedMap, clampView), in
        // viewBox units 800 wide: the smile 400 tall, the term structure and the surface 400.
        var parameters = Defaults;
        var model = Lab15ChartModel.From(Complete(parameters), parameters);
        var (vMin, vMax, tMax) = (model.VolatilityMin, model.VolatilityMax, model.MaturityMax);
        foreach (var moneyness in new[] { 0.7, 0.9, 1.0, 1.1, 1.4 })
        {
            Lab15ChartModel.SmileViewX(moneyness).ShouldBe((moneyness - 0.7) / (1.4 - 0.7) * 800, 1e-9);
        }

        foreach (var volatility in new[] { vMin, 0.2, vMax })
        {
            model.SmileViewY(volatility).ShouldBe(400 - ((volatility - vMin) / (vMax - vMin) * 400), 1e-9);
            model.TermViewY(volatility).ShouldBe(400 - ((volatility - vMin) / (vMax - vMin) * 400), 1e-9);
        }

        foreach (var maturity in new[] { 0, tMax / 3, tMax })
        {
            model.TermViewX(maturity).ShouldBe(maturity / tMax * 800, 1e-9);
            model.SurfaceViewY(maturity).ShouldBe(400 - (maturity / tMax * 400), 1e-9);
        }

        Lab15ChartModel.SmileViewX(1e12).ShouldBe(800 + 1e5);
        model.SmileViewY(-1e12).ShouldBe(400 + 1e5);
        model.SmileViewY(1e12).ShouldBe(-1e5);
        model.SurfaceViewY(-1e12).ShouldBe(400 + 1e5);

        // The SVG draws through it: the at-the-money line at 1, the T smile from its first strike,
        // the skew dots at 0.9 and 1.1, a surface cell's edges.
        var html = await RenderAsync(model);
        html.ShouldContain($"data-atm x1=\"{F(Lab15ChartModel.SmileViewX(1))}\"");
        var first = model.SmileVolatility(2, 0);
        double.IsFinite(first).ShouldBeTrue();
        html.ShouldContain($"points=\"{F(Lab15ChartModel.SmileViewX(0.7))},{F(model.SmileViewY(first))} ");
        html.ShouldContain($"cx=\"{F(Lab15ChartModel.SmileViewX(0.9))}\" cy=\"{F(model.SmileViewY(model.SkewLowVolatility))}\"");
        html.ShouldContain($"cx=\"{F(Lab15ChartModel.SmileViewX(1.1))}\" cy=\"{F(model.SmileViewY(model.SkewHighVolatility))}\"");
        html.ShouldContain($"y=\"{F(model.SurfaceViewY(tMax))}\"");

        // The module's constants are the stand-in's.
        var smile = Module("lab-stage/kinds/smile.js");
        smile.ShouldContain($"const SmallPlotMinRem = {Lab15ChartModel.SmallPlotMinRem};");
        smile.ShouldContain("const AtmMoneyness = 1;");
        smile.ShouldContain("const SkewLow = 0.9;");
        smile.ShouldContain("const SkewHigh = 1.1;");
        smile.ShouldContain("const MoneynessTickStep = 0.1;");
        smile.ShouldContain("const SmileDashes = [[2, 4], [8, 5], []];");
        smile.ShouldContain("const ReferenceDash = [4, 3];");
        smile.ShouldContain("const DotRadiusPx = 3.5;");
        Module("lab-stage/core.js").ShouldContain("const MaxOverflow = 1e5;");
    }

    [Fact]
    public async Task Svg_SurfaceHeldFlag_DrawsNoMark()
    {
        // A drag frame with the 40 maturity items done: the surface is held and marked.
        var dragged = With((Lab15.VolOfVolId, 0.6));
        var marked = Lab15ChartModel.Reusable().Update(Complete(Defaults), Defaults)
            .Update(Partial(dragged, 40), dragged, markHeld: true).Copy();
        var unmarked = Lab15ChartModel.Reusable().Update(Complete(Defaults), Defaults)
            .Update(Partial(dragged, 40), dragged).Copy();
        (marked.MarksHeldSurface, marked.MarksHeldSmile).ShouldBe((true, false));
        (marked.Pack().Layout[StageLayout.SmileFlagsIndex] & StageLayout.SmileFlagSurfaceHeld).ShouldBe(StageLayout.SmileFlagSurfaceHeld);

        var html = await RenderAsync(marked);

        // The same markup as the held surface unmarked: full opacity, no tag.
        html.ShouldBe(await RenderAsync(unmarked));
        html.ShouldContain("fill-heat-");
        html.ShouldNotContain("opacity=\"0.45\"");
        html.ShouldNotContain(En.Lab15.SurfaceHeldTagWide);
        html.ShouldNotContain(En.Lab15.HeldTagNarrow);
    }

    [Fact]
    public async Task Svg_SmileHeldFlag_DrawsNoMark()
    {
        // A drag frame whose ceiling stopped the smile short: the smile, term and surface held and marked.
        var dragged = With((Lab15.VolOfVolId, 0.6));
        var marked = Lab15ChartModel.Reusable().Update(Complete(Defaults), Defaults)
            .Update(Partial(dragged, 12), dragged, markHeld: true).Copy();
        var unmarked = Lab15ChartModel.Reusable().Update(Complete(Defaults), Defaults)
            .Update(Partial(dragged, 12), dragged).Copy();
        (marked.MarksHeldSmile, marked.MarksHeldSurface).ShouldBe((true, true));
        (marked.Pack().Layout[StageLayout.SmileFlagsIndex] & StageLayout.SmileFlagSmileHeld).ShouldBe(StageLayout.SmileFlagSmileHeld);

        var html = await RenderAsync(marked);

        html.ShouldBe(await RenderAsync(unmarked));
        html.ShouldContain("data-smile=\"2\"");
        html.ShouldContain("data-term");
        html.ShouldNotContain("opacity=\"0.45\"");
        foreach (var tag in new[] { En.Lab15.SmileHeldTagWide, En.Lab15.TermHeldTagWide, En.Lab15.SurfaceHeldTagWide, En.Lab15.HeldTagNarrow })
        {
            html.ShouldNotContain(tag);
        }
    }

    [Fact]
    public async Task Svg_MaturityLabels_ReadAsTheLegendAtTheirOwnEnds()
    {
        // Review round 1, R1-7 and R1-8: at T 0.1 and xi 1.5 the smiles end at different strikes.
        // Each label reads its maturity as the legend does (T/4 is 0.025, not 0.03 or 0.02) and
        // ends at its own smile's last defined point; the stage module writes it the same way.
        var parameters = With((Lab15.VolOfVolId, 1.5), (Lab15.MaturityId, 0.1));
        var model = Lab15ChartModel.From(Complete(parameters), parameters);
        var html = await RenderAsync(model);

        var legend = En.Lab15.LegendSmiles(0.1);
        legend[2].ShouldStartWith(En.Lab15.MaturityLabel(0.025));
        var lasts = new int[Lab15ChartModel.SmileMaturityCount];
        for (var m = 0; m < lasts.Length; m++)
        {
            var last = Lab15ChartModel.SmileStrikeCount - 1;
            while (last >= 0 && !double.IsFinite(model.SmileVolatility(m, last)))
            {
                last--;
            }

            last.ShouldBeGreaterThanOrEqualTo(0);
            lasts[m] = last;
        }

        lasts[0].ShouldBeLessThan(Lab15ChartModel.SmileStrikeCount - 1);
        foreach (var (m, text) in new[] { (0, "T = 0.025"), (1, "T = 0.05"), (2, "T = 0.1") })
        {
            var right = F((1 - (Lab15ChartModel.SmileViewX(Lab15ChartModel.SmileMoneyness(lasts[m])) / 800)) * 100);
            html.ShouldContain($"right:{right}%\">{text}</span>");
        }

        html.ShouldNotContain(">T = 0.03</span>");
        html.ShouldNotContain(">T = 0.02</span>");
        var smile = Module("lab-stage/kinds/smile.js");
        smile.ShouldContain("function rowMaturity(tMax, m, count)");
        smile.ShouldNotContain("toFixed(MaturityDecimals)");
    }

    [Fact]
    public async Task Svg_PathsCharts_ShareOneTitleColumn()
    {
        // Review round 1, R1-4: the canvas draws the three Paths plots in one gutter, the terminal
        // chart's included though it has no y title. The SVG gives the spot and variance titles one
        // column, the wider of the two, and leaves the same column empty in the terminal chart, so
        // its plot is as wide - and, at 800 x 400, as tall - as the canvas's (handoff-height).
        var parameters = Defaults with { Tab = Lab15Tab.Paths, Paths = 100, StepsPerYear = 52 };
        var html = await RenderAsync(Lab15ChartModel.NotComputed(parameters));

        var titles = Regex.Matches(html, "<div class=\"relative col-start-1 row-start-\\d row-span-2 text-label\" style=\"width:([^\"]+)\">");
        titles.Count.ShouldBe(2);
        var column = titles[0].Groups[1].Value;
        column.ShouldStartWith("max(");
        titles[1].Groups[1].Value.ShouldBe(column);

        var terminal = html[html.IndexOf("data-chart=\"terminal\"", StringComparison.Ordinal)..];
        terminal.ShouldContain($"<div data-y-title-column aria-hidden=\"true\" class=\"col-start-1 row-start-2 text-label\" style=\"width:{column}\"></div>");
    }

    [Fact]
    public async Task Legend_PathsSwatches_DrawTheSeriesColourAtTheLineStroke()
    {
        // Review round 1, R1-6: the simulated paths' and the reached-zero paths' swatches (and the
        // variance paths', the same series) are LAB10's - the series colour at the line's stroke,
        // full alpha - not a 1px hairline at the others' alpha, which reads grey.
        var html = await RenderLegendAsync(Lab15Tab.Paths);

        Swatch(html, "paths").ShouldBe("inline-block w-5 border-t-(length:--quant-stroke-line) border-empirical");
        Swatch(html, "reached-zero").ShouldBe("inline-block w-5 border-t-(length:--quant-stroke-line) border-highlight");
        Swatch(html, "variance-paths").ShouldBe("inline-block w-5 border-t-(length:--quant-stroke-line) border-empirical");
        html.ShouldNotContain("opacity-(--quant-others-alpha)");
    }

    // The class of the swatch of the legend entry named by data-legend.
    private static string Swatch(string html, string entry)
    {
        var match = Regex.Match(html, $"data-legend=\"{entry}\"[^>]*>\\s*<span aria-hidden=\"true\" class=\"([^\"]+)\"");
        match.Success.ShouldBeTrue(entry);
        return match.Groups[1].Value;
    }

    // The stage legend of tab inside the cascading English bundle.
    private static async Task<string> RenderLegendAsync(Lab15Tab tab)
    {
        await using var renderer = new HtmlRenderer(new EmptyServices(), NullLoggerFactory.Instance);
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            RenderFragment legend = builder =>
            {
                builder.OpenComponent<Lab15StageLegend>(0);
                builder.AddComponentParameter(1, nameof(Lab15StageLegend.Inset), "3");
                builder.AddComponentParameter(2, nameof(Lab15StageLegend.Maturity), 1.0);
                builder.AddComponentParameter(3, nameof(Lab15StageLegend.Tab), tab);
                builder.CloseComponent();
            };
            var output = await renderer.RenderComponentAsync<CascadingValue<QuantText>>(ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(CascadingValue<QuantText>.Value)] = En,
                [nameof(CascadingValue<QuantText>.IsFixed)] = true,
                [nameof(CascadingValue<QuantText>.ChildContent)] = legend,
            }));
            return output.ToHtmlString();
        });
    }

    // The SVG of model inside the cascading English bundle an island gives it (spec Q-060, R4).
    private static async Task<string> RenderAsync(Lab15ChartModel model)
    {
        await using var renderer = new HtmlRenderer(new EmptyServices(), NullLoggerFactory.Instance);
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            RenderFragment svg = builder =>
            {
                builder.OpenComponent<Lab15StageSvg>(0);
                builder.AddComponentParameter(1, nameof(Lab15StageSvg.Model), model);
                builder.AddComponentParameter(2, nameof(Lab15StageSvg.DescribedBy), "lab15-summary");
                builder.CloseComponent();
            };
            var output = await renderer.RenderComponentAsync<CascadingValue<QuantText>>(ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(CascadingValue<QuantText>.Value)] = En,
                [nameof(CascadingValue<QuantText>.IsFixed)] = true,
                [nameof(CascadingValue<QuantText>.ChildContent)] = svg,
            }));
            return output.ToHtmlString();
        });
    }

    // A stage module's source, embedded in the test assembly (Quant.Web.js/...).
    private static string Module(string path)
    {
        var assembly = typeof(Lab15StageSvgTests).Assembly;
        var name = assembly.GetManifestResourceNames()
            .Single(resource => resource.Replace('\\', '/').EndsWith("js/" + path, StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private sealed class EmptyServices : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }
}
