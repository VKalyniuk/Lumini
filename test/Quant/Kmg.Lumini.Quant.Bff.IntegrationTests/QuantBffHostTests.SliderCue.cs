using System.Text.RegularExpressions;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The sliders' boundary cue in the prerender (spec Q-025, F04, DEC-187): an always-present, empty
// polite live region per slider, never hidden, and not named by the range input while empty.
public partial class QuantBffHostTests
{
    [Fact]
    public async Task Get_Distributions_SliderCueRegionPresentAndEmpty()
    {
        using var client = CreateClient();

        var (response, html) = await GetDistributions(client);
        using var _ = response;
        var island = IslandHtml(html);

        foreach (var parameter in new[] { "mu", "sigma", "n", "bins" })
        {
            var cue = Regex.Matches(island, $"""<p id="lab01-{parameter}-cue"(?<attributes>[^>]*)>(?<text>[^<]*)</p>""")
                .ShouldHaveSingleItem($"the cue region of {parameter} is not in the island");
            cue.Groups["attributes"].Value.ShouldContain("aria-live=\"polite\"");
            cue.Groups["attributes"].Value.ShouldNotContain("hidden");
            cue.Groups["text"].Value.ShouldBeEmpty();

            Tags(island, "input").Single(tag => tag.Contains($"id=\"lab01-{parameter}-range\""))
                .ShouldNotContain("-cue");
        }
    }
}
