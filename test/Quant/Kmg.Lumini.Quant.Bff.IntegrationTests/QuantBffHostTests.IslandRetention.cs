using System.Net;
using System.Text.RegularExpressions;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The lab island's retention on same-page navigation (spec Q-053, F1): each lab page gives its island
// a constant key, so the marker's component key is the same for every query and the enhanced
// navigation keeps the island instead of replacing it.
public partial class QuantBffHostTests
{
    private static readonly Regex IslandKey = new(
        "\"formattedComponentKey\":\"([^\"]*)\"", RegexOptions.CultureInvariant);

    private static readonly Regex PerRequestValue = new(
        "\"prerenderId\":\"[^\"]*\"|nonce=\"[^\"]*\"", RegexOptions.CultureInvariant);

    // What the framework itself leaves out of a document answered to an enhanced navigation, which
    // the browser does not use there: the runtime preload link and the initializers comment.
    private static readonly Regex FrameworkOnlyInFullLoad = new(
        "<link href=\"_framework/dotnet[^>]*rel=\"preload\"[^>]*/>|<!--Blazor-Web-Initializers:[^>]*-->", RegexOptions.CultureInvariant);

    [Theory]
    [MemberData(nameof(LabRoutes))]
    public async Task Get_EveryLab_IslandMarkerHasConstantComponentKey(string lab, string route)
    {
        var first = IslandKeys(await GetLabPage(route + "?seed=7"));
        var second = IslandKeys(await GetLabPage(route + "?seed=9"));
        var none = IslandKeys(await GetLabPage(route));

        first.ShouldNotBeEmpty($"{lab} has no island marker");
        first.ShouldAllBe(key => key.Length > 0, $"{lab}'s island has no component key");
        second.ShouldBe(first);
        none.ShouldBe(first);
    }

    [Theory]
    [MemberData(nameof(LabRoutes))]
    public async Task Get_EveryLab_EnhancedNavigationAccept_SameHtml(string lab, string route)
    {
        var plain = await GetLabPage(route);

        using var client = CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
        request.Headers.TryAddWithoutValidation("Accept", "text/html; blazor-enhanced-nav=on");
        using var response = await client.SendAsync(request, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var enhanced = await response.Content.ReadAsStringAsync(Cancellation);

        MaskPerRequestValues(enhanced).ShouldBe(MaskPerRequestValues(plain), $"{lab} differs for an enhanced navigation");
    }

    private static string[] IslandKeys(string html) =>
        IslandKey.Matches(html).Select(match => match.Groups[1].Value).ToArray();

    private static string MaskPerRequestValues(string html) =>
        FrameworkOnlyInFullLoad.Replace(PerRequestValue.Replace(html, "-"), "").ReplaceLineEndings("\n").Trim();
}
