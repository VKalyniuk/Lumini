using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The readout explanations of LAB01-LAB05 (spec Q-025, F03, F16, F17; DEC-185, DEC-186): every
// readout name and every "—" is a LabTip - a focusable trigger described by its tooltip -, LAB02's
// theory cell beside Inside the band shows "—" with its reason under Cauchy, and LAB03's range
// counts carry LAB01's arrows.
public partial class QuantBffHostTests
{
    private static readonly Regex TipTrigger = new(
        """<span\b(?<attributes>[^>]*\bdata-tip\b[^>]*)>""", RegexOptions.Compiled);

    private static readonly Regex Tooltip = new(
        """<span\b(?<attributes>[^>]*\brole="tooltip"[^>]*)><span\b[^>]*>(?<tip>[^<]*)</span>""", RegexOptions.Compiled);

    // Every tooltip of the page by id, with its text.
    private static Dictionary<string, string> Tooltips(string html) =>
        Tooltip.Matches(html).ToDictionary(
            match => Attribute(match.Groups["attributes"].Value, "id"),
            match => Text(match.Groups["tip"].Value));

    // The attributes of every LabTip trigger of the page.
    private static IReadOnlyList<string> TipTriggers(string html) =>
        TipTrigger.Matches(html).Select(match => match.Groups["attributes"].Value).ToList();

    // The phone strip of a readouts card: the dl that stands first below 768 px.
    private static readonly Regex PhoneStrip = new(
        """<dl\b[^>]*\bclass="relative mt-2 hidden[^"]*"[^>]*>(?<content>.*?)</dl>""", RegexOptions.Compiled | RegexOptions.Singleline);

    // The full card's name triggers of a lab (labNN): every name tip but the phone strip's.
    private static IReadOnlyList<string> FullCardNames(string html, string lab) =>
        TipTriggers(html)
            .Where(trigger => Attribute(trigger, "aria-describedby") is var id
                && id.StartsWith(lab + "-name-tip-", StringComparison.Ordinal)
                && !id.EndsWith("-strip", StringComparison.Ordinal))
            .ToList();

    // Every name in the phone strip of a lab (labNN) is a LabTip (review UX-2, DEC-186): a
    // focusable trigger described by its own "-strip" tooltip, whose text is the full card's tip
    // for the same name - for a sample | theory pair ("sample+theory"), both tips, sample first,
    // joined by a space; expected lists the names' keys in order.
    private static void ShouldMakeEveryStripNameATip(string html, string lab, params string[] expected)
    {
        var strip = PhoneStrip.Match(html);
        strip.Success.ShouldBeTrue($"{lab} has no phone strip");
        var tooltips = Tooltips(html);
        var names = Regex.Matches(strip.Groups["content"].Value, """<dt\b[^>]*>(?<name>.*?)</dt>""", RegexOptions.Singleline)
            .Select(match => TipTrigger.Match(match.Groups["name"].Value))
            .ToList();
        names.Count.ShouldBe(expected.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            names[i].Success.ShouldBeTrue($"the strip name {i} of {lab} is not a tip");
            var trigger = names[i].Groups["attributes"].Value;
            var keys = expected[i].Split('+');
            var id = Attribute(trigger, "aria-describedby");
            id.ShouldBe($"{lab}-name-tip-{keys[0]}-strip");
            Attribute(trigger, "tabindex").ShouldBe("0");
            Attribute(trigger, "class").ShouldContain("decoration-dotted");
            Attribute(trigger, "class").ShouldContain("cursor-help");
            Attribute(trigger, "class").ShouldNotContain("relative");
            tooltips.ShouldContainKey(id);
            tooltips[id].ShouldBe(string.Join(' ', keys.Select(key => tooltips[$"{lab}-name-tip-{key}"])));
        }
    }

    // Every role="tooltip" has an id that a tabindex="0" element names in aria-describedby, and
    // is hidden from assistive technology, so it is read once, as the description, and not
    // again as part of the trigger's name (review UX-1).
    private static void ShouldNameEveryTooltipByAFocusableTrigger(string html)
    {
        var tooltips = Tags(html, "span").Where(tag => tag.Contains("role=\"tooltip\"")).ToList();
        tooltips.ShouldNotBeEmpty("the page has no tooltip");
        var described = Regex.Matches(html, """<\w+\b[^>]*>""")
            .Select(match => match.Value)
            .Where(tag => Attribute(tag, "tabindex") == "0")
            .SelectMany(tag => Attribute(tag, "aria-describedby").Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToHashSet(StringComparer.Ordinal);
        foreach (var tooltip in tooltips)
        {
            var id = Attribute(tooltip, "id");
            id.ShouldNotBeNullOrEmpty($"a tooltip has no id: {tooltip}");
            Attribute(tooltip, "aria-hidden").ShouldBe("true", $"the tooltip '{id}' is in its trigger's accessible name");
            described.ShouldContain(id, $"no focusable element is described by the tooltip '{id}'");
        }
    }

    [Fact]
    public async Task Get_Distributions_ReadoutNamesFocusableAndDescribed()
    {
        using var client = CreateClient();

        var (response, html) = await GetDistributions(client);
        using var _ = response;
        var tooltips = Tooltips(html);

        // Eleven names in the full card, each a focusable trigger described by its own tooltip,
        // under a dotted underline and the help cursor.
        var names = FullCardNames(html, "lab01");
        names.Count.ShouldBe(11);
        foreach (var name in names)
        {
            Attribute(name, "tabindex").ShouldBe("0");
            Attribute(name, "class").ShouldContain("underline");
            Attribute(name, "class").ShouldContain("decoration-dotted");
            Attribute(name, "class").ShouldContain("cursor-help");
            tooltips.ShouldContainKey(Attribute(name, "aria-describedby"));
        }

        names.Select(name => Attribute(name, "aria-describedby")).Distinct().Count().ShouldBe(11);
        tooltips["lab01-name-tip-samplemean"].ShouldBe(En.Lab01.SampleMeanTooltip);
        tooltips["lab01-name-tip-belowprobability"].ShouldBe(En.Lab01.ProbabilityBelowRangeTooltip);

        // The tooltip shows on hover and on focus, and hides while dismissed by Escape.
        var tooltip = Tags(html, "span").First(tag => Attribute(tag, "id") == "lab01-name-tip-mean");
        Attribute(tooltip, "class").ShouldContain("group-hover/tip:visible");
        Attribute(tooltip, "class").ShouldContain("group-focus/tip:visible");
        Attribute(tooltip, "class").ShouldContain("group-data-[tip-dismissed]/tip:invisible!");
        ShouldNameEveryTooltipByAFocusableTrigger(html);
    }

    [Fact]
    public async Task Get_Distributions_TooltipsHiddenFromTriggerName()
    {
        using var client = CreateClient();

        var (response, html) = await GetDistributions(client);
        using var _ = response;

        // The tooltip sits inside its trigger; hidden, it stays out of the trigger's name.
        var tooltip = Tags(html, "span").First(tag => Attribute(tag, "id") == "lab01-name-tip-samplemean");
        Attribute(tooltip, "role").ShouldBe("tooltip");
        Attribute(tooltip, "aria-hidden").ShouldBe("true");
        TipTriggers(html).Single(trigger => Attribute(trigger, "aria-describedby") == "lab01-name-tip-samplemean")
            .ShouldNotContain("aria-hidden");
    }

    [Fact]
    public async Task Get_Labs_PhoneStripNamesAreTips()
    {
        using var client = CreateClient();

        var (response01, html01) = await GetDistributions(client);
        using (response01)
        {
            ShouldMakeEveryStripNameATip(html01, "lab01", "progress", "samplemean+mean", "samplevariance+variance");
        }

        var (response02, html02) = await GetLawOfLargeNumbers(client, "?dist=normal&t=100");
        using (response02)
        {
            ShouldMakeEveryStripNameATip(html02, "lab02", "progress", "runningmean+mean", "error+standarderror");
        }

        var (response03, html03) = await GetCentralLimitTheorem(client);
        using (response03)
        {
            ShouldMakeEveryStripNameATip(html03, "lab03", "replicates", "standarddeviation+standarddeviationtheory", "skewness+skewnesstheory");
        }

        var (response04, html04) = await GetEstimationAndConfidenceIntervals(client);
        using (response04)
        {
            ShouldMakeEveryStripNameATip(html04, "lab04", "replicates", "coverage+theoreticalcoverage", "meanwidth+expectedwidth");
        }

        var (response05, html05) = await GetHypothesisTests(client);
        using (response05)
        {
            ShouldMakeEveryStripNameATip(html05, "lab05", "replicates", "rejectionrate+expectedrejectionrate", "familyrate+expectedfamilyrate");
        }
    }

    // LAB06 and LAB07 (spec Q-026, Outcome 1): every full card name is a LabTip with its own
    // tooltip, and every phone strip name too, a pair's carrying both tips.
    [Fact]
    public async Task Get_RandomWalks_ReadoutNamesAreTips()
    {
        using var client = CreateClient();

        var (response, html) = await GetRandomWalks(client);
        using var _ = response;
        var tooltips = Tooltips(html);

        var ids = FullCardNames(html, "lab06").Select(name => Attribute(name, "aria-describedby")).ToList();
        ids.ShouldBe(
        [
            "lab06-name-tip-steps",
            "lab06-name-tip-meanposition", "lab06-name-tip-expectedposition",
            "lab06-name-tip-varianceofpositions", "lab06-name-tip-positionvariance",
            "lab06-name-tip-shareabovezero", "lab06-name-tip-positiveprobability",
        ]);
        tooltips["lab06-name-tip-steps"].ShouldBe(En.Lab06.StepsTooltip);
        tooltips["lab06-name-tip-positiveprobability"].ShouldBe(En.Lab06.PositiveProbabilityTooltip);
        ShouldMakeEveryStripNameATip(html, "lab06", "steps", "meanposition+expectedposition", "shareabovezero+positiveprobability");
        ShouldNameEveryTooltipByAFocusableTrigger(html);
    }

    [Fact]
    public async Task Get_MonteCarlo_ReadoutNamesAreTips()
    {
        using var client = CreateClient();

        var (response, html) = await GetMonteCarlo(client);
        using var _ = response;
        var tooltips = Tooltips(html);

        var ids = FullCardNames(html, "lab07").Select(name => Attribute(name, "aria-describedby")).ToList();
        ids.Where(id => id != "lab07-name-tip-hits").ShouldBe(
        [
            "lab07-name-tip-points",
            "lab07-name-tip-estimate", "lab07-name-tip-pi",
            "lab07-name-tip-error", "lab07-name-tip-standarderror",
            "lab07-name-tip-spread", "lab07-name-tip-spreadtheory",
        ]);
        tooltips["lab07-name-tip-points"].ShouldBe(En.Lab07.PointsTooltip);
        tooltips["lab07-name-tip-pi"].ShouldBe(En.Lab07.PiTooltip);
        ShouldMakeEveryStripNameATip(html, "lab07", "points", "estimate+pi", "spread+spreadtheory");
        ShouldNameEveryTooltipByAFocusableTrigger(html);
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_EveryTooltipNamedByAFocusableTrigger()
    {
        using var client = CreateClient();

        // Cauchy: names and several "—", the theory cell's among them.
        var (response, html) = await GetLawOfLargeNumbers(client, "?dist=cauchy&t=100");
        using var _ = response;

        ShouldNameEveryTooltipByAFocusableTrigger(html);
        FullCardNames(html, "lab02").Count.ShouldBe(6);
    }

    [Fact]
    public async Task Get_CentralLimitTheorem_EveryTooltipNamedByAFocusableTrigger()
    {
        using var client = CreateClient();

        var (response, html) = await GetCentralLimitTheorem(client);
        using var _ = response;

        ShouldNameEveryTooltipByAFocusableTrigger(html);
        FullCardNames(html, "lab03").Count.ShouldBe(11);
    }

    [Fact]
    public async Task Get_EstimationAndConfidenceIntervals_EveryTooltipNamedByAFocusableTrigger()
    {
        using var client = CreateClient();

        var (response, html) = await GetEstimationAndConfidenceIntervals(client);
        using var _ = response;

        ShouldNameEveryTooltipByAFocusableTrigger(html);
        FullCardNames(html, "lab04").Count.ShouldBe(9);
    }

    [Fact]
    public async Task Get_HypothesisTests_EveryTooltipNamedByAFocusableTrigger()
    {
        using var client = CreateClient();

        var (response, html) = await GetHypothesisTests(client);
        using var _ = response;

        ShouldNameEveryTooltipByAFocusableTrigger(html);
        FullCardNames(html, "lab05").Count.ShouldBe(6);
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_CauchyLink_TheoryCellShowsDashWithReason()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client, "?dist=cauchy&t=100");
        using var _ = response;
        var island = Lab02IslandHtml(html);

        var cell = Lab02Readout(island, "insidebandtarget");
        cell.ShouldStartWith("—");
        cell.ShouldNotContain(Lab02Text.InsideBandTarget);
        Tooltips(island)["lab02-readout-tip-insidebandtarget"].ShouldBe("Undefined - LLN does not apply.");
        TipTriggers(island)
            .Count(trigger => Attribute(trigger, "aria-describedby") == "lab02-readout-tip-insidebandtarget" && Attribute(trigger, "tabindex") == "0")
            .ShouldBe(1);
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_NormalLink_TheoryCellShowsTarget()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client, "?dist=normal&t=100");
        using var _ = response;
        var island = Lab02IslandHtml(html);

        Lab02Readout(island, "insidebandtarget").ShouldBe(Lab02Text.InsideBandTarget);
        island.ShouldNotContain("lab02-readout-tip-insidebandtarget");
    }

    [Fact]
    public async Task Get_CentralLimitTheorem_RangeCountsCarryArrows()
    {
        using var client = CreateClient();

        var (response, html) = await GetCentralLimitTheorem(client);
        using var _ = response;
        var island = Lab03IslandHtml(html);

        // LAB01's arrows, hidden from assistive technology, around the names (F17).
        var below = Regex.Match(island, """<span\b[^>]*\baria-describedby="lab03-name-tip-belowrange"[^>]*>(?<content>.*?)<span\b[^>]*\brole="tooltip""", RegexOptions.Singleline);
        below.Success.ShouldBeTrue("the Below range name is not in the island");
        Text(below.Groups["content"].Value).ShouldContain("<span aria-hidden=\"true\">◂ </span>" + En.Lab03.BelowRange);

        var above = Regex.Match(island, """<span\b[^>]*\baria-describedby="lab03-name-tip-aboverange"[^>]*>(?<content>.*?)<span\b[^>]*\brole="tooltip""", RegexOptions.Singleline);
        above.Success.ShouldBeTrue("the Above range name is not in the island");
        Text(above.Groups["content"].Value).ShouldContain(En.Lab03.AboveRange + "<span aria-hidden=\"true\"> ▸</span>");
    }
}
