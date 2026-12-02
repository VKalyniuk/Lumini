using System.Reflection;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// LAB11's copy (spec Q-038, "Q-038 - LAB11 page copy"): the paper header, LAB11-4's local and
// implied labelled apart, rule 7's notation (no underscore symbol outside the MathML formulas) and
// no " - " prose dash, the invalid reasons, the Q-010 rule that presets and Try this promise no
// exact outcome, the summary and the announcement.
public class Lab11TextTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // The group separator of a number in sans running text (DEC-183).
    private const string Nbsp = " ";

    private static readonly string[] Hedges = ["about", "roughly", "close to", "≈"];

    // A value that is a setting, not a predicted outcome: try-flat-control's 20 %,
    // try-implied-flatter's T* 0.5, try-noise's 0.01, try-term's 0.4 and the factor 1 + 0.4·T it
    // defines at T = 2.
    private static readonly string[] Settings = ["20 %", "0.5", "0.01", "0.4", "1.8"];

    private static readonly string[] TryThisIds =
        ["try-flat-control", "try-implied-flatter", "try-noise", "try-smoothing", "try-term"];

    [Fact]
    public void Caveats_ImpliedSurface_IsThirdOfSix()
    {
        En.Lab11.Caveats.Count.ShouldBe(6);
        En.Lab11.Caveats[2].ShouldStartWith("The implied volatility is found by inverting each price.");
        En.Lab11.Caveats[3].ShouldStartWith("Hatched cells are not filled in");
    }

    [Fact]
    public void LargestErrorTooltip_ExplainsHatchedCells()
    {
        En.Lab11.LargestErrorTooltip.ShouldEndWith(
            "Hatched cells do not count, so the number can grow when cells become valid again.");
    }

    [Fact]
    public void PaperParagraphs_LengthsAndCount_AreWithinTheEssayBudget()
    {
        // E2 (DEC-419): two to three paragraphs of 70-130 words each, 220-330 words in all.
        var words = En.Lab11.PaperParagraphs
            .Select(paragraph => paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length)
            .ToList();

        words.Count.ShouldBeInRange(2, 3);
        words.ShouldAllBe(count => count >= 70 && count <= 130);
        words.Sum().ShouldBeInRange(220, 330);
    }

    [Fact]
    public void PaperParagraphs_HoldNoAddress()
    {
        // E3: the essay names no address; the citation under it is plain text (DEC-418).
        foreach (var paragraph in En.Lab11.PaperParagraphs)
        {
            paragraph.ShouldNotContain("http", Case.Insensitive);
            paragraph.ShouldNotContain("www.", Case.Insensitive);
            paragraph.ShouldNotContain("doi", Case.Insensitive);
        }
    }

    [Fact]
    public void Paper_IsYearParagraphsAndCitation()
    {
        var paper = En.Lab11.Paper;

        paper.Year.ShouldBe(1994);
        paper.Citation.ShouldBe(AboutText.References[3]);
        paper.Citation.ShouldStartWith("B. Dupire, ");
        paper.Paragraphs.ShouldBeSameAs(En.Lab11.PaperParagraphs);
        paper.Paragraphs.ShouldBe(
        [
            "Until October 1987 the volatilities implied by index option prices were roughly the same at every strike, "
            + "as Black–Scholes assumes. After the crash they were not: options that protect against a fall, at low "
            + "strikes, became dearer, and the implied volatility took the shape of a smile tilted towards low "
            + "strikes. A trader could still quote each option with a volatility of its own, but that is a different "
            + "model for every strike, and it says nothing consistent about options whose value depends on the whole "
            + "path of the price.",
            "Douglas Breeden and Robert Litzenberger had shown in 1978 that call prices across strikes reveal the "
            + "market's distribution of the price at each maturity. In \"Pricing with a smile\", published in Risk in "
            + "January 1994, Bruno Dupire went further: if calls are known for every strike and maturity, exactly one "
            + "diffusion whose volatility depends only on time and the price reproduces all of them, and a formula in "
            + "the prices' derivatives by maturity and strike recovers it. The same year Emanuel Derman and Iraj "
            + "Kani, and separately Mark Rubinstein, built tree versions of the idea.",
            "Local volatility became a standard way to price exotic equity options consistently with listed ones. Its "
            + "limits are known too: the smile it predicts for later dates moves the wrong way when the price moves, "
            + "which led to stochastic and mixed local-stochastic volatility models, and the formula divides by a "
            + "second derivative, so noise in the quotes is amplified. The lab samples prices from a known surface, "
            + "adds noise if asked, and marks the cells where the recovered volatility cannot be trusted.",
        ]);

        En.Catalogue.Lab11Title.ShouldBe("Dupire and local volatility");
        En.Lab11.Description.ShouldBe(
            "Turn a whole surface of option prices back into a volatility that depends on time and price, as Dupire "
            + "showed in 1994, and watch a little quote noise break the second derivative it needs.");
        En.Catalogue.Lab11Question.ShouldBe(
            "How can a whole surface of option prices be turned back into a volatility that depends on time and price, "
            + "and why is that fragile?");
    }

    [Fact]
    public void LocalAndImplied_AreLabelledApart()
    {
        // LAB11-4: the true local, the implied and the recovered volatilities never share a name.
        var headings = Enum.GetValues<Lab11Surface>().Select(En.Lab11.SurfaceHeading).ToList();
        headings.ShouldBe(
        [
            "True local volatility", "Call prices", "Implied volatility", "Recovered local volatility",
            "Error of the recovered local volatility",
        ]);
        headings.ShouldBeUnique();
        En.Lab11.SurfaceHeading(Lab11Surface.Implied).ShouldNotContain("local");
        En.Lab11.SurfaceHeading(Lab11Surface.Local).ShouldNotContain("implied", Case.Insensitive);

        string[] endLabels = [En.Lab11.SliceTrueLocalLabel, En.Lab11.SliceRecoveredLabel, En.Lab11.SliceImpliedLabel];
        endLabels.ShouldBe(["true local", "recovered", "implied"]);
        endLabels.ShouldBeUnique();

        string[] legend = [En.Lab11.LegendTrueLocal, En.Lab11.LegendRecovered, En.Lab11.LegendImplied];
        legend.ShouldBe(
            ["True local volatility (dashed)", "Recovered local volatility (dots)", "Implied volatility (line)"]);
        En.Lab11.LegendImplied.ShouldNotContain("local");

        string[] readouts = [En.Lab11.TrueLocal, En.Lab11.Implied, En.Lab11.Recovered];
        readouts.ShouldBe(["True local", "Implied", "Recovered"]);

        // The Theory says why they are drawn apart; the formulas name them with their own symbols.
        En.Lab11.TheoryImpliedFlatter.ShouldBe(
            "Implied volatility is roughly an average of local volatility along the paths that matter for one option, "
            + "so its smile is flatter than the local one: near the money and at short maturities, about half the "
            + "slope. That is why the two are drawn as different lines and never mixed up.");
        En.Formulas.Lab11Theory.ShouldBe(
            [En.Formulas.Lab11Family, En.Formulas.Lab11Forward, En.Formulas.Lab11Dupire, En.Formulas.Lab11Implied]);
        En.Formulas.Lab11Theory.ShouldAllBe(f => En.Formulas.All.Contains(f));
        En.Formulas.Lab11Family.Value.ShouldContain("<mtext>loc</mtext>");
        En.Formulas.Lab11Implied.Value.ShouldContain("<mtext>imp</mtext>");
        En.Formulas.Lab11Implied.Value.ShouldNotContain("<mtext>loc</mtext>", Case.Sensitive);

        // The legend groups, the accessible names and the selector.
        En.Lab11.LegendHeatmapGroup.ShouldBe("Heatmap");
        En.Lab11.LegendSliceGroup.ShouldBe("Slice");
        En.Lab11.LegendColourScale.ShouldBe("Colour scale");
        En.Lab11.LegendInvalid.ShouldBe("Invalid (hatched)");
        En.Lab11.LegendMarker.ShouldBe("T* (line)");
        En.Lab11.StageChartLabel.ShouldBe("Heatmap of the selected surface over strike and maturity");
        En.Lab11.SliceChartLabel.ShouldBe("True local, recovered and implied volatility at one maturity");
        En.Lab11.CanvasLabel.ShouldBe("Volatility surfaces and a slice");
        En.Lab11.SurfaceGroupLabel.ShouldBe("Surface");
    }

    [Fact]
    public void Notation_NoUnderscoreSymbolsOutsideFormulas()
    {
        // Rule 7: sigma_loc, sigma_imp and the recovered sigma-hat appear only in the MathML formulas;
        // every other text names them in words.
        foreach (var text in Copy())
        {
            text.Contains('_', StringComparison.Ordinal).ShouldBeFalse(text);
            text.Contains("σ̂", StringComparison.Ordinal).ShouldBeFalse(text);
            text.Contains("σₗ", StringComparison.Ordinal).ShouldBeFalse(text);
            text.Contains("σᵢ", StringComparison.Ordinal).ShouldBeFalse(text);
            Regex.IsMatch(text, @"σ\s*(loc|imp)").ShouldBeFalse(text);
        }

        // The words the copy uses instead.
        En.Lab11.WhatYouSee.ShouldContain("the true local volatility, the recovered one and the implied volatility");
        En.Lab11.SliceChartLabel.ShouldContain("True local, recovered and implied volatility");

        // The formulas carry the symbols, with real subscripts, not underscores.
        foreach (var formula in En.Formulas.Lab11Theory)
        {
            formula.Value.ShouldNotContain("_");
        }

        En.Formulas.Lab11Dupire.Value.ShouldContain("<msubsup><mi>σ</mi><mtext>loc</mtext><mn>2</mn></msubsup>");
    }

    [Fact]
    public void Copy_HasNoSpacedHyphenProseDash()
    {
        // Rule 7: the copy uses colons and commas, never " - " as a prose dash, and no "—", which
        // NumberFormat writes only for an undefined readout.
        var copy = Copy();

        copy.Count.ShouldBeGreaterThan(100);
        foreach (var text in copy)
        {
            text.Contains(" - ", StringComparison.Ordinal).ShouldBeFalse(text);
            text.Contains('—', StringComparison.Ordinal).ShouldBeFalse(text);
        }
    }

    [Fact]
    public void InvalidReasons_AreVerbatim()
    {
        // The copy's *Tooltip*: one reason per status, in the engine's rule order.
        En.Lab11.InvalidReason(Lab11CellStatus.Edge).ShouldBe("on the edge of the grid");
        En.Lab11.InvalidReason(Lab11CellStatus.LowConvexity).ShouldBe("too little convexity");
        En.Lab11.InvalidReason(Lab11CellStatus.NegativeCalendar).ShouldBe("price falls with maturity");
        En.Lab11.InvalidReason(Lab11CellStatus.NotFinite).ShouldBe("not a number");
        En.Lab11.InvalidReason(Lab11CellStatus.Negative).ShouldBe("negative variance");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab11.InvalidReason(Lab11CellStatus.Valid));

        En.Lab11.Invalid(Lab11CellStatus.LowConvexity).ShouldBe("Invalid: too little convexity");
        En.Lab11.InvalidTemplate.ShouldBe("Invalid: {0}");
        En.Lab11.TooltipUndefinedImplied.ShouldBe("Undefined: no implied volatility at this price");

        // The undefined readouts (the copy's *Undefined*).
        En.Lab11.ForUndefined(new NoValidCell()).ShouldBe("No valid cell.");
        En.Lab11.NoImpliedVolatilityReason.ShouldBe("No implied volatility at this price.");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab11.ForUndefined(new NoFiniteMean()));
        Should.Throw<ArgumentNullException>(() => En.Lab11.ForUndefined(null!));

        // The tooltip's lines.
        En.Lab11.TooltipPositionTemplate.ShouldBe("T = {0} years · K = {1}");
        En.Lab11.TooltipValueTemplate(Lab11Surface.Recovered).ShouldBe("Recovered local volatility {0} %");
        En.Lab11.TooltipValueTemplate(Lab11Surface.Error).ShouldBe("Error of the recovered local volatility {0} %");
        En.Lab11.TooltipValueTemplate(Lab11Surface.Price).ShouldBe("Quote C {0}");
        En.Lab11.TooltipValueTemplate(Lab11Surface.Local).ShouldBe("True local volatility {0} %");
        En.Lab11.TooltipValueTemplate(Lab11Surface.Implied).ShouldBe("Implied volatility {0} %");

        // The caption row: invalid on Recovered and Error, undefined on Implied, empty otherwise.
        En.Lab11.Caption(Lab11Surface.Recovered, 312).ShouldBe("312 of 2" + Nbsp + "550 cells invalid (hatched)");
        En.Lab11.Caption(Lab11Surface.Error, 1_204).ShouldBe("1" + Nbsp + "204 of 2" + Nbsp + "550 cells invalid (hatched)");
        En.Lab11.Caption(Lab11Surface.Implied, 7).ShouldBe("7 of 2" + Nbsp + "550 cells undefined (hatched)");
        En.Lab11.Caption(Lab11Surface.Local, 0).ShouldBeNull();
        En.Lab11.Caption(Lab11Surface.Price, 0).ShouldBeNull();

        // The scale titles, end ticks, marker and slice heading.
        Enum.GetValues<Lab11Surface>().Select(En.Lab11.ScaleTitle).ShouldBe(
            ["Volatility (%)", "Call price", "Volatility (%)", "Volatility (%)", "Absolute error (%)"]);
        En.Lab11.AtMost("15").ShouldBe("≤ 15");
        En.Lab11.AtLeast("25").ShouldBe("≥ 25");
        En.Lab11.Marker(0.5).ShouldBe("T* = 0.50");
        En.Lab11.SliceHeading(1.98).ShouldBe("Slice at T* = 1.98 years");
        En.Lab11.HeatmapAxisX.ShouldBe("Strike K");
        En.Lab11.HeatmapAxisY.ShouldBe("Maturity T (years)");
        En.Lab11.SliceAxisY.ShouldBe("Volatility (%)");

        // The checks.
        En.Lab11.ChecksHeading.ShouldBe("No-arbitrage checks on the quotes");
        string[] rows = [En.Lab11.WithinBounds, En.Lab11.FallsWithStrike, En.Lab11.ConvexInStrike, En.Lab11.RisesWithMaturity];
        rows.ShouldBe(["Within bounds", "Falls with strike", "Convex in strike", "Rises with maturity"]);
        string[] formulas =
        [
            Lab11Text.WithinBoundsFormula, Lab11Text.FallsWithStrikeFormula, Lab11Text.ConvexInStrikeFormula,
            Lab11Text.RisesWithMaturityFormula,
        ];
        formulas.ShouldBe(["max(S₀ − K, 0) ≤ C ≤ S₀", "−1 ≤ ∂C/∂K ≤ 0", "∂²C/∂K² ≥ 0", "∂C/∂T ≥ 0"]);
        En.Lab11.Violations(0).ShouldBe("pass");
        En.Lab11.Violations(1).ShouldBe("1 violation");
        En.Lab11.Violations(12).ShouldBe("12 violations");
        En.Lab11.SmoothingCaptionFor(0).ShouldBeNull();
        En.Lab11.SmoothingCaptionFor(4).ShouldBe(
            "Smoothing averages each quote with its neighbours across strikes, which bends quotes near the edges of the "
            + "strike range, so some failures here come from the smoothing itself.");
    }

    [Fact]
    public void TryThisAndPresets_PromiseNoExactOutcome()
    {
        Lab11.Definition.TryThis.Select(t => t.Id).ShouldBe(TryThisIds);
        TryThisIds.Select(En.Lab11.TryThisTitle).ShouldBe(
        [
            "The control case", "The implied smile is flatter", "Noise blooms in the wings", "Smoothing heals, with bias",
            "Volatility that grows with time",
        ]);
        En.Lab11.TryThisText("try-flat-control").ShouldBe(
            "With s, c and τ at 0 the local volatility is flat at 20 %. Dupire's formula gives it back: away from the "
            + "edges and the shortest maturities the recovered surface is close to one colour, and what is left is the "
            + "error of the coarse quote grid.");
        En.Lab11.TryThisText("try-implied-flatter").ShouldBe(
            "At T* = 0.5 compare the slice: near the money the implied line tilts less steeply than the true local one, "
            + "roughly half as much.");
        En.Lab11.TryThisText("try-noise").ShouldBe(
            "Add a price noise of 0.01: hatched cells bloom in the wings and at short maturities, because the second "
            + "derivative amplifies the noise.");
        En.Lab11.TryThisText("try-smoothing").ShouldBe(
            "The same noise, smoothed over 4 strike units: many hatched cells come back, and the error map shows the "
            + "bias the smoothing brings. The largest error can even grow: the wing cells that come back count again, "
            + "and some are far off.");
        En.Lab11.TryThisText("try-term").ShouldBe(
            "τ = 0.4 multiplies the local volatility by 1 + 0.4·T, so by 1.8 at T = 2: watch the true local surface "
            + "climb the colour scale towards the top.");

        foreach (var id in TryThisIds)
        {
            var text = En.Lab11.TryThisText(id);
            text.ShouldNotContain("always");
            text.ShouldNotContain("exactly");
            text.ShouldNotMatch(@"\d+ (cells|of)");

            // A predicted value is hedged; settings are exact.
            foreach (Match value in Regex.Matches(text, @"\d+\.\d+|\d+\s?%"))
            {
                if (Settings.Contains(value.Value))
                {
                    continue;
                }

                var before = text[Math.Max(0, value.Index - 12)..value.Index];
                Hedges.ShouldContain(h => before.Contains(h, StringComparison.Ordinal), $"\"{value.Value}\" in {id}");
            }
        }

        // The values the texts name are the items' values.
        var items = Lab11.Definition.TryThis.ToDictionary(t => t.Id);
        items["try-flat-control"].Values[Lab11.BaseVolatilityId].ShouldBe(0.2);
        items["try-implied-flatter"].Values[Lab11.SliceMaturityId].ShouldBe(0.5);
        items["try-noise"].Values[Lab11.NoiseId].ShouldBe(0.01);
        items["try-smoothing"].Values[Lab11.SmoothingId].ShouldBe(4);
        items["try-term"].Values[Lab11.TermSlopeId].ShouldBe(0.4);

        // A preset names its shape, nothing it produces.
        Lab11.Definition.Presets.Select(p => En.Lab11.PresetLabel(p.Id)).ShouldBe(
            ["Flat volatility", "Equity skew", "Smile", "Rising term structure"]);
        foreach (var preset in Lab11.Definition.Presets)
        {
            En.Lab11.PresetLabel(preset.Id).ShouldNotMatch(@"\d");
        }

        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab11.PresetLabel("skew"));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab11.TryThisTitle("try-flat"));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab11.TryThisText("try-flat"));
    }

    [Fact]
    public void Summary_WithAndWithoutNoise()
    {
        var defaults = Lab11Parameters.From(Lab11.Definition.Defaults());

        En.Lab11.Summary(defaults, 312).ShouldBe(
            "Heatmap of the recovered local volatility over strikes 25 to 250 and maturities to 2 years, with base "
            + "volatility 20 %, skew −0.3, curvature 0.1 and term slope 0. 312 of 2" + Nbsp + "550 cells are invalid. "
            + "Below, the slice at T* = 0.50 years.");

        var noisy = defaults with { Noise = 0.01, Smoothing = 4, Surface = Lab11Surface.Error, SliceMaturity = 1.02 };
        En.Lab11.Summary(noisy, 1_204).ShouldBe(
            "Heatmap of the error of the recovered local volatility over strikes 25 to 250 and maturities to 2 years, "
            + "with base volatility 20 %, skew −0.3, curvature 0.1 and term slope 0, quote noise 0.01 and smoothing 4. "
            + "1" + Nbsp + "204 of 2" + Nbsp + "550 cells are invalid. Below, the slice at T* = 1.02 years.");

        // Either one non-zero names both; the surface by its lower-case heading.
        En.Lab11.Summary(defaults with { Smoothing = 2, Surface = Lab11Surface.Price }, 0).ShouldContain(
            "Heatmap of the call prices over strikes");
        En.Lab11.Summary(defaults with { Smoothing = 2 }, 0).ShouldContain(", quote noise 0 and smoothing 2.");
        En.Lab11.Summary(defaults with { Surface = Lab11Surface.Local }, 0).ShouldStartWith(
            "Heatmap of the true local volatility over");
        Should.Throw<ArgumentNullException>(() => En.Lab11.Summary(null!, 0));
    }

    [Fact]
    public void Announcement_NamesEveryValue()
    {
        En.Lab11.Announcement(312, "0.42 %", 0.5, "20.71 %", "20.12 %", "20.69 %", 0).ShouldBe(
            "312 of 2" + Nbsp + "550 cells invalid. Largest error 0.42 %. At T* = 0.50, true local 20.71 %, implied "
            + "20.12 %, recovered 20.69 %. No-arbitrage checks pass.");
        // An undefined value reads as the caller formats it, "—" for one.
        En.Lab11.Announcement(1_204, "—", 1.98, "18.00 %", "—", "—", 37).ShouldBe(
            "1" + Nbsp + "204 of 2" + Nbsp + "550 cells invalid. Largest error —. At T* = 1.98, true local 18.00 %, "
            + "implied —, recovered —. 37 no-arbitrage violations.");
        En.Lab11.Announcement(0, "0.1 %", 0.02, "a", "b", "c", 1).ShouldEndWith("1 no-arbitrage violation.");

        // The readouts' words (the copy's *Readouts* and *Phone strip*).
        En.Lab11.InvalidCells.ShouldBe("Invalid cells");
        En.Lab11.InvalidCellsValue(312).ShouldBe("312 of 2 550");
        En.Lab11.InvalidCellsOnEdge(198).ShouldBe("including 198 on the grid edge");
        En.Lab11.LargestError.ShouldBe("Largest absolute error");
        En.Lab11.LargestErrorValue("0.42").ShouldBe("0.42 %");
        En.Lab11.AtTheMoneyGroup(0.5).ShouldBe("At T* = 0.50, K = 101.5");
        En.Lab11.AtTheMoneyTooltip.ShouldBe("The three volatilities on the slice at the quote strike nearest S₀ = 100.");
        En.Lab11.RepricingDifference.ShouldBe("Repricing difference");
        En.Lab11.CellsSubstituted(14).ShouldBe("14 cells substituted");
        En.Lab11.CellsSubstituted(1).ShouldBe("1 cell substituted");
        string[] strip = [En.Lab11.StripInvalid, En.Lab11.StripLargestError, En.Lab11.StripChecks];
        strip.ShouldBe(["Invalid", "Largest error", "Checks"]);
    }

    // The string members of a text class: its constants and its string properties on the instance.
    private static IEnumerable<(string Name, string Value)> StringMembers(Type type, object instance) =>
        type.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (f.Name, (string)f.GetRawConstantValue()!))
            .Concat(type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.PropertyType == typeof(string))
                .Select(p => (p.Name, (string)p.GetValue(instance)!)));

    // Every string of LAB11's copy: the constants, the lists and every method's output over its
    // inputs, with Methodology's LAB11 paragraphs.
    private static List<string> Copy()
    {
        var parameters = Lab11Parameters.From(Lab11.Definition.Defaults()) with { Noise = 0.01, Smoothing = 4 };
        var surfaces = Enum.GetValues<Lab11Surface>();
        var statuses = Enum.GetValues<Lab11CellStatus>().Where(s => s != Lab11CellStatus.Valid);
        return StringMembers(typeof(Lab11Text), En.Lab11)
            .Select(member => member.Value)
            .Concat(En.Lab11.Theory)
            .Concat(En.Lab11.Caveats)
            .Concat(Lab11.Definition.Presets.Select(p => En.Lab11.PresetLabel(p.Id)))
            .Concat(TryThisIds.Select(En.Lab11.TryThisTitle))
            .Concat(TryThisIds.Select(En.Lab11.TryThisText))
            .Concat(Lab11.Definition.Parameters.Select(p => En.Lab11.ParameterLabel(p.Id)))
            .Concat(surfaces.Select(En.Lab11.SurfaceLabel))
            .Concat(surfaces.Select(En.Lab11.SurfaceHeading))
            .Concat(surfaces.Select(En.Lab11.ScaleTitle))
            .Concat(surfaces.Select(En.Lab11.TooltipValueTemplate))
            .Concat(surfaces.Select(s => En.Lab11.Caption(s, 12)).OfType<string>())
            .Concat(surfaces.Select(s => En.Lab11.Summary(parameters with { Surface = s }, 12)))
            .Concat(statuses.Select(En.Lab11.InvalidReason))
            .Concat(statuses.Select(En.Lab11.Invalid))
            .Concat(En.Lab11.PaperParagraphs)
            .Concat(
            [
                En.Lab11.InvalidCellsValue(12), En.Lab11.InvalidCellsOnEdge(2),
                En.Lab11.LargestErrorValue("0.42"), En.Lab11.AtTheMoneyGroup(0.5), En.Lab11.CellsSubstituted(3),
                En.Lab11.ForUndefined(new NoValidCell()), En.Lab11.AtMost("15"), En.Lab11.AtLeast("25"),
                En.Lab11.Marker(0.5), En.Lab11.SliceHeading(0.5), En.Lab11.Violations(2),
                En.Lab11.Announcement(12, "0.42 %", 0.5, "20.71 %", "20.12 %", "20.69 %", 2),
                En.Methodology.StreamsLab11, En.Methodology.LocalVolatility,
            ])
            .ToList();
    }
}
