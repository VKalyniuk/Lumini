using System.Text.RegularExpressions;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The tick labels of LAB01 and LAB08-LAB10 thin in ChartTickBands.StageBands (spec Q-045, A5): a y axis
// whose plot keeps growing past a 48rem container gets the per-rem bands up to the widest stage,
// so in a state whose labels flip above 48rem the prerender carries a class from 49rem up.
public partial class QuantBffHostTests
{
    // A visibility class of a band that only StageBands has (49rem to 63rem).
    private static readonly Regex StageOnlyBandClass = new(
        """@min-\[(?:49|5\d|6[0-3])rem\]:(?:inline|hidden)""", RegexOptions.Compiled);

    // States whose tick labels flip above 48rem: LAB01's narrow Normal (x labels of four
    // characters at a tenth's step), LAB08's default, LAB09's raw returns at n 60 and
    // LAB10's Monte Carlo tab.
    private const string Lab01StageBandsQuery = "?mu=9.99&sigma=0.07";

    private const string Lab09StageBandsQuery = "?mx=0.01&sx=0.05&beta=0.8&alpha=0.002&se=0.04&rf=0.003&n=60&raw=on&t=40&s=00c0ffee";

    private const string Lab10StageBandsQuery = "?tab=monte-carlo";

    [Fact]
    public async Task Get_Lab01_AxisLabelsCarryStageBands()
    {
        using var client = CreateClient();

        var (response, html) = await GetDistributions(client, Lab01StageBandsQuery);
        using var _ = response;

        StageOnlyBandClass.IsMatch(StageChart(IslandHtml(html))).ShouldBeTrue("no LAB01 tick label thins above 48rem");
    }

    // LAB01's full chart names itself for ui-check's axis-ends case (spec Q-045, L1, tech-lead T4).
    [Fact]
    public async Task Get_Lab01_HistogramFrameHasDataChart()
    {
        using var client = CreateClient();

        var (response, html) = await GetDistributions(client);
        using var _ = response;

        Regex.Matches(IslandHtml(html), """<div\b[^>]*\brole="img"[^>]*\bdata-chart="histogram"[^>]*>""").Count.ShouldBe(1);
    }

    [Fact]
    public async Task Get_Lab08_AxisLabelsCarryStageBands()
    {
        using var client = CreateClient();

        var (response, html) = await GetBachelier(client);
        using var _ = response;

        StageOnlyBandClass.IsMatch(Lab08IslandHtml(html)).ShouldBeTrue("no LAB08 tick label thins above 48rem");
    }

    [Fact]
    public async Task Get_Lab09_AxisLabelsCarryStageBands()
    {
        using var client = CreateClient();

        var (response, html) = await GetSharpe(client, Lab09StageBandsQuery);
        using var _ = response;

        StageOnlyBandClass.IsMatch(Lab09IslandHtml(html)).ShouldBeTrue("no LAB09 tick label thins above 48rem");
    }

    [Fact]
    public async Task Get_Lab10_AxisLabelsCarryStageBands()
    {
        using var client = CreateClient();

        var (response, html) = await GetBlackScholes(client, Lab10StageBandsQuery);
        using var _ = response;

        StageOnlyBandClass.IsMatch(Lab10IslandHtml(html)).ShouldBeTrue("no LAB10 tick label thins above 48rem");
    }
}
