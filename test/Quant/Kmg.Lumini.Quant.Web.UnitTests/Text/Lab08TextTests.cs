using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// LAB08's copy (spec Q-029, "LAB08 copy"; DEC-216, DEC-223, DEC-224): the undefined reasons, the
// units on the labels (LAB08-3, FIN-02), LAB08-1 in the Theory, the Q-010 rule that presets and Try
// this promise no exact outcome, the summary, the announcement and the paper header.
public class Lab08TextTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // The group separator of a number in sans running text (DEC-183).
    private const string Nbsp = " ";

    private static readonly string[] Hedges = ["about", "About", "near", "close to", "≈"];

    // A value that is a setting or a constant of the theory, not a predicted outcome: the band ends
    // 2σ√T at T = 4 and T = 1 (±80, ±40).
    private static readonly string[] Settings = ["±80", "±40"];

    [Fact]
    public void Undefined_NeedsOneStepAndTwoPaths_AreVerbatim()
    {
        En.Lab08.ForUndefined(new NeedsAtLeastObservations(1)).ShouldBe("Needs at least 1 step.");
        En.Lab08.ForUndefined(new NeedsAtLeastObservations(2)).ShouldBe("Needs at least 2 paths.");
        En.Lab08.NeedsOneStep.ShouldBe("Needs at least 1 step.");
        En.Lab08.NeedsTwoPaths.ShouldBe("Needs at least 2 paths.");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab08.ForUndefined(new NeedsAtLeastObservations(3)));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab08.ForUndefined(new NoSpread()));

        // The engine's reasons read so: at k = 0 every estimate needs 1 step, even at M = 1; at
        // M = 1 and k >= 1 both variances need 2 paths.
        var run = new Lab08Run(new Lab08Parameters(100, 20, 0, 1, 20, 1, false, false), Seed.Default);
        var start = run.Snapshot(0);
        En.Lab08.ForUndefined(start.PriceMean.Reason!).ShouldBe("Needs at least 1 step.");
        En.Lab08.ForUndefined(start.PriceVariance.Reason!).ShouldBe("Needs at least 1 step.");
        En.Lab08.ForUndefined(start.BrownianMean.Reason!).ShouldBe("Needs at least 1 step.");
        En.Lab08.ForUndefined(start.NegativeShare.Reason!).ShouldBe("Needs at least 1 step.");
        var later = run.Snapshot(5);
        En.Lab08.ForUndefined(later.PriceVariance.Reason!).ShouldBe("Needs at least 2 paths.");
        En.Lab08.ForUndefined(later.BrownianVariance.Reason!).ShouldBe("Needs at least 2 paths.");
    }

    [Fact]
    public void Units_OnVolatilityAndDriftLabels()
    {
        En.Lab08.ParameterLabel(Lab08.VolatilityId).ShouldBe("Volatility σ (price/√yr)");
        En.Lab08.ParameterLabel(Lab08.DriftId).ShouldBe("Drift ν (price/yr)");
        En.Lab08.ParameterLabel(Lab08.HorizonId).ShouldBe("Horizon T (years)");

        // The label splits before its symbol, so the symbol and the unit keep their case.
        En.Lab08.ParameterLabelParts(Lab08.VolatilityId).ShouldBe(("Volatility", "σ (price/√yr)"));
        En.Lab08.ParameterLabelParts(Lab08.DriftId).ShouldBe(("Drift", "ν (price/yr)"));
        En.Lab08.ParameterLabelParts(Lab08.HorizonId).ShouldBe(("Horizon", "T (years)"));
        En.Lab08.ParameterLabelParts(Lab08.InitialPriceId).ShouldBe(("Initial price", "S₀"));
        En.Lab08.ParameterLabelParts(Lab08.PathsId).ShouldBe(("Paths", "M"));
        En.Lab08.ParameterLabelParts(Lab08.GbmId).ShouldBe(("GBM overlay", null));
        En.Lab08.ParameterLabelParts(Lab08.IncrementsId).ShouldBe(("Show increments", null));

        // Every numeric parameter has a symbol; a view has none.
        En.Lab08.ParameterSymbol(Lab08.InitialPriceId).ShouldBe("S₀");
        En.Lab08.ParameterSymbol(Lab08.VolatilityId).ShouldBe("σ");
        En.Lab08.ParameterSymbol(Lab08.DriftId).ShouldBe("ν");
        En.Lab08.ParameterSymbol(Lab08.HorizonId).ShouldBe("T");
        En.Lab08.ParameterSymbol(Lab08.StepsId).ShouldBe("K");
        En.Lab08.ParameterSymbol(Lab08.PathsId).ShouldBe("M");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab08.ParameterSymbol(Lab08.GbmId));

        // The readout units and the moments chart's y title.
        En.Lab08.VarianceOfPricesUnit.ShouldBe("price²");
        En.Lab08.VarianceOfWUnit.ShouldBe("years");
        En.Lab08.MomentsAxisY.ShouldBe("Mean (√yr) and variance (yr) of Wₜ");
    }

    [Fact]
    public void Explanation_StatesNegativePricesAllowed()
    {
        En.Lab08.TheoryNegativePrices.ShouldBe(
            "The Bachelier model allows negative prices. Nothing stops a normal shock from carrying Sₜ below 0, and the "
            + "model never floors a path at zero: when S₀ is small against σ√T, a visible share of the paths ends below "
            + "zero, matching P(Sₜ < 0). Real share prices cannot go negative, which is one reason the geometric model "
            + "replaced Bachelier's for stocks; some prices, such as interest rates and a few commodities, have gone "
            + "negative, and the arithmetic model is still used for them.");
        En.Lab08.Theory.ShouldBe([En.Lab08.TheoryNegativePrices, En.Lab08.TheoryScaling, En.Lab08.TheoryGbm]);
        En.Lab08.TheoryLead.ShouldEndWith("Sₜ = S₀ + νt + σWₜ, a normal price with mean S₀ + νt and variance σ²t.");
        En.Lab08.Caveats.Count.ShouldBe(5);
        En.Lab08.Caveats[0].ShouldBe(
            "Readouts average over the M paths at one time. With M = 400 at the defaults the mean price "
            + "wobbles around S₀ + νt by about σ√t/√M - about 1 at t = 1.");
        En.Lab08.Caveats[3].ShouldBe(
            "The paths chart shows the band with a little room around it; the few paths that leave it are cut at the "
            + "edge. The distribution covers where 99.8 % of prices are expected over the whole horizon, and prices "
            + "beyond it are counted in ◂ below and above ▸, not dropped.");
        En.Lab08.Caveats[4].ShouldBe("The GBM overlay is drawn only for S₀ > 0: its volatility σ/S₀ is undefined at a zero price.");
        En.Lab08.WhatYouSee.ShouldContain("the distribution of all M prices at the current time against the normal density");
        En.Formulas.Lab08Theory.Count.ShouldBe(7);
        En.Formulas.Lab08Theory.ShouldAllBe(f => En.Formulas.All.Contains(f));
    }

    [Fact]
    public void TryThisAndPresets_PromiseNoExactOutcome()
    {
        foreach (var tryThis in Lab08.Definition.TryThis)
        {
            En.Lab08.TryThisTitle(tryThis.Id).ShouldNotBeNullOrWhiteSpace();
            var text = En.Lab08.TryThisText(tryThis.Id);
            text.ShouldNotContain("always");
            text.ShouldNotMatch(@"exactly\s+\d");

            // A predicted value (a share, a probability) is hedged; settings and theory constants are exact.
            foreach (Match value in Regex.Matches(text, @"\d+\.\d+|\d+\s?%|±\d+"))
            {
                if (Settings.Contains(value.Value))
                {
                    continue;
                }

                var before = text[Math.Max(0, value.Index - 12)..value.Index];
                Hedges.ShouldContain(h => before.Contains(h, StringComparison.Ordinal), $"\"{value.Value}\" in {tryThis.Id}");
            }
        }

        // A preset names the model values it sets, nothing it produces.
        foreach (var preset in Lab08.Definition.Presets)
        {
            var label = En.Lab08.PresetLabel(preset.Id);
            foreach (Match value in Regex.Matches(label, @"(S₀|σ|ν) = (−?\d+)"))
            {
                var id = value.Groups[1].Value switch
                {
                    "S₀" => Lab08.InitialPriceId,
                    "σ" => Lab08.VolatilityId,
                    _ => Lab08.DriftId,
                };
                NumberFormat.Plain(preset.Values[id]).ShouldBe(value.Groups[2].Value, preset.Id);
            }
        }

        En.Lab08.PresetLabel("standard").ShouldBe("Standard (S₀ = 100, σ = 20)");
        En.Lab08.PresetLabel("drift-down").ShouldBe("Downward drift (ν = −20)");
        En.Lab08.TryThisTitle("try-scaling").ShouldBe("Four times the time, twice the spread");
        En.Lab08.TryThisText("try-negative-prices").ShouldContain("About a third of the paths end below 0, close to P(S_T < 0) ≈ 0.33.");
        En.Lab08.TryThisText("try-gbm-diverges").ShouldContain("About one path in five ends below 0 under Bachelier, P(S_T < 0) ≈ 0.19");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab08.PresetLabel("fair"));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab08.TryThisTitle("try-arcsine"));
    }

    [Fact]
    public void Summary_StepZeroGbmAndIncrementVariants()
    {
        // More than 200 paths, both views off: the drawn clause only.
        var plain = new Lab08Parameters(100, 20, 0, 1, 20, 500, false, false);
        En.Lab08.ChartSummary(10, plain, 100.5, 3).ShouldBe(
            "500 simulated price paths from S₀ = 100, 0.500 of 1.000 years in, with volatility σ = 20 and drift ν = 0; "
            + "the first 200 drawn, with the mean S₀ + νt and a band of two standard deviations. At t = 0.500 their mean "
            + "is 100.5 against 100.0, and 3 of 500 are below 0. Below, the distribution of their prices against the "
            + "normal density.");

        // GBM on and defined, increments shown, 200 paths or fewer: the twin and increments clauses.
        var both = new Lab08Parameters(40, 20, -5, 2, 20, 50, true, true);
        En.Lab08.ChartSummary(20, both, 29.87, 7).ShouldBe(
            "50 simulated price paths from S₀ = 40, 2.000 of 2.000 years in, with volatility σ = 20 and drift ν = "
            + NumberFormat.Prose.Plain(-5) + "; with the mean S₀ + νt and a band of two standard deviations, each with "
            + "its geometric twin. At t = 2.000 their mean is 29.87 against 30.00, and 7 of 50 are below 0. Below, the "
            + "distribution of their prices against the normal density, and the shocks and the moments of W.");

        // GBM on at S₀ = 0 is undefined: no twin clause.
        var undefined = new Lab08Parameters(0, 20, 0, 1, 20, 50, true, false);
        En.Lab08.ChartSummary(10, undefined, 0.2, 25).ShouldNotContain("twin");

        // At k = 0.
        En.Lab08.ChartSummary(0, plain, 100, 0).ShouldBe(
            "No time has passed: 500 price paths, all at S₀ = 100. The mean and the band are drawn over the horizon of "
            + "1.000 years.");

        // At M = 1 the noun and the words tied to it are singular.
        var one = new Lab08Parameters(100, 20, 0, 1, 20, 1, true, false);
        En.Lab08.ChartSummary(20, one, 93.2, 0).ShouldBe(
            "1 simulated price path from S₀ = 100, 1.000 of 1.000 years in, with volatility σ = 20 and drift ν = 0; with "
            + "the mean S₀ + νt and a band of two standard deviations, with its geometric twin. At t = 1.000 its mean is "
            + "93.20 against 100.0, and 0 of 1 is below 0. Below, the distribution of its price against the normal "
            + "density.");
        En.Lab08.ChartSummary(0, one, 100, 0).ShouldStartWith("No time has passed: 1 price path, at S₀ = 100. ");
    }

    [Fact]
    public void Summary_GbmOnAndUndefined_EndsWithReasonInEveryState()
    {
        // DEC-231: S₀ = 0 with the overlay on, at k >= 1, at k = 0 and above the level.
        const string Reason = " The GBM overlay needs S₀ > 0.";
        var undefined = new Lab08Parameters(0, 20, 0, 1, 20, 50, true, false);
        En.Lab08.GbmUndefinedCaption.ShouldBe("The GBM overlay needs S₀ > 0.");
        En.Lab08.ChartSummary(10, undefined, 0.2, 25).ShouldEndWith("against the normal density." + Reason);
        En.Lab08.ChartSummary(0, undefined, 0, 0).ShouldBe(
            "No time has passed: 50 price paths, all at S₀ = 0. The mean and the band are drawn over the horizon of "
            + "1.000 years." + Reason);
        En.Lab08.AboveLevelSummary(100, undefined with { Steps = 1_000, Paths = 5_000 })
            .ShouldEndWith("the normal density at t = 0.100." + Reason);

        // The overlay off, or defined: no reason.
        var off = undefined with { ShowGbm = false };
        En.Lab08.ChartSummary(10, off, 0.2, 25).ShouldNotContain("GBM");
        En.Lab08.ChartSummary(0, off, 0, 0).ShouldNotContain("GBM");
        En.Lab08.AboveLevelSummary(0, off).ShouldNotContain("GBM");
        var defined = undefined with { InitialPrice = 100 };
        En.Lab08.ChartSummary(10, defined, 100, 0).ShouldNotContain("GBM");
        En.Lab08.ChartSummary(0, defined, 100, 0).ShouldNotContain("GBM");
        En.Lab08.AboveLevelSummary(0, defined).ShouldNotContain("GBM");
    }

    [Fact]
    public void GbmReason_OverlayOnAndUndefined_IsCaptionElseNull()
    {
        var undefined = new Lab08Parameters(0, 20, 0, 1, 20, 50, true, false);
        En.Lab08.GbmReason(undefined).ShouldBe(En.Lab08.GbmUndefinedCaption);
        En.Lab08.GbmReason(undefined with { ShowGbm = false }).ShouldBeNull();
        En.Lab08.GbmReason(undefined with { InitialPrice = 0.5 }).ShouldBeNull();
    }

    [Fact]
    public void Summary_AboveLevel_NamesSizesAndComputedInBrowser()
    {
        var parameters = new Lab08Parameters(100, 20, 0, 1, 1_000, 5_000, false, false);
        En.Lab08.AboveLevelSummary(250, parameters).ShouldBe(
            "Too many steps to compute in advance: 5" + Nbsp + "000 paths of 1" + Nbsp + "000 steps are computed in "
            + "your browser. Shown meanwhile: the mean and the band, and the normal density at t = 0.250.");
        En.Lab08.AboveLevelSummary(0, parameters).ShouldEndWith("the normal density at t = 0.000.");
        En.Lab08.AboveLevelSummary(0, parameters with { Paths = 1 }).ShouldStartWith(
            "Too many steps to compute in advance: 1 path of 1" + Nbsp + "000 steps is computed in your browser.");
        En.Lab.AboveLevelReason.ShouldBe(En.Lab.AboveLevelReason);
        En.Lab.AboveLevelCaption.ShouldBe(En.Lab.AboveLevelCaption);
        En.Lab08.WorkWarning(250, 1_000).ShouldBe("K × M = 250" + Nbsp + "000 steps");
    }

    [Fact]
    public void Announcement_NamesEveryPairWithItsTheory()
    {
        var parameters = new Lab08Parameters(20, 20, 0, 1, 20, 10, false, false);
        var run = new Lab08Run(parameters, Seed.Default);
        var snapshot = run.Snapshot(10);
        var theory = snapshot.Theory;

        En.Lab08.ReadoutAnnouncement(snapshot).ShouldBe(
            $"0.500 / 1.000 years. Mean price {NumberFormat.EstimateSpoken(snapshot.PriceMean, En.Lab08.Powers)}, "
            + $"E[Sₜ] {NumberFormat.RealSpoken(theory.PriceMeanAt(10), En.Lab08.Powers)}. "
            + $"Variance of prices {NumberFormat.EstimateSpoken(snapshot.PriceVariance, En.Lab08.Powers)}, "
            + $"Var(Sₜ) {NumberFormat.RealSpoken(theory.PriceVarianceAt(10), En.Lab08.Powers)}. "
            + $"Share below 0 {NumberFormat.EstimateSpoken(snapshot.NegativeShare, En.Lab08.Powers)}, {snapshot.NegativeCount} / 10 paths, "
            + $"P(Sₜ < 0) {NumberFormat.RealSpoken(theory.NegativeShareAt(10), En.Lab08.Powers)}.");

        // At k = 0 every empirical value is "—" with no counts; the theory stays.
        En.Lab08.ReadoutAnnouncement(run.Snapshot(0)).ShouldBe(
            $"0.000 / 1.000 years. Mean price —, E[Sₜ] {NumberFormat.RealSpoken(20, En.Lab08.Powers)}. Variance of prices —, "
            + $"Var(Sₜ) {NumberFormat.RealSpoken(0, En.Lab08.Powers)}. Share below 0 —, P(Sₜ < 0) {NumberFormat.RealSpoken(0, En.Lab08.Powers)}.");

        // At M = 1 the variance is "—" and the count is singular.
        var one = new Lab08Run(parameters with { Paths = 1 }, Seed.Default).Snapshot(20);
        var text = En.Lab08.ReadoutAnnouncement(one);
        text.ShouldStartWith("1.000 / 1.000 years. Mean price ");
        text.ShouldContain(". Variance of prices —, Var(Sₜ) ");
        text.ShouldContain($", {one.NegativeCount} / 1 path, P(Sₜ < 0) ");
        text.ShouldNotContain("paths");

        // The readouts' own lines.
        En.Lab08.TimeProgress(0.5, 1).ShouldBe("0.500 / 1.000 years");
        En.Lab08.StepOfSteps(125, 250).ShouldBe("step 125 of 250");
        En.Lab08.PathsBelowZero(312, 1_000).ShouldBe("312 / " + NumberFormat.Integer(1_000) + " paths below 0");
        En.Lab08.PathsBelowZero(0, 1).ShouldBe("0 / 1 path below 0");
        En.Lab08.DistributionCaption(0.5, 125, 250).ShouldBe("At t = 0.500 years, step 125 of 250");
        En.Lab08.ShowingPaths(1_000).ShouldBe("Showing 200 of 1" + Nbsp + "000 paths");
    }

    [Fact]
    public void PaperParagraphs_LengthsAndCount_AreWithinTheEssayBudget()
    {
        // E2 (DEC-419): two to three paragraphs of 70-130 words each, 220-330 words in all.
        var words = En.Lab08.PaperParagraphs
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
        foreach (var paragraph in En.Lab08.PaperParagraphs)
        {
            paragraph.ShouldNotContain("http", Case.Insensitive);
            paragraph.ShouldNotContain("www.", Case.Insensitive);
            paragraph.ShouldNotContain("doi", Case.Insensitive);
        }
    }

    [Fact]
    public void Paper_IsYearParagraphsAndCitation()
    {
        var paper = En.Lab08.Paper;

        paper.Year.ShouldBe(1900);
        paper.Citation.ShouldBe(AboutText.References[0]);
        paper.Paragraphs.ShouldBeSameAs(En.Lab08.PaperParagraphs);
        paper.Paragraphs.ShouldBe(
        [
            "At the end of the nineteenth century the Paris Bourse traded French government bonds, the rentes, "
            + "together with forward contracts and options on them, and their prices moved every day for no reason "
            + "anyone could predict. Louis Bachelier, who had studied mathematics at the Sorbonne, made this market "
            + "the subject of his doctoral thesis, Théorie de la spéculation, written under Henri Poincaré and "
            + "defended in March 1900. Poincaré's report observed that the subject lay a little apart from those "
            + "candidates usually chose, and the jury gave the thesis the grade honorable, short of the highest.",
            "Bachelier treated a price as the sum of many small, independent shocks. From that he derived the law of "
            + "the price at a later date: a normal distribution centred on today's price, whose spread grows with the "
            + "square root of the time ahead and which diffuses like heat in Fourier's equation, a comparison he drew "
            + "himself. He used the law to value the options traded on the Bourse and set his results against market "
            + "data. The mathematics is what is now called Brownian motion, five years before Einstein used it for "
            + "particles in a liquid. The model is arithmetic: prices move by amounts, not percentages, so they can "
            + "fall below zero.",
            "Mathematicians took the work further - Kolmogorov cited it in 1931 when he laid the foundations of "
            + "continuous-time Markov processes - but economists overlooked it for half a century. In the 1950s "
            + "Leonard Savage came across the thesis and drew Paul Samuelson's attention to it; Samuelson later "
            + "replaced the arithmetic model with a geometric one, in which prices cannot turn negative, and that "
            + "model became the ground of Black–Scholes. The lab simulates Bachelier's arithmetic paths, so the "
            + "spread growing with √t and the paths that cross zero can be watched as they form.",
        ]);
    }
}
