using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// LAB12's copy (spec Q-040, "Q-040 - The LAB12 page: copy"): the moment condition with a > 0
// (LAB12-1), the FFT as a method not a model, the undefined reasons, Try this and the presets, the
// summary and its above-level variant, the paper header and the shared-model line (FIN-05).
public class Lab12TextTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // The group separator of a number in sans running text (DEC-183).
    private const string Nbsp = "\u00A0";

    private static Lab12Parameters Defaults() => Lab12Parameters.From(Lab12.Definition.Defaults());

    [Fact]
    public void Explanation_StatesTheMomentConditionAndAPositive()
    {
        En.Lab12.TheoryMomentCondition.ShouldBe(
            "The damping needs a > 0 and E_Q[S_T^{a+1}] < ∞: the damped price must stay integrable. Under geometric "
            + "Brownian motion every moment is finite, so any a > 0 works; for models with heavy tails the condition "
            + "caps a.");
        En.Lab12.Theory[0].ShouldBe(En.Lab12.TheoryMomentCondition);
        En.Lab12.TheoryLead.ShouldContain("damped by a > 0 so that the integral exists");

        // The condition is also the last Theory formula, and the damping's minimum keeps a > 0.
        En.Formulas.Lab12Theory.ShouldBe(
        [
            En.Formulas.Lab12CharacteristicFunction, En.Formulas.Lab12DampedTransform, En.Formulas.Lab12CallIntegral,
            En.Formulas.Lab12GridRelation, En.Formulas.Lab12MomentCondition,
        ]);
        En.Formulas.Lab12MomentCondition.Value.ShouldContain("<mo>&lt;</mo><mi>∞</mi>");
        Lab12.Definition.Parameter(Lab12.DampingId).Min.ShouldBeGreaterThan(0);

        En.Lab12.TheoryLead.ShouldBe(
            "Under the risk-neutral measure Q the call price is a discounted expectation. Carr and Madan write it as an "
            + "integral over frequencies v of the characteristic function φ, damped by a > 0 so that the integral "
            + "exists, and evaluate that integral on an even grid of N frequencies v_j = jη. The FFT computes the sum "
            + "for N log strikes at once, spaced λ = 2π/(Nη) apart: a finer frequency step spreads the strikes further "
            + "apart, while a larger N both narrows their spacing and carries the integral further.");
        En.Lab12.TheoryAccuracy.ShouldBe(
            "Four things set the error. The frequency step η: too coarse and the integrand is sampled too sparsely. The "
            + "truncation Nη: too small and the integral is cut off before it has decayed. The damping a: too small and "
            + "the integrand has a tall, narrow peak at v = 0 that the grid samples poorly; too large and the e^{−ak} "
            + "factor amplifies rounding. The quadrature rule: because the integrand is smooth and symmetric about "
            + "v = 0, the plain trapezoid rule is already very accurate here, and Simpson's rule is not better. Between "
            + "grid strikes the price is interpolated, which adds its own error.");
    }

    [Fact]
    public void Explanation_CallsFftAMethodNotAModel()
    {
        En.Lab12.TheoryOneMethod.ShouldBe(
            "The FFT is a way to compute prices for a given model, not a different model: as its grid is refined its "
            + "prices converge to the Black–Scholes formula, and Monte Carlo's prices converge too, with an error that "
            + "falls like 1/√paths.");
        En.Lab12.Theory.ShouldBe(
            [En.Lab12.TheoryMomentCondition, En.Lab12.TheoryAccuracy, En.Lab12.TheoryOneMethod]);

        En.Lab12.WhatYouSee.ShouldBe(
            "The large chart prices European calls over a range of strikes three ways under the same model: the "
            + "Black–Scholes formula (dashed), the FFT's grid of strikes (dots) and Monte Carlo at seven strikes "
            + "(diamonds with 95 % bars). Below it, each method's error against the formula on a log scale, and the "
            + "function the FFT integrates for one strike, with the point where the grid cuts it off.");
        En.Lab12.Caveats.ShouldBe(
        [
            "Times are measured in this browser on this device; they vary from run to run and promise no speed "
                + "advantage.",
            "At most 241 grid strikes are drawn; the error readouts use every grid strike in the window.",
            "Errors below 10⁻¹² are shown as < 10⁻¹² and drawn on the chart's floor: at that size they are rounding, "
                + "not method error.",
            "Monte Carlo is the only part that depends on the seed.",
        ]);
    }

    [Fact]
    public void Undefined_ReasonsAreVerbatim()
    {
        En.Lab12.ForUndefined(new NeedsAtLeastObservations(1)).ShouldBe("Needs at least 1 path.");
        En.Lab12.ForUndefined(new NeedsAtLeastObservations(2)).ShouldBe("Needs at least 2 paths.");
        En.Lab12.ForUndefined(new NonFiniteGridPrice()).ShouldBe("A grid price around this strike is not finite.");
        Should.Throw<ArgumentNullException>(() => En.Lab12.ForUndefined(null!));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab12.ForUndefined(new NoSpread()));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab12.ForUndefined(new NeedsAtLeastObservations(3)));

        // An error below the floor shows the floor's rule.
        Lab12Text.BelowFloor.ShouldBe("< 10⁻¹²");
    }

    [Fact]
    public void TryThisAndPresets_AreVerbatim()
    {
        Lab12.Definition.Presets.Select(p => En.Lab12.PresetLabel(p.Id)).ShouldBe(
        [
            "Standard (σ = 20 %, T = 1)", "Short-dated (T = 0.05)", "Long-dated (T = 3)", "High volatility (σ = 60 %)",
        ]);

        Lab12.Definition.TryThis.Select(t => En.Lab12.TryThisTitle(t.Id)).ShouldBe(
        [
            "Too few strikes", "Too coarse a frequency step", "Too little damping", "The simpler rule wins here",
            "Linear interpolation", "Few Monte Carlo paths",
        ]);
        Lab12.Definition.TryThis.Select(t => En.Lab12.TryThisText(t.Id)).ShouldBe(
        [
            "With N = 64 the grid strikes lie about 50 apart near the money: node prices are still close, but "
                + "interpolated prices between them are off by about 1.",
            "With η = 1 the integrand is sampled too sparsely: every node price is off by about 0.3. Watch the dots on "
                + "the integrand.",
            "With a = 0.1 the damped integrand has a tall, narrow peak at v = 0 that the frequency grid cannot follow, "
                + "and node errors grow to about 1.",
            "Switch to the trapezoid rule: node errors fall from about 2 × 10⁻⁷ to below 10⁻¹². Simpson's weights mix "
                + "in a sum over every second frequency, which samples the integrand twice as coarsely.",
            "Node prices do not change, but straight lines between them miss the curve by up to about 7 × 10⁻⁴.",
            "With 1" + Nbsp + "000 paths the Monte Carlo bars are about seven times wider than with 50" + Nbsp + "000.",
        ]);

        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab12.PresetLabel("flat"));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab12.TryThisTitle("try-noise"));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab12.TryThisText("try-noise"));
    }

    [Fact]
    public void Summary_DefaultAndAboveLevelVariants()
    {
        var defaults = Defaults();
        En.Lab12.Summary(defaults, 141, 141, "2.1e−7").ShouldBe(
            "Call prices at strikes from 50 to 200 under geometric Brownian motion (risk-neutral, Q) with S₀ = 100, "
            + "r = 3 %, σ = 20 % and T = 1: the Black–Scholes formula, 141 FFT grid strikes from a grid of N = 4" + Nbsp
            + "096, and Monte Carlo with 50" + Nbsp + "000 paths at seven strikes. The largest FFT error at grid "
            + "strikes in the accuracy window is 2.1e−7.");

        // More than 241 grid strikes in the window: the summary says how many are drawn.
        var fine = defaults with { GridExponent = 16, Rate = 0.031 };
        En.Lab12.Summary(fine, 2_259, 226, "< 10⁻¹²").ShouldBe(
            "Call prices at strikes from 50 to 200 under geometric Brownian motion (risk-neutral, Q) with S₀ = 100, "
            + "r = 3.1 %, σ = 20 % and T = 1: the Black–Scholes formula, 2" + Nbsp + "259 FFT grid strikes from a grid "
            + "of N = 65" + Nbsp + "536, 226 of them drawn, and Monte Carlo with 50" + Nbsp + "000 paths at seven "
            + "strikes. The largest FFT error at grid strikes in the accuracy window is < 10⁻¹².");

        // DEC-377: the drawn count is the one given, not 241 - the stride need not divide the window
        // evenly - and is named only when more than 241 lie in the window.
        En.Lab12.Summary(defaults with { FrequencyStep = 1 }, 903, 225, "1.2e−3")
            .ShouldContain(" 903 FFT grid strikes from a grid of N = 4" + Nbsp + "096, 225 of them drawn, and Monte Carlo");
        En.Lab12.Summary(defaults, 241, 241, "2.1e−7").ShouldNotContain("of them drawn");

        // Above the level (DEC-376): the Monte Carlo at seven strikes is computed in the browser, the
        // formula and the FFT shown, and the largest error still stated.
        En.Lab12.AboveLevelSummary(defaults with { Paths = 200_000 }, 141, 141, "2.1e−7").ShouldBe(
            "Call prices at strikes from 50 to 200 under geometric Brownian motion (risk-neutral, Q) with S₀ = 100, "
            + "r = 3 %, σ = 20 % and T = 1: the Black–Scholes formula, 141 FFT grid strikes from a grid of N = 4" + Nbsp
            + "096, and Monte Carlo with 200" + Nbsp + "000 paths at seven strikes is computed in your browser; shown "
            + "meanwhile: the formula and the FFT. The largest FFT error at grid strikes in the accuracy window is "
            + "2.1e−7.");
        En.Lab12.AboveLevelSummary(fine with { Paths = 200_000 }, 2_259, 226, "< 10⁻¹²")
            .ShouldContain("N = 65" + Nbsp + "536, 226 of them drawn, and Monte Carlo");

        En.Lab12.Announcement("2.1e−7", 100, "10.45", "10.45", "10.43", "0.13").ShouldBe(
            "Max error at grid strikes 2.1e−7. At K* = 100, FFT 10.45 against the formula 10.45. Monte Carlo at S₀ "
            + "10.43 ± 0.13.");
    }

    [Fact]
    public void PaperParagraphs_LengthsAndCount_AreWithinTheEssayBudget()
    {
        // E2 (DEC-419): two to three paragraphs of 70-130 words each, 220-330 words in all.
        var words = En.Lab12.PaperParagraphs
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
        foreach (var paragraph in En.Lab12.PaperParagraphs)
        {
            paragraph.ShouldNotContain("http", Case.Insensitive);
            paragraph.ShouldNotContain("www.", Case.Insensitive);
            paragraph.ShouldNotContain("doi", Case.Insensitive);
        }
    }

    [Fact]
    public void Paper_IsYearParagraphsAndCitation()
    {
        var paper = En.Lab12.Paper;

        // The citation is About's reference itself, as LAB10's and LAB11's (DEC-376).
        paper.Year.ShouldBe(1999);
        paper.Citation.ShouldBeSameAs(AboutText.References[4]);
        paper.Citation.ShouldBe(
            "P. Carr, D. B. Madan, \"Option valuation using the fast Fourier transform\", Journal of Computational "
            + "Finance 2(4), 1999.");
        paper.Paragraphs.ShouldBeSameAs(En.Lab12.PaperParagraphs);
        paper.Paragraphs.ShouldBe(
        [
            "By the 1990s many models had gone beyond Black–Scholes: Steven Heston's stochastic volatility of 1993, "
            + "the variance gamma process of Dilip Madan and his co-authors, models with jumps. Most had no "
            + "closed-form option price, but for each the characteristic function of the log price - the Fourier "
            + "transform of its distribution - was known exactly. Heston had priced options by numerical Fourier "
            + "integrals, one for every strike, which is slow when a model is fitted to hundreds of quotes.",
            "Peter Carr and Dilip Madan, in the Journal of Computational Finance in 1999, priced a whole strip of "
            + "strikes at once. A call price, written as a function of the log strike k, does not die away as the "
            + "strike falls, so they multiplied it by a damping factor e^{ak}; the damped price has a Fourier "
            + "transform in closed form, and one fast Fourier transform of length N - the algorithm of Cooley and "
            + "Tukey from 1965 - turns it back into prices at N strikes in about N log N steps.",
            "The method made Fourier pricing a routine tool for fitting such models to market prices, and later work "
            + "refined it, among it the COS method of Fang Fang and Cornelis Oosterlee in 2008. Its choices still "
            + "matter: the damping a must keep the transform finite, and the grid ties the spacing of strikes to the "
            + "spacing of the integral, so making one finer makes the other coarser. The lab runs the method under "
            + "Black–Scholes, where the exact price is known, so its error can be seen as N and the damping a change.",
        ]);

        En.Catalogue.Lab12Title.ShouldBe("Carr–Madan and FFT pricing");
        En.Lab12.Description.ShouldBe(
            "Price a whole strip of call options with one fast Fourier transform, compare it with the Black–Scholes "
            + "formula and Monte Carlo, and see how the grid, the damping and the quadrature decide its accuracy.");
        En.Catalogue.Lab12Question.ShouldBe(
            "How can a whole strip of option prices be computed at once from a characteristic function, and what "
            + "controls its accuracy?");
    }

    [Fact]
    public void SharedModelLine_YearSingularAtOneAndPercentValues()
    {
        var defaults = Defaults();
        En.Lab12.SharedModelLine(defaults).ShouldBe(
            "European call price · geometric Brownian motion, no dividends · S₀ = 100 · r = 3 % · σ = 20 % · T = 1 year");

        // Rate and sigma in percent from their fractions; "years" at any T but 1.
        En.Lab12.SharedModelLine(defaults with { Spot = 150, Rate = -0.015, Volatility = 0.6, Maturity = 0.05 })
            .ShouldBe(
                "European call price · geometric Brownian motion, no dividends · S₀ = 150 · r = −1.5 % · σ = 60 % · "
                + "T = 0.05 years");
        En.Lab12.SharedModelLine(defaults with { Maturity = 3, Rate = 0.031 })
            .ShouldEndWith("r = 3.1 % · σ = 20 % · T = 3 years");
        Should.Throw<ArgumentNullException>(() => En.Lab12.SharedModelLine(null!));
    }

    [Fact]
    public void Captions_OffChartSingularAtOneAndNodeSubsetAsTheModuleFillsIt()
    {
        // DEC-376: "1 node off the chart", the plural from 2.
        En.Lab12.OffChartCaption(1).ShouldBe("1 node off the chart");
        En.Lab12.OffChartCaptionOne.ShouldBe("1 node off the chart");
        En.Lab12.OffChartCaption(2).ShouldBe("2 nodes off the chart");
        En.Lab12.OffChartCaption(1_234).ShouldBe("1" + Nbsp + "234 nodes off the chart");

        // The template carries {0} the drawn count and {1} the window's count, as fourier.js fills it.
        En.Lab12.NodeSubsetCaptionTemplate.ShouldBe("Showing {0} of {1} grid nodes");
        En.Lab12.NodeSubsetCaption(226, 2_259).ShouldBe("Showing 226 of 2" + Nbsp + "259 grid nodes");
        En.Lab12.NodeSubsetCaption(225, 903).ShouldBe("Showing 225 of 903 grid nodes");
    }

    [Fact]
    public void Legend_NamesTheMonteCarloDiamondsAndTheDashedIntegrand()
    {
        // DEC-376: one Monte Carlo label wherever the diamonds are named; the integrand dashed.
        En.Lab12.LegendMonteCarlo.ShouldBe("Monte Carlo ± 1.96 SE (diamonds)");
        En.Lab12.LegendIntegrand.ShouldBe("Re[e^{−ivk} ψ(v)] (dashed)");
        En.Lab12.LegendMonteCarloStandardError.ShouldBe("Monte Carlo standard error (diamonds)");
    }

    [Fact]
    public void GridSizeMessage_NamesTheRangeOfN()
    {
        // DEC-376: the field reads N, so a refusal names N's range, never n's.
        En.Lab12.GridSizeMessage.ShouldBe("N must be a power of two between 64 and 65" + Nbsp + "536.");
    }

    // A timing value (spec Q-043 copy, *Value*; DEC-378): 3 significant digits in the largest unit
    // the rounded value is at least 1 of, a no-break space before the unit; read with the unit's word.
    [Fact]
    public void TimingValue_ScalesUnitAfterRounding()
    {
        En.Lab12.TimingValue(123).ShouldBe("123" + Nbsp + "ns");
        En.Lab12.TimingValue(1_234).ShouldBe("1.23" + Nbsp + "\u00B5s");
        En.Lab12.TimingValue(456_700).ShouldBe("457" + Nbsp + "\u00B5s");
        En.Lab12.TimingValue(12_400_000).ShouldBe("12.4" + Nbsp + "ms");
        En.Lab12.TimingValue(1_500_000_000).ShouldBe("1.50" + Nbsp + "s");

        // The unit is chosen after rounding: 999.7 µs is 1.00 ms, 999.96 ns is 1.00 µs.
        En.Lab12.TimingValue(999_700).ShouldBe("1.00" + Nbsp + "ms");
        En.Lab12.TimingValue(999.96).ShouldBe("1.00" + Nbsp + "\u00B5s");
        En.Lab12.TimingValue(999.4).ShouldBe("999" + Nbsp + "ns");

        // Below 1 ns, still nanoseconds.
        En.Lab12.TimingValue(0.5).ShouldBe("0.500" + Nbsp + "ns");

        En.Lab12.TimingValueSpoken(123).ShouldBe("123 nanoseconds");
        En.Lab12.TimingValueSpoken(1_234).ShouldBe("1.23 microseconds");
        En.Lab12.TimingValueSpoken(999_700).ShouldBe("1.00 milliseconds");
        En.Lab12.TimingValueSpoken(1_500_000_000).ShouldBe("1.50 seconds");
    }

    // The timing copy (spec Q-043 copy, *LAB12 timing copy*).
    [Fact]
    public void Timings_CopyIsVerbatim()
    {
        En.Lab12.Caveats[0].ShouldBe(
            "Times are measured in this browser on this device; they vary from run to run and promise no speed "
            + "advantage.");

        En.Lab12.FormulaPerStrike.ShouldBe("Formula, per strike");
        En.Lab12.FftWholeStrip(4_096).ShouldBe("FFT, whole strip (4 096 strikes)");
        En.Lab12.FftWholeStrip(64).ShouldBe("FFT, whole strip (64 strikes)");
        En.Lab12.FftPerStrike.ShouldBe("FFT, per strike");
        En.Lab12.MonteCarloPerStrike.ShouldBe("Monte Carlo, per strike");
        En.Lab12.MonteCarloPerStrikeTooltip.ShouldBe(
            "Time to draw the paths and average the payoffs at seven strikes, divided by seven; measured on this "
            + "device.");
        En.Lab12.TimingsNote.ShouldBe("Measured on this device; no speed advantage is guaranteed.");

        En.Lab12.TimingSettleReason.ShouldBe("Measured when the view settles.");
        En.Lab12.TimingBrowserReason.ShouldBe("Measured in your browser.");
    }

    // A timing changes from run to run, so neither the announcement nor the summary carries one:
    // no parameter takes a time, and no timing string is in the text.
    [Fact]
    public void Announcement_HasNoTimings()
    {
        typeof(Lab12Text).GetMethod(nameof(En.Lab12.Announcement))!.GetParameters()
            .ShouldNotContain(p => p.ParameterType == typeof(TimeSpan) || p.ParameterType == typeof(TimeSpan?));

        var announcement = En.Lab12.Announcement("2.1e−7", 100, "10.45", "10.45", "10.43", "0.13");
        foreach (var timing in TimingStrings())
        {
            announcement.ShouldNotContain(timing);
        }
    }

    [Fact]
    public void Summary_HasNoTimings()
    {
        foreach (var name in new[] { nameof(En.Lab12.Summary), nameof(En.Lab12.AboveLevelSummary) })
        {
            typeof(Lab12Text).GetMethod(name)!.GetParameters()
                .ShouldNotContain(p => p.ParameterType == typeof(TimeSpan) || p.ParameterType == typeof(TimeSpan?));
        }

        var defaults = Defaults();
        var summaries = new[]
        {
            En.Lab12.Summary(defaults, 141, 141, "2.1e−7"),
            En.Lab12.AboveLevelSummary(defaults with { Paths = 200_000 }, 141, 141, "2.1e−7"),
        };
        foreach (var summary in summaries)
        {
            foreach (var timing in TimingStrings())
            {
                summary.ShouldNotContain(timing);
            }
        }
    }

    private static IEnumerable<string> TimingStrings() =>
    [
        En.Lab12.FormulaPerStrike, "FFT, whole strip", En.Lab12.FftPerStrike, En.Lab12.MonteCarloPerStrike,
        "per strike", "Measured", "measured", " ms", "µs",
    ];
}
