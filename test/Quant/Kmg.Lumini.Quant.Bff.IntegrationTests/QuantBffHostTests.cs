using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Kmg.Lumini.BuildingBlocks.Bff.Hosting;
using Kmg.Lumini.Quant.Bff.Hosting;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;
using Kmg.Lumini.ServiceDefaults;
using Microsoft.AspNetCore.Components.Endpoints;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.AspNetCore.Routing.Template;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

/// <summary>
/// The Quant BFF host, run in process on a <c>TestServer</c>, in the Development environment
/// set explicitly rather than taken from the factory's default; the tests assert the
/// Development policy variant.
/// </summary>
/// <remarks>
/// Development, because the host runs from build output, not a publish: its static assets
/// (<c>css/app.css</c>, <c>js/theme.js</c>, <c>_framework/*</c>) live in other projects and are
/// found through the static web assets runtime manifest, which only Development loads. In
/// Production under the factory, <c>MapStaticAssets</c> still maps the endpoints but finds no
/// file, and answers an empty 200 without the response's headers.
/// </remarks>
public sealed class QuantBffHostFactory : WebApplicationFactory<Program>
{
    public const string Environment = "Development";

    /// <summary>
    /// A cache nobody listens on (spec Q-058): the host starts, its language snapshot fails to read
    /// and offers English only, and no test opens a connection that succeeds.
    /// </summary>
    public const string UnreachableCache = "localhost:1,abortConnect=false";

    protected override void ConfigureWebHost(IWebHostBuilder builder) => Configure(builder);

    /// <summary>The environment and the unreachable cache, shared with <see cref="QuantBffAllLanguagesHostFactory"/>.</summary>
    public static void Configure(IWebHostBuilder builder) =>
        builder.UseEnvironment(Environment).UseSetting("ConnectionStrings:cache", UnreachableCache);
}

public partial class QuantBffHostTests(QuantBffHostFactory factory, QuantBffAllLanguagesHostFactory allLanguages)
    : IClassFixture<QuantBffHostFactory>, IClassFixture<QuantBffAllLanguagesHostFactory>
{
    // The English bundle the pages under test render (spec Q-060, R4).
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // A component of an island rendered as the island renders it: inside the English bundle the
    // island cascades (spec Q-060, R4).
    private static Task<Microsoft.AspNetCore.Components.Web.HtmlRendering.HtmlRootComponent> RenderInIsland<TComponent>(
        Microsoft.AspNetCore.Components.Web.HtmlRenderer renderer, IReadOnlyDictionary<string, object?> parameters)
        where TComponent : Microsoft.AspNetCore.Components.IComponent
    {
        Microsoft.AspNetCore.Components.RenderFragment content = builder =>
        {
            builder.OpenComponent<TComponent>(0);
            foreach (var (name, value) in parameters)
            {
                builder.AddComponentParameter(1, name, value);
            }

            builder.CloseComponent();
        };
        return renderer.RenderComponentAsync<Microsoft.AspNetCore.Components.CascadingValue<QuantText>>(
            Microsoft.AspNetCore.Components.ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(Microsoft.AspNetCore.Components.CascadingValue<QuantText>.Value)] = En,
                [nameof(Microsoft.AspNetCore.Components.CascadingValue<QuantText>.IsFixed)] = true,
                [nameof(Microsoft.AspNetCore.Components.CascadingValue<QuantText>.ChildContent)] = content,
            }));
    }

    /// <summary>
    /// The cookies a Quant response may set, by name. Empty in stage 1: no route needs one.
    /// </summary>
    /// <remarks>
    /// DEC-16 permits strictly necessary cookies without consent and any other cookie only
    /// after it. A cookie joins this list with its name and its DEC-16 class, for example
    /// <c>[".AspNetCore.Antiforgery.xyz"] = "strictly necessary (antiforgery, spec Q-0xx)"</c>,
    /// in the spec that introduces it; a cookie not listed here fails the build.
    /// </remarks>
    private static readonly Dictionary<string, string> AllowedCookies = new(StringComparer.Ordinal);

    // The product paths DEC-18 reserves; "/labs/..." stands for everything under /labs/.
    private static readonly string[] ReservedPaths =
        ["/", "/labs", "/labs/some-lab", "/labs/some-lab/deeper", "/methodology", "/about"];

    private static readonly Regex HeaderNonce = new("'nonce-([^']+)'", RegexOptions.Compiled);

    // The theme boot script: the inline classic script in <head>, always rendered.
    private static readonly Regex BootScript = new(
        """<script\s+nonce="(?<nonce>[^"]*)"\s*>\s*\(function""", RegexOptions.Compiled);

    private static readonly Regex ImportMapTag = new(
        """<script\b[^>]*\btype="importmap"[^>]*>""", RegexOptions.Compiled);

    private static readonly Regex NonceAttribute = new(
        """\bnonce="(?<nonce>[^"]*)"\s*""", RegexOptions.Compiled);

    private HttpClient CreateClient() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false,
        });

    private HttpClient CreateAllLanguagesClient() =>
        allLanguages.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false,
        });

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static string NonceFromHeader(HttpResponseMessage response)
    {
        response.Headers.TryGetValues(ContentSecurityPolicy.HeaderName, out var values).ShouldBeTrue(
            $"{ContentSecurityPolicy.HeaderName} header missing");
        var policy = values!.ShouldHaveSingleItem();
        var match = HeaderNonce.Match(policy);
        match.Success.ShouldBeTrue($"no nonce source in '{policy}'");
        var nonce = match.Groups[1].Value;

        // The whole policy is the variant for the factory's environment and this nonce.
        policy.ShouldBe(QuantContentSecurityPolicy.ForNonce(
            nonce, isDevelopment: QuantBffHostFactory.Environment == Environments.Development));
        return nonce;
    }

    private static string BootScriptNonce(string html)
    {
        var match = BootScript.Match(html);
        match.Success.ShouldBeTrue("the inline boot script with a nonce is not in the page");
        return WebUtility.HtmlDecode(match.Groups["nonce"].Value);
    }

    private static string? ImportMapNonce(string html)
    {
        var tag = ImportMapTag.Match(html);
        if (!tag.Success)
        {
            return null;
        }

        var nonce = NonceAttribute.Match(tag.Value);
        nonce.Success.ShouldBeTrue($"the import map carries no nonce: {tag.Value}");
        return WebUtility.HtmlDecode(nonce.Groups["nonce"].Value);
    }

    private static void ShouldBePrivateAndNoCache(HttpResponseMessage response)
    {
        var cacheControl = response.Headers.CacheControl;
        cacheControl.ShouldNotBeNull("Cache-Control header missing");
        cacheControl.Private.ShouldBeTrue();
        cacheControl.NoCache.ShouldBeTrue();
        cacheControl.NoStore.ShouldBeFalse();
    }

    private static IEnumerable<string> SetCookieNames(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.Select(value => value.Split('=', 2)[0].Trim())
            : [];

    private IReadOnlyList<RouteEndpoint> RouteEndpoints()
    {
        // Building the client starts the host, so the endpoint data source is complete.
        using var _ = CreateClient();
        return factory.Services.GetRequiredService<EndpointDataSource>()
            .Endpoints.OfType<RouteEndpoint>().ToList();
    }

    private static bool IsComponentEndpoint(Endpoint endpoint) =>
        endpoint.Metadata.GetMetadata<ComponentTypeMetadata>() is not null;

    [Fact]
    public async Task Get_EveryComponentRoute_SetsOnlyAllowListedCookies()
    {
        var componentEndpoints = RouteEndpoints().Where(IsComponentEndpoint).ToList();
        componentEndpoints.ShouldNotBeEmpty();

        using var client = CreateClient();
        foreach (var endpoint in componentEndpoints)
        {
            var pattern = endpoint.RoutePattern;

            // A parameterised route (a later /labs/{slug}) needs a value this test does not
            // know: fail, so the route is given one here rather than silently skipped.
            pattern.Parameters.ShouldBeEmpty(
                $"component route '{pattern.RawText}' has parameters; give the test a value for it");

            var path = "/" + (pattern.RawText ?? string.Empty).TrimStart('/');
            using var response = await client.GetAsync(path, Cancellation);

            response.IsSuccessStatusCode.ShouldBeTrue($"GET {path} answered {(int)response.StatusCode}");
            ShouldSetOnlyAllowListedCookies(path, response);
        }

        // Every route again under each prefix, on a host offering every language (spec Q-059,
        // R20): 200 where the page is offered in that language, 302 to English otherwise, and
        // neither sets a cookie the list does not allow.
        var pages = allLanguages.Services.GetRequiredService<QuantPages>();
        using var languagesClient = CreateAllLanguagesClient();
        foreach (var endpoint in componentEndpoints)
        {
            var route = "/" + (endpoint.RoutePattern.RawText ?? string.Empty).TrimStart('/');
            var offered = pages.Offered(route, QuantBffAllLanguagesHostFactory.AllLanguages);
            foreach (var language in new[] { QuantLanguage.Es, QuantLanguage.Uk })
            {
                var path = "/" + language.Code + (route == "/" ? string.Empty : route);
                using var response = await languagesClient.GetAsync(path, Cancellation);

                response.StatusCode.ShouldBe(
                    offered.Contains(language) ? HttpStatusCode.OK : HttpStatusCode.Found,
                    $"GET {path} answered {(int)response.StatusCode}");
                ShouldSetOnlyAllowListedCookies(path, response);
            }
        }
    }

    private static void ShouldSetOnlyAllowListedCookies(string path, HttpResponseMessage response)
    {
        foreach (var name in SetCookieNames(response))
        {
            AllowedCookies.ShouldContainKey(name, $"GET {path} set cookie '{name}', which is not allow-listed (DEC-16)");
        }
    }

    [Fact]
    public async Task Get_Page_HeaderNonceMatchesBootScriptNonce()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync("/", Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var nonce = NonceFromHeader(response);
        BootScriptNonce(html).ShouldBe(nonce);

        // The import map is rendered when the static-assets manifest resolves; when it is,
        // it carries the same nonce.
        var importMapNonce = ImportMapNonce(html);
        if (importMapNonce is not null)
        {
            importMapNonce.ShouldBe(nonce);
        }
    }

    [Fact]
    public async Task Get_Page_DeclaresAnEmptyIconTheContentSecurityPolicyAdmits()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync("/", Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);

        // Without an icon link the browser requests /favicon.ico, which 404s.
        Regex.IsMatch(html, """<link\s+rel="icon"\s+href="data:,"\s*/?>""")
            .ShouldBeTrue("the page declares no icon");
        response.Headers.GetValues(ContentSecurityPolicy.HeaderName).ShouldHaveSingleItem()
            .Split(';', StringSplitOptions.TrimEntries)
            .ShouldContain(directive => directive.StartsWith("img-src ", StringComparison.Ordinal)
                && directive.Split(' ').Contains("data:"));
    }

    [Fact]
    public async Task Get_TwoRequests_UseDifferentNonces()
    {
        using var client = CreateClient();

        using var first = await client.GetAsync("/", Cancellation);
        using var second = await client.GetAsync("/", Cancellation);

        NonceFromHeader(first).ShouldNotBe(NonceFromHeader(second));
        BootScriptNonce(await first.Content.ReadAsStringAsync(Cancellation))
            .ShouldNotBe(BootScriptNonce(await second.Content.ReadAsStringAsync(Cancellation)));
    }

    [Fact]
    public async Task Get_UnknownPath_RendersNotFoundPageWith404()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync("/no-such-page", Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        html.ShouldContain("Page not found");
        BootScriptNonce(html).ShouldBe(NonceFromHeader(response));
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
    }

    [Fact]
    public async Task Get_StaticAsset_CarriesTheContentSecurityPolicy()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync("/js/theme.js", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("text/javascript");
        NonceFromHeader(response).ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task Get_Page_HasNoCacheControlNoStore()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync("/", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (response.Headers.CacheControl?.NoStore ?? false).ShouldBeFalse();
    }

    [Fact]
    public async Task Get_Page_IsPrivateAndNoCache()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync("/", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        ShouldBePrivateAndNoCache(response);
    }

    [Fact]
    public async Task Get_UnknownPath_IsPrivateAndNoCache()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync("/no-such-page", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("text/html");
        ShouldBePrivateAndNoCache(response);
    }

    // The hook leaves a non-HTML response alone. The caching MapStaticAssets gives a deployed
    // asset is not visible here: in Development it disables caching.
    [Fact]
    public async Task Get_StaticAsset_IsNotMarkedPrivate()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync("/js/theme.js", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("text/javascript");
        (response.Headers.CacheControl?.Private ?? false).ShouldBeFalse();
    }

    // TestServer leaves the connection's local port at 0, so with a management port configured
    // every in-process request arrives on "the app port", and the health endpoint answers the
    // management-port restriction's bare 404, which status-code re-execution renders.
    [Fact]
    public async Task Get_HealthOnAppPortWithManagementPort_RendersNotFoundPage()
    {
        // Without a management port the endpoint answers here, so the 404 below is the
        // restriction's, not a missing endpoint.
        using (var unrestricted = CreateClient())
        {
            using var healthy = await unrestricted.GetAsync("/health", Cancellation);
            healthy.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        await using var withManagementPort = factory.WithWebHostBuilder(builder =>
            builder.UseSetting(ManagementPort.ConfigurationKey, "8081"));
        using var client = withManagementPort.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false,
        });

        using var response = await client.GetAsync("/health", Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        html.ShouldContain("Page not found");
        BootScriptNonce(html).ShouldBe(NonceFromHeader(response));
    }

    [Fact]
    public async Task Get_Page_BootScriptSetsMotionAttribute()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync("/", Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var script = Regex.Match(html, """<script\s+nonce="[^"]*"\s*>(?<body>.*?)</script>""", RegexOptions.Singleline);
        script.Success.ShouldBeTrue("the inline boot script is not in the page");
        var body = script.Groups["body"].Value;

        // The stored choice, else the OS preference, resolved to "reduce" or "full" on <html>.
        body.ShouldContain("localStorage.getItem(\"quant-motion\")");
        body.ShouldContain("matchMedia(\"(prefers-reduced-motion: reduce)\")");
        body.ShouldContain("\"reduce\"");
        body.ShouldContain("\"full\"");
        body.ShouldContain("setAttribute(\"data-motion\"");

        // The theme job is still there.
        body.ShouldContain("localStorage.getItem(\"quant-theme\")");
        body.ShouldContain("setAttribute(\"data-theme\"");

        // The module that wires the switcher loads by tag next to theme.js, under 'self'.
        Regex.IsMatch(html, """<script\s+type="module"\s+src="[^"]*js/motion(\.[^"/]+)?\.js"\s*>""")
            .ShouldBeTrue("js/motion.js is not loaded by the page");
        Regex.IsMatch(html, """<script\s+type="module"\s+src="[^"]*js/theme(\.[^"/]+)?\.js"\s*>""")
            .ShouldBeTrue("js/theme.js is not loaded by the page");
    }

    // ---------------------------------------------------------------------------------------
    // The LAB01 page (spec Q-006): static SSR around a prerendered WebAssembly island.
    // ---------------------------------------------------------------------------------------

    private const string DistributionsPath = "/labs/distributions";

    private const string Nnbsp = " ";

    // The group separator of a number in sans running text (DEC-183).
    private const string Nbsp = " ";

    private const string Lab01LabTypeName = "Kmg.Lumini.Quant.Web.Labs.Lab01Lab";

    // A component marker of the prerendered output: <!--Blazor:{...}-->.
    private static readonly Regex ComponentMarker = new("""<!--Blazor:(?<json>\{.*?\})-->""", RegexOptions.Compiled);

    private async Task<(HttpResponseMessage Response, string Html)> GetDistributions(HttpClient client, string query = "")
    {
        var response = await client.GetAsync(DistributionsPath + query, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (response, html);
    }

    // The start marker of the Lab01Lab island.
    private static Match IslandStart(string html) =>
        ComponentMarker.Matches(html)
            .Where(match => JsonDocument.Parse(match.Groups["json"].Value).RootElement
                .TryGetProperty("typeName", out var typeName) && typeName.GetString() == Lab01LabTypeName)
            .ToList()
            .ShouldHaveSingleItem("the page holds not exactly one Lab01Lab island marker");

    private static JsonElement IslandMarker(string html) =>
        JsonDocument.Parse(IslandStart(html).Groups["json"].Value).RootElement;

    // The island's prerendered HTML: between its start marker and the end marker of the same
    // prerender id.
    private static string IslandHtml(string html)
    {
        var start = IslandStart(html);
        var prerenderId = IslandMarker(html).GetProperty("prerenderId").GetString();
        prerenderId.ShouldNotBeNullOrEmpty();
        var end = html.IndexOf($"<!--Blazor:{{\"prerenderId\":\"{prerenderId}\"}}-->", start.Index + start.Length, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index, "the island's end marker is not in the page");
        return html[(start.Index + start.Length)..end];
    }

    private static string Text(string html) => WebUtility.HtmlDecode(html);

    // The opening tags of every element of a name.
    private static IReadOnlyList<string> Tags(string html, string name) =>
        Regex.Matches(html, $"""<{name}\b[^>]*>""").Select(match => match.Value).ToList();

    [Fact]
    public async Task Get_Distributions_RendersTitlePaperExplanationAndFormulasOnTheServer()
    {
        using var client = CreateClient();

        var (response, html) = await GetDistributions(client);
        using var _ = response;
        var text = Text(html);

        text.ShouldContain("<title>Distributions - Quant</title>");
        Regex.IsMatch(text, """<meta\s+name="description"\s+content="Draw a sample from a distribution and watch how it approaches the distribution's shape\."\s*/?>""")
            .ShouldBeTrue("the meta description is not in the page");
        Regex.IsMatch(html, @"<h1\b[^>]*>Distributions</h1>").ShouldBeTrue("the static h1 is not in the page");

        // Caveats are static, after the island.
        var island = IslandHtml(html);
        var after = Text(html[(html.IndexOf(island, StringComparison.Ordinal) + island.Length)..]);
        after.ShouldContain("Caveats");
        after.ShouldContain("A finite sample never matches the curve exactly.");
        after.ShouldContain("they are models, not descriptions of the world.");

        // The paper section in the island's prerender (spec Q-049, B1, E1): the heading, every
        // paragraph of the essay, the citation line.
        ShouldRenderPaperSection(island, En.Lab01.Paper);

        // What you see, Theory and Try this are in the island's prerender, in reading order
        // (WCAG 1.3.2): What you see, then Theory, then Try this.
        var islandText = Text(island);
        islandText.ShouldContain("The lab draws observations one at a time from the distribution you choose");
        var whatYouSee = island.IndexOf("id=\"lab01-whatyousee-heading\"", StringComparison.Ordinal);
        var theory = island.IndexOf("id=\"lab01-theory-heading\"", StringComparison.Ordinal);
        var tryThis = island.IndexOf("id=\"lab01-trythis-heading\"", StringComparison.Ordinal);
        whatYouSee.ShouldBeGreaterThan(island.IndexOf("aria-label=\"Playback\"", StringComparison.Ordinal));
        theory.ShouldBeGreaterThan(whatYouSee);
        tryThis.ShouldBeGreaterThan(theory);

        // Theory: the lead, the Normal text and its formulas as MathML.
        islandText.ShouldContain("Each observation is drawn independently from the same distribution.");
        islandText.ShouldContain("The bell curve: values cluster symmetrically around the mean μ");
        Regex.IsMatch(island, """<math xmlns="http://www.w3.org/1998/Math/MathML" display="block">""")
            .ShouldBeTrue("the density formula is not MathML in the server's HTML");
        Regex.Matches(island, """<math xmlns="http://www.w3.org/1998/Math/MathML" display="inline">""").Count
            .ShouldBe(2, "the mean and the variance formulas are not MathML in the server's HTML");
    }

    [Fact]
    public async Task Get_Distributions_PrerendersTheIslandAsWebAssemblyComponent()
    {
        using var client = CreateClient();

        var (response, html) = await GetDistributions(client);
        using var _ = response;

        var marker = IslandMarker(html);
        marker.GetProperty("type").GetString().ShouldBe("webassembly");
        marker.GetProperty("assembly").GetString().ShouldBe("Kmg.Lumini.Quant.Web");
        marker.GetProperty("prerenderId").GetString().ShouldNotBeNullOrEmpty();
        IslandHtml(html).ShouldContain("<svg");

        // The h1 stays static, outside the island.
        IslandHtml(html).ShouldNotContain("<h1");
    }

    [Fact]
    public async Task Get_Distributions_PrerendersReadyStateSvgWith40BarsAndEmptyReadouts()
    {
        using var client = CreateClient();

        var (response, html) = await GetDistributions(client);
        using var _ = response;
        var island = IslandHtml(html);
        var text = Text(island);

        // The chart: inline SVG on the fixed 800 x 400 plot, one rect per bin (40 by default), the
        // pdf as one dashed polyline, strokes that do not scale, no <style> element; its text is
        // HTML around the plot, never scaled with it (spec Q-008 task 7, DEC-40).
        var chart = Regex.Match(island, """<svg\b[^>]*\bviewBox="0 0 800 400"[^>]*>.*?</svg>""", RegexOptions.Singleline);
        chart.Success.ShouldBeTrue("the stage's SVG is not in the island");
        ShouldBeFullFormText(StageChart(island), "Density");
        Tags(chart.Value, "rect").Count.ShouldBe(40);
        Tags(chart.Value, "rect").ShouldAllBe(tag => tag.Contains("data-bar") && tag.Contains("height=\"0\""));
        var overlay = Tags(chart.Value, "polyline").ShouldHaveSingleItem();
        overlay.ShouldContain("stroke-dasharray=");
        Regex.Match(overlay, "points=\"(?<points>[^\"]*)\"").Groups["points"].Value.Split(' ').Length.ShouldBe(401);
        chart.Value.ShouldContain("vector-effect=\"non-scaling-stroke\"");
        Tags(island, "rect").Count.ShouldBe(40, "a rect outside the bars would break the bar count");
        Regex.IsMatch(html, @"<style\b").ShouldBeFalse("the page holds a <style> element");

        // The readouts: progress 0 of 5 000; the sample statistics undefined with their reasons.
        text.ShouldContain($"0 / 5{Nnbsp}000 observations");
        text.ShouldContain("Sample mean x̄");
        text.ShouldContain("Mean E[X]");
        Regex.Matches(text, "—").Count.ShouldBeGreaterThanOrEqualTo(7);
        text.ShouldContain("Needs at least 1 observation.");
        text.ShouldContain("Needs at least 2 observations.");
        text.ShouldContain($"Histogram of 0 / 5{Nbsp}000 observations from the Normal distribution");

        // The playback bar: the seed and the delayed loading status.
        text.ShouldContain("3f9a01c2");
        Regex.IsMatch(island, """<p\b[^>]*\brole="status"[^>]*\banimate-quant-appear\b[^>]*>\s*Loading the lab""")
            .ShouldBeTrue("the delayed loading status is not in the prerender");
    }

    [Fact]
    public async Task Get_Distributions_PrerendersControlsDisabled()
    {
        using var client = CreateClient();

        var (response, html) = await GetDistributions(client);
        using var _ = response;
        var island = IslandHtml(html);

        var controls = Tags(island, "button").Concat(Tags(island, "input")).Concat(Tags(island, "select")).ToList();
        controls.Count.ShouldBeGreaterThan(20);
        controls.Where(tag => !Regex.IsMatch(tag, @"\sdisabled[\s=>/]")).ShouldBeEmpty("a control is not disabled");

        // Every kind the spec names is there: Share, the segmented controls as radios, the
        // sliders with data-lab-param, the fields, the speed select and the scrubber.
        Regex.IsMatch(island, """<button\b[^>]*\baria-label="Share link"[^>]*>""").ShouldBeTrue("Share is not in the island");
        Regex.IsMatch(island, """<div\b[^>]*\brole="radiogroup"[^>]*\bdata-lab-choice="dist"[^>]*>""")
            .ShouldBeTrue("the distribution control is not a radio group");
        Tags(island, "button").Count(tag => tag.Contains("role=\"radio\"")).ShouldBe(7);
        Tags(island, "input").Where(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param="))
            .Select(tag => Regex.Match(tag, "data-lab-param=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(["mu", "sigma", "n", "bins"]);
        var sampleSize = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"n\""));
        sampleSize.ShouldContain("min=\"0\"");
        sampleSize.ShouldContain("max=\"15\"");
        Text(sampleSize).ShouldContain($"aria-valuetext=\"5{Nnbsp}000\"");
        Tags(island, "input").Count(tag => tag.Contains("type=\"text\"") && tag.Contains("aria-describedby=")).ShouldBe(4);
        Text(island).ShouldContain("Allowed range −10 to 10.");
        Tags(island, "select").ShouldHaveSingleItem();
        Tags(island, "input").Count(tag => tag.Contains("aria-label=\"Progress\"")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_Distributions_WithQuery_PrerendersThatState()
    {
        using var client = CreateClient();

        var (response, html) = await GetDistributions(client, "?dist=exp&lambda=2&n=200&t=150&s=00c0ffee");
        using var _ = response;
        var island = IslandHtml(html);
        var text = Text(island);

        // The Exponential is selected, its rate is shown, and the theory is its own.
        Regex.IsMatch(island, """<button\b[^>]*\brole="radio"[^>]*\baria-checked="true"[^>]*>\s*Exponential\s*</button>""")
            .ShouldBeTrue("the Exponential is not the checked distribution");
        Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"exp-rate\"")).ShouldContain("value=\"2\"");
        text.ShouldContain("The waiting time until the next event");
        text.ShouldContain("00c0ffee");

        // 150 of 200 observations: bars with height, defined sample statistics, the scrubber there.
        text.ShouldContain("150 / 200 observations");
        var scrubber = Tags(island, "input").Single(tag => tag.Contains("aria-label=\"Progress\""));
        scrubber.ShouldContain("max=\"200\"");
        scrubber.ShouldContain("value=\"150\"");
        Tags(island, "rect").Count.ShouldBe(40);
        Tags(island, "rect").ShouldContain(tag => !tag.Contains("height=\"0\""));
        text.ShouldNotContain("Needs at least 2 observations.");
        island.ShouldNotContain("data-notice=", Case.Sensitive, "a clean link shows a notice");
        Regex.IsMatch(island, """<div\b[^>]*\brole="status"[^>]*\baria-atomic="false"[^>]*\[grid-area:notices\][^>]*\bmt-0\b[^>]*>\s*</div>""")
            .ShouldBeTrue("the empty notices live region is not rendered");
    }

    [Fact]
    public async Task Get_Distributions_InvalidQuery_PrerendersTheNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetDistributions(client, "?mu=abc&s=xyz");
        using var _ = response;
        var island = IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        Text(notice.Groups["content"].Value)
            .ShouldContain("Some settings in this link were not valid, so their default values are used: Mean μ, Seed.");
        notice.Groups["content"].Value.ShouldContain("aria-label=\"Dismiss notice\"");

        // The defaults are used.
        Text(island).ShouldContain("3f9a01c2");
    }

    [Fact]
    public async Task Get_Distributions_HasNoscriptNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetDistributions(client);
        using var _ = response;

        var noscript = Regex.Match(html, @"<noscript\b[^>]*>(?<content>.*?)</noscript>", RegexOptions.Singleline);
        noscript.Success.ShouldBeTrue("the page has no <noscript>");
        Text(noscript.Groups["content"].Value)
            .ShouldContain("The interactive lab needs JavaScript. Without it you see this view as a still picture.");
        IslandHtml(html).ShouldNotContain("<noscript");
    }

    [Fact]
    public async Task Get_Distributions_CarriesNonceNoindexAndNoSetCookie()
    {
        using var client = CreateClient();

        var (response, html) = await GetDistributions(client, "?dist=binom&m=30&p=0.4&t=10");
        using var _ = response;

        BootScriptNonce(html).ShouldBe(NonceFromHeader(response));
        Regex.IsMatch(html, """<meta\s+name="robots"\s+content="noindex"\s*/?>""")
            .ShouldBeTrue("the robots noindex meta is not in the page");
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        ShouldBePrivateAndNoCache(response);
    }

    [Fact]
    public void Endpoints_NoNonComponentEndpoint_TakesAReservedPath()
    {
        var endpoints = RouteEndpoints();
        var constraintResolver = factory.Services.GetRequiredService<IInlineConstraintResolver>();

        var offenders =
            from endpoint in endpoints.Where(endpoint => !IsComponentEndpoint(endpoint))
            from path in ReservedPaths
            where Matches(endpoint.RoutePattern, path, constraintResolver)
            select $"{endpoint.DisplayName} ('{endpoint.RoutePattern.RawText}') takes {path}";

        offenders.ShouldBeEmpty();
    }

    // Whether the pattern takes the path: the template matches and every route constraint
    // accepts the values (the static-file fallback's {**path:file} takes only file-like paths).
    // A parameter policy that is not a route constraint is ignored, which errs towards
    // reporting an endpoint rather than missing one.
    private static bool Matches(RoutePattern pattern, string path, IInlineConstraintResolver constraintResolver)
    {
        var values = new RouteValueDictionary();
        var matcher = new TemplateMatcher(new RouteTemplate(pattern), new RouteValueDictionary(pattern.Defaults));
        if (!matcher.TryMatch(new PathString(path), values))
        {
            return false;
        }

        var httpContext = new DefaultHttpContext();
        foreach (var (parameterName, policies) in pattern.ParameterPolicies)
        {
            foreach (var policy in policies)
            {
                var constraint = policy.ParameterPolicy as IRouteConstraint
                    ?? (policy.Content is null ? null : constraintResolver.ResolveConstraint(policy.Content));
                if (constraint is not null
                    && !constraint.Match(httpContext, null, parameterName, values, RouteDirection.IncomingRequest))
                {
                    return false;
                }
            }
        }

        return true;
    }
}
