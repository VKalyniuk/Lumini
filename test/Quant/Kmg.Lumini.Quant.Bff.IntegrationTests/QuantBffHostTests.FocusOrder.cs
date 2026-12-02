using System.Net;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The focus order of the labs' islands (spec Q-047, F1, DEC-415): the dock - the parameter panel,
// then the playback bar where the lab has one - comes before the readouts in the DOM, and the
// readouts before the explanation, so the tab order follows the page's reading order.
public partial class QuantBffHostTests
{
    public static TheoryData<string, string> LabRoutes => new()
    {
        { "lab01", "/labs/distributions" },
        { "lab02", "/labs/law-of-large-numbers" },
        { "lab03", "/labs/central-limit-theorem" },
        { "lab04", "/labs/estimation-and-confidence-intervals" },
        { "lab05", "/labs/hypothesis-tests" },
        { "lab06", "/labs/random-walks" },
        { "lab07", "/labs/monte-carlo" },
        { "lab08", "/labs/bachelier-and-brownian-motion" },
        { "lab09", "/labs/sharpe-and-the-capm" },
        { "lab10", "/labs/black-scholes-and-replication" },
        { "lab11", "/labs/dupire-and-local-volatility" },
        { "lab12", "/labs/carr-madan-and-fft-pricing" },
    };

    [Theory]
    [MemberData(nameof(LabRoutes))]
    public async Task Get_EveryLab_DockPrecedesReadouts(string lab, string route)
    {
        var html = await GetLabPage(route);

        var dock = html.IndexOf("class=\"quant-lab-dock\"", StringComparison.Ordinal);
        var readouts = html.IndexOf($"id=\"{lab}-readouts-heading\"", StringComparison.Ordinal);
        dock.ShouldBeGreaterThan(-1, "the dock is not in the page");
        readouts.ShouldBeGreaterThan(-1, "the readouts are not in the page");
        dock.ShouldBeLessThan(readouts, "the dock must come before the readouts in the DOM");
    }

    [Theory]
    [MemberData(nameof(LabRoutes))]
    public async Task Get_EveryLab_ReadoutsPrecedeExplanation(string lab, string route)
    {
        var html = await GetLabPage(route);

        var readouts = html.IndexOf($"id=\"{lab}-readouts-heading\"", StringComparison.Ordinal);
        var explanation = html.IndexOf($"id=\"{lab}-whatyousee-heading\"", StringComparison.Ordinal);
        readouts.ShouldBeGreaterThan(-1, "the readouts are not in the page");
        explanation.ShouldBeGreaterThan(readouts, "the readouts must come before the explanation in the DOM");
    }

    private async Task<string> GetLabPage(string route)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(route, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.Content.ReadAsStringAsync(Cancellation);
    }
}
