using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The stage module as an entry, a core and one module per chart kind (spec Q-041, rule 5): the
// page's import map gives every module of the graph one fingerprinted URL, nested folders
// included, and each module is served as JavaScript under the policy, plain and fingerprinted.
public partial class QuantBffHostTests
{
    // Every module of the stage, as the import map keys it; listed explicitly, so a kind file
    // that the map does not cover fails here.
    public static readonly TheoryData<string> StageModules = new()
    {
        "./js/lab-stage.js",
        "./js/lab-stage/core.js",
        "./js/lab-stage/kinds/distributions.js",
        "./js/lab-stage/kinds/paths.js",
        "./js/lab-stage/kinds/means.js",
        "./js/lab-stage/kinds/intervals.js",
        "./js/lab-stage/kinds/tests.js",
        "./js/lab-stage/kinds/walks.js",
        "./js/lab-stage/kinds/monte-carlo.js",
        "./js/lab-stage/kinds/brownian.js",
        "./js/lab-stage/kinds/capm.js",
        "./js/lab-stage/kinds/option-value.js",
        "./js/lab-stage/kinds/monte-carlo-pricing.js",
        "./js/lab-stage/kinds/hedge.js",
        "./js/lab-stage/kinds/joint.js",
        "./js/lab-stage/kinds/regression.js",
        "./js/lab-stage/kinds/smile.js",
        "./js/lab-stage/kinds/heston-paths.js",
    };

    private static readonly Regex ImportMapScript = new(
        """<script\b[^>]*\btype="importmap"[^>]*>(?<json>.*?)</script>""", RegexOptions.Compiled | RegexOptions.Singleline);

    // The import map's "imports", specifier to URL, of the page at /.
    private async Task<IReadOnlyDictionary<string, string>> ImportMapImports(HttpClient client)
    {
        using var response = await client.GetAsync("/", Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var script = ImportMapScript.Match(html);
        script.Success.ShouldBeTrue("the page renders no import map");
        using var map = JsonDocument.Parse(WebUtility.HtmlDecode(script.Groups["json"].Value));
        return map.RootElement.GetProperty("imports").EnumerateObject()
            .ToDictionary(entry => entry.Name, entry => entry.Value.GetString() ?? string.Empty, StringComparer.Ordinal);
    }

    [Fact]
    public async Task Get_Page_ImportMapMapsEveryStageModule()
    {
        using var client = CreateClient();

        var imports = await ImportMapImports(client);

        foreach (var module in StageModules.Select(row => row.Data))
        {
            imports.ShouldContainKey(module);
            imports[module].ShouldNotBe(module, $"{module} is not mapped to a fingerprinted URL");
        }
    }

    [Theory]
    [MemberData(nameof(StageModules))]
    public async Task Get_StageModule_IsServedAsJavaScriptUnderThePolicy(string module)
    {
        using var client = CreateClient();
        var imports = await ImportMapImports(client);
        imports.ShouldContainKey(module);

        foreach (var url in new[] { module, imports[module] })
        {
            using var response = await client.GetAsync("/" + url.TrimStart('.', '/'), Cancellation);

            response.StatusCode.ShouldBe(HttpStatusCode.OK, url);
            response.Content.Headers.ContentType?.MediaType.ShouldBe("text/javascript", url);
            NonceFromHeader(response).ShouldNotBeNullOrEmpty();
        }
    }
}
