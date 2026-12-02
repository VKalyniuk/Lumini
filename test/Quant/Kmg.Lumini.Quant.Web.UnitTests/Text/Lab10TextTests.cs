using System.Reflection;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// LAB10's copy for the Price and Monte Carlo tabs (spec Q-035, "Q-035 - LAB10 copy"): the paper
// header, LAB10-2 in the explanations, the P caption, the percent units, the Q-010 rule that presets
// and Try this promise no exact outcome, the decided titles, texts and labels, and C8's rule that the
// copy has no " - " prose dash.
public class Lab10TextTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // The group separator of a number in sans running text (DEC-183).
    private const string Nbsp = " ";

    private static readonly string[] Hedges = ["about", "About", "near", "close to", "≈"];

    // A value that is a setting, not a predicted outcome: try-mu-moves-nothing's mu 25 % and its
    // range -20 % to 30 %, try-near-expiry's T 0.05, try-wrong-measure's mu 20 %.
    private static readonly string[] Settings = ["25 %", "20 %", "30 %", "0.05"];

    private static readonly string[] TryThisIds =
    [
        "try-mu-moves-nothing", "try-near-expiry", "try-parity", "try-monte-carlo-converges", "try-wrong-measure",
        "try-deep-out-of-the-money",
    ];

    // The Hedging tab's Try this items (spec Q-036, the copy's *Try this*), in Q-033's order.
    private static readonly string[] HedgeTryThisIds =
        ["try-hedge-weekly", "try-hedge-daily", "try-wrong-hedge-volatility", "try-costs"];

    // A Hedging value that is a setting: try-wrong-hedge-volatility's sigma_h 30 % and sigma 20 %,
    // try-costs' kappa 0.5 %.
    private static readonly string[] HedgeSettings = ["30 %", "20 %", "0.5"];

    // The strings every lab shares, which follow LabText's typography, not this copy's.
    private static readonly string[] Shared =
        [nameof(En.Lab.AboveLevelCaption), nameof(En.Lab.AboveLevelReason), nameof(En.Lab.Computing)];

    [Fact]
    public void PaperParagraphs_LengthsAndCount_AreWithinTheEssayBudget()
    {
        // E2 (DEC-419): two to three paragraphs of 70-130 words each, 220-330 words in all.
        var words = En.Lab10.PaperParagraphs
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
        foreach (var paragraph in En.Lab10.PaperParagraphs)
        {
            paragraph.ShouldNotContain("http", Case.Insensitive);
            paragraph.ShouldNotContain("www.", Case.Insensitive);
            paragraph.ShouldNotContain("doi", Case.Insensitive);
        }
    }

    [Fact]
    public void Paper_IsYearParagraphsAndCitation()
    {
        var paper = En.Lab10.Paper;

        paper.Year.ShouldBe(1973);
        paper.Citation.ShouldBe(AboutText.References[2]);
        paper.Citation.ShouldStartWith("F. Black, M. Scholes, ");
        paper.Paragraphs.ShouldBeSameAs(En.Lab10.PaperParagraphs);
        paper.Paragraphs.ShouldBe(
        [
            "Options are old, but before 1973 nobody could say what one should cost without guessing how fast the "
            + "stock was expected to grow and how much investors disliked risk. Earlier formulas, Paul Samuelson's "
            + "for warrants among them, needed both. Fischer Black and Myron Scholes worked on the problem from the "
            + "late 1960s, and journals at first turned their paper down; the Journal of Political Economy published "
            + "it in 1973, the year the Chicago Board Options Exchange opened as the first exchange for listed stock "
            + "options.",
            "Their insight was that the option can be copied. Holding a certain number of shares, changed continuously "
            + "as the price moves, and borrowing or lending the rest makes a portfolio that pays exactly what the "
            + "option pays. If the copy and the option cost different amounts, buying one and selling the other would "
            + "give a riskless profit, so the option's price is the cost of the copy. That price depends on the "
            + "stock's volatility but not on its expected return. Robert Merton gave another derivation the same year "
            + "and extended it.",
            "Traders took the formula up quickly, and within a few years many carried calculators programmed with it. "
            + "The 1987 crash showed its limit: one volatility no longer fitted options at every strike, the problem "
            + "the Dupire lab takes up. Merton and Scholes received the Nobel Memorial Prize in Economic Sciences in "
            + "1997; Black had died in 1995. The lab prices a call by the formula and by Monte Carlo, and runs the "
            + "copy itself, so the hedge's error can be seen to shrink as it is rebalanced more often.",
        ]);

        En.Catalogue.Lab10Title.ShouldBe("Black–Scholes and replication");
        En.Lab10.Description.ShouldBe(
            "Price a European option with the Black–Scholes formula, check the price by Monte Carlo under the "
            + "risk-neutral measure, and see how closely a delta hedge copies the option when it can trade only at "
            + "discrete dates.");
        En.Catalogue.Lab10Question.ShouldBe(
            "Why does an option have a unique price that does not depend on the expected return, and what happens when "
            + "hedging is not continuous?");
    }

    // Spec Q-052, P2 (DEC-425): the paper section's lead after the essay, then the model and the PDE.
    [Fact]
    public void Paper_EquationsAreLeadModelAndPde()
    {
        En.Lab10.PaperEquations.ShouldBe(
            "The paper's model and its equation: under the real-world measure P the stock has drift μ and volatility "
            + "σ, and the value V(t, S) of any option on it solves the Black–Scholes equation, with the payoff as its "
            + "value at maturity. μ is not in the equation: the hedge that leads to it cancels the stock's move, drift "
            + "included.");
        En.Formulas.Lab10Paper.ShouldBe([En.Formulas.Lab10Model, En.Formulas.Lab10Pde]);
        En.Formulas.Lab10Paper.ShouldAllBe(f => En.Formulas.All.Contains(f));
        En.Formulas.Lab10Theory.ShouldNotContain(En.Formulas.Lab10Model);
        En.Formulas.Lab10Theory.ShouldNotContain(En.Formulas.Lab10Pde);
    }

    [Fact]
    public void Explanation_StatesPriceDoesNotDependOnMu()
    {
        // LAB10-2: the price never reads mu; the Theory, its mu paragraph and the first Try this say so.
        En.Lab10.TheoryLead.ShouldBe(
            "Under the risk-neutral measure Q every asset grows on average at the riskless rate r, so the price of an "
            + "option is its expected payoff under Q, discounted at r. The expected return μ of the real-world measure "
            + "P never enters: the hedge removes the risk that μ would pay for.");
        En.Lab10.TheoryMu.ShouldBe(
            "Change μ on the Price tab: nothing moves. Under P with μ ≠ r, the Monte Carlo average converges to a "
            + "different number, the discounted expected payoff under P. It is not a price: an option sold at it could "
            + "be hedged for a riskless profit.");
        En.Lab10.Theory.ShouldBe([En.Lab10.TheoryMu]);
        En.Lab10.TryThisText("try-mu-moves-nothing").ShouldEndWith(
            "The option's price does not depend on the stock's expected return.");
        En.Lab10.PaperParagraphs.ShouldContain(paragraph => paragraph.Contains("depends on the stock's volatility but not on its expected return"));
        En.Lab10.MuMovesNothingOnPrice.ShouldBe("Moves nothing on this tab.");
        En.Lab10.MuMovesNothingUnderQ.ShouldBe("Moves nothing under Q.");

        En.Lab10.Caveats.ShouldBe(
        [
            "European options on one stock with no dividends; constant r and σ.",
            "The Monte Carlo band is where 95 % of averages of n paths fall; the trace leaves it about one time in twenty.",
            "Greeks: vega per percentage point of σ, theta per year (and per calendar day).",
        ]);
        En.Lab10.WhatYouSee(Lab10Tab.Price).ShouldBe(
            "The curve is the Black–Scholes value of the option for every spot price between a quarter of the strike "
            + "and twice the strike, with the other inputs as set. The dashed line is the payoff at maturity; as T falls "
            + "to 0 the curve sinks onto it. The marker is the value at today's spot S₀. The tick on the spot axis marks "
            + "Ke⁻ʳᵀ, the strike discounted to today.");
        En.Lab10.WhatYouSee(Lab10Tab.MonteCarlo).ShouldBe(
            "Each path draws one price at maturity S_T from the model and pays the option on it. The top chart shows "
            + "the average discounted payoff as paths accumulate, on a log scale, inside the band where 95 % of such "
            + "averages fall, against the Black–Scholes price. The histogram shows where the paths ended, against the "
            + "lognormal density.");
        En.Lab10.WhatYouSee(Lab10Tab.Hedging).ShouldBe(En.Lab10.WhatYouSeeHedging);
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab10.WhatYouSee((Lab10Tab)3));

        // The formulas: d1, d2, C, P and parity as doc 05, then the Monte Carlo price at maturity, the
        // estimate and its standard error.
        En.Formulas.Lab10Theory.ShouldBe(
        [
            En.Formulas.Lab10D1, En.Formulas.Lab10D2, En.Formulas.Lab10Call, En.Formulas.Lab10Put, En.Formulas.Lab10Parity,
            En.Formulas.Lab10TerminalPrice, En.Formulas.Lab10Estimate, En.Formulas.Lab10StandardError,
        ]);
        En.Formulas.Lab10Theory.ShouldAllBe(f => En.Formulas.All.Contains(f));
        En.Formulas.Lab10TerminalPrice.Value.ShouldNotContain("<mi>μ</mi>");
        En.Formulas.Lab10D1.Value.ShouldNotContain("<mi>μ</mi>");
    }

    [Fact]
    public void UnderP_LabelSaysNotTheArbitrageFreePrice()
    {
        En.Lab10.UnderPCaption.ShouldBe("Discounted expected payoff under P: not the arbitrage-free price.");
        En.Lab10.ExpectedUnderP.ShouldBe("Expected under P");
        En.Lab10.MonteCarloUnderPHeading.ShouldBe("Monte Carlo under P");
        En.Lab10.MeasureLabel(Lab10Measure.P).ShouldBe("P (real world)");
        En.Lab10.TryThisText("try-wrong-measure").ShouldContain("That number is not a price");

        // The other captions (the copy's *Captions*): T = 0 wins when sigma = 0 too.
        En.Lab10.PriceCaption(expired: true, noDiffusion: false).ShouldBe("At expiry the value is the payoff.");
        En.Lab10.PriceCaption(expired: false, noDiffusion: true).ShouldBe(
            "With no volatility the price at maturity is certain: the value is its payoff, discounted at r.");
        En.Lab10.PriceCaption(expired: true, noDiffusion: true).ShouldBe(En.Lab10.ExpiredCaption);
        En.Lab10.PriceCaption(expired: false, noDiffusion: false).ShouldBeNull();
        En.Lab10.TerminalNoDiffusionCaption.ShouldBe("With no volatility every path ends at S₀e^{bT}.");
    }

    [Fact]
    public void Units_OnRatesAndVolatilitiesArePercent()
    {
        // Rates and volatilities are fractions in the link and percent on the page (DEC-278).
        foreach (var id in new[] { Lab10.RateId, Lab10.VolatilityId, Lab10.DriftId, Lab10.HedgeVolatilityId, Lab10.CostId })
        {
            En.Lab10.ParameterLabel(id).EndsWith(" (%)", StringComparison.Ordinal).ShouldBeTrue(id);
        }

        foreach (var id in new[] { Lab10.SpotId, Lab10.StrikeId, Lab10.MaturityId, Lab10.PathsId, Lab10.HedgePathsId })
        {
            En.Lab10.ParameterLabel(id).Contains('%', StringComparison.Ordinal).ShouldBeFalse(id);
        }

        En.Lab10.Vega.ShouldBe("Vega (per 1 % of σ)");
        En.Lab10.Theta.ShouldBe("Theta Θ (per year)");
        En.Lab10.ThetaPerCalendarDay("−0.017").ShouldBe("−0.017 per calendar day");
        En.Lab10.PresetLabel("high-volatility").ShouldBe("High volatility (σ = 60 %)");
        Lab10.Definition.Presets.Single(p => p.Id == "high-volatility").Values[Lab10.VolatilityId].ShouldBe(0.6);

        // The work warning names N, its numbers in prose.
        En.Lab10.WorkWarning(200_000).ShouldBe("N = 200" + Nbsp + "000 paths");
        En.Lab10.WorkWarning(Lab10.MonteCarloWorkWarningLevel).ShouldBe("N = 50" + Nbsp + "000 paths");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab10.WorkWarning(-1));

        // The undefined reasons (DEC-276; the copy's *Readouts*).
        En.Lab10.ForUndefined(new NoTimeOrVolatility()).ShouldBe("Needs T > 0 and σ > 0.");
        En.Lab10.ForUndefined(new NeedsAtLeastObservations(1)).ShouldBe("Needs at least 1 path.");
        En.Lab10.ForUndefined(new NeedsAtLeastObservations(2)).ShouldBe("Needs at least 2 paths.");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab10.ForUndefined(new NoFiniteMean()));
        Should.Throw<ArgumentNullException>(() => En.Lab10.ForUndefined(null!));
    }

    [Fact]
    public void TryThisAndPresets_PromiseNoExactOutcome()
    {
        foreach (var id in TryThisIds)
        {
            var text = En.Lab10.TryThisText(id);
            text.ShouldNotContain("always");
            text.ShouldNotMatch(@"exactly\s+\d");

            // A predicted value is hedged; settings are exact.
            foreach (Match value in Regex.Matches(text, @"\d+\.\d+|\d+\s?%|±\d+"))
            {
                if (Settings.Contains(value.Value))
                {
                    continue;
                }

                var before = text[Math.Max(0, value.Index - 12)..value.Index];
                Hedges.ShouldContain(h => before.Contains(h, StringComparison.Ordinal), $"\"{value.Value}\" in {id}");
            }
        }

        // The predicted counts are hedged in words.
        En.Lab10.TryThisText("try-near-expiry").ShouldContain("about 18 days");
        En.Lab10.TryThisText("try-deep-out-of-the-money").ShouldContain("about one path in a hundred");

        // A preset names the model values it sets, nothing it produces.
        foreach (var preset in Lab10.Definition.Presets)
        {
            var label = En.Lab10.PresetLabel(preset.Id);
            var spot = Regex.Match(label, @"S₀ = (?:K = )?(\d+)");
            if (spot.Success)
            {
                NumberFormat.Plain(preset.Values[Lab10.SpotId]).ShouldBe(spot.Groups[1].Value, preset.Id);
            }

            var sigma = Regex.Match(label, @"σ = (\d+) %");
            if (sigma.Success)
            {
                NumberFormat.Plain(preset.Values[Lab10.VolatilityId] * 100).ShouldBe(sigma.Groups[1].Value, preset.Id);
            }

            (spot.Success || sigma.Success).ShouldBeTrue(preset.Id);
        }
    }

    [Fact]
    public void TryThisAndPresets_AreTheDecidedTitlesTextsAndLabels()
    {
        Lab10.Definition.Presets.Select(p => En.Lab10.PresetLabel(p.Id)).ShouldBe(
        [
            "At the money (S₀ = K = 100)", "In the money (S₀ = 120)", "Out of the money (S₀ = 80)",
            "High volatility (σ = 60 %)",
        ]);

        // The Price and Monte Carlo items, in Q-033's order; the Hedging items are
        // Hedging_TryThisTexts_AreVerbatimAndPromiseNoExactOutcome's.
        Lab10.Definition.TryThis.Select(t => t.Id).Take(6).ShouldBe(TryThisIds);
        TryThisIds.Select(En.Lab10.TryThisTitle).ShouldBe(
        [
            "Expected return does not matter", "Close to maturity", "Calls and puts are tied", "Averages find the price",
            "The wrong measure", "Rare payoffs, noisy estimate",
        ]);
        En.Lab10.TryThisText("try-mu-moves-nothing").ShouldBe(
            "μ is set to 25 %. Drag it anywhere from −20 % to 30 %: the price, the Greeks and the curve do not move. "
            + "The option's price does not depend on the stock's expected return.");
        En.Lab10.TryThisText("try-near-expiry").ShouldBe(
            "T = 0.05, about 18 days. The curve hugs the payoff except near the strike, where Gamma Γ is several times "
            + "larger than at T = 1. Drag T back up to 1 and watch the curve lift off the payoff.");
        En.Lab10.TryThisText("try-parity").ShouldBe(
            "The same contract as a put. The parity readout compares C − P with S₀ − Ke⁻ʳᵀ: the difference stays at "
            + "rounding level whatever you drag.");
        En.Lab10.TryThisText("try-monte-carlo-converges").ShouldBe(
            "20" + Nbsp + "000 paths under Q. The running average wanders at first, then settles inside the band around "
            + "the Black–Scholes price; the standard error falls like 1/√n.");
        En.Lab10.TryThisText("try-wrong-measure").ShouldBe(
            "The same paths under P with μ = 20 %. The average still converges, but to the discounted expected payoff "
            + "under P, far above the Black–Scholes price. That number is not a price: an option sold at it could be "
            + "hedged for a riskless profit.");
        En.Lab10.TryThisText("try-deep-out-of-the-money").ShouldBe(
            "A call struck at 160 with S₀ = 100. Only about one path in a hundred ends in the money, so the estimate "
            + "rests on a few hundred paths and its standard error is large next to the price.");

        // The values the texts name are the items' values.
        var items = Lab10.Definition.TryThis.ToDictionary(t => t.Id);
        items["try-mu-moves-nothing"].Values[Lab10.DriftId].ShouldBe(0.25);
        items["try-near-expiry"].Values[Lab10.MaturityId].ShouldBe(0.05);
        items["try-monte-carlo-converges"].Values[Lab10.PathsId].ShouldBe(20_000);
        items["try-wrong-measure"].Values[Lab10.DriftId].ShouldBe(0.2);
        items["try-deep-out-of-the-money"].Values[Lab10.StrikeId].ShouldBe(160);

        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab10.PresetLabel("deep"));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab10.TryThisTitle("try-hedge"));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab10.TryThisText("try-hedge"));

        // The readouts' and charts' words (the copy's *Readouts*, question 9).
        En.Lab10.Price.ShouldBe("Price");
        En.Lab10.PriceTooltip.ShouldBe("Black–Scholes value at S₀.");
        En.Lab10.Delta.ShouldBe("Delta Δ");
        En.Lab10.Gamma.ShouldBe("Gamma Γ");
        En.Lab10.Parity.ShouldBe("Put–call parity");
        En.Lab10.ParityDifference("0.000").ShouldBe("difference 0.000");
        En.Lab10.StandardErrors("1.2").ShouldBe("1.2 standard errors");
        En.Lab10.PriceAxisY.ShouldBe("Option value");
        En.Lab10.ConvergenceAxisY.ShouldBe(En.Lab10.PriceAxisY);
        En.Lab10.ConvergenceHeading.ShouldBe("Monte Carlo estimate");
        En.Lab10.DistributionHeading.ShouldBe("Distribution of S_T");
        En.Lab10.DistributionAxisX.ShouldBe("Price at maturity S_T");
        En.Lab10.Below(3).ShouldBe("◂ 3 below");
        En.Lab10.Above(1_200).ShouldBe("above 1" + Nbsp + "200 ▸");
    }

    // The string members of a text class: its constants and its string properties on the instance.
    private static IEnumerable<(string Name, string Value)> StringMembers(Type type, object instance) =>
        type.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (f.Name, (string)f.GetRawConstantValue()!))
            .Concat(type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.PropertyType == typeof(string))
                .Select(p => (p.Name, (string)p.GetValue(instance)!)));

    [Fact]
    public void Copy_HasNoSpacedHyphenDash()
    {
        // C8: LAB10's copy uses colons and commas, never " - " as a prose dash, and "—" only for an
        // undefined readout, which NumberFormat writes.
        var copy = StringMembers(typeof(Lab10Text), En.Lab10)
            .Where(member => !Shared.Contains(member.Name))
            .Select(member => member.Value)
            .Concat(En.Lab10.Theory)
            .Concat(En.Lab10.Caveats)
            .Concat(Lab10.Definition.Presets.Select(p => En.Lab10.PresetLabel(p.Id)))
            .Concat(TryThisIds.Select(En.Lab10.TryThisTitle))
            .Concat(TryThisIds.Select(En.Lab10.TryThisText))
            .Concat(Lab10.Definition.Parameters.Select(p => En.Lab10.ParameterLabel(p.Id)))
            .Concat(En.Lab10.PaperParagraphs)
            .Concat([En.Lab10.WorkWarning(200_000), En.Lab10.TabLabel(Lab10Tab.Price)])
            .Concat([En.Methodology.StreamsLab10, En.Methodology.BlackScholesPricing])
            .Concat(En.Lab10.HedgingTheory)
            .Concat(En.Lab10.HedgingCaveats)
            .Concat(HedgeTryThisIds.Select(En.Lab10.TryThisTitle))
            .Concat(HedgeTryThisIds.Select(En.Lab10.TryThisText))
            .Concat([En.Lab10.HedgeWorkWarning(500, 252), En.Lab10.TabLabel(Lab10Tab.Hedging)])
            .Concat([En.Methodology.StreamsLab10Hedge, En.Methodology.DeltaHedging])
            .ToList();

        copy.Count.ShouldBeGreaterThan(60);
        copy.ShouldContain(En.Lab10.PaperEquations);
        foreach (var text in copy)
        {
            text.Contains(" - ", StringComparison.Ordinal).ShouldBeFalse(text);
            text.Contains('—', StringComparison.Ordinal).ShouldBeFalse(text);
        }
    }

    // LAB10-6 (spec Q-036, the copy's *Hedging tab*): a discrete hedge leaves a residual error that
    // only continuous trading removes; the tab's labels, What you see, Theory, formulas, caveats,
    // headings, axes and captions verbatim.
    [Fact]
    public void Hedging_ExplanationStatesDiscreteResidualAndContinuousTrading()
    {
        En.Lab10.TabLabel(Lab10Tab.Hedging).ShouldBe("Hedging");
        En.Lab10.HedgingHeading.ShouldBe("Delta hedging under P");
        En.Lab10.WhatYouSee(Lab10Tab.Hedging).ShouldBe(
            "The top rows follow path 1, one simulated price under the real-world measure P: the price; the value of the "
            + "hedge, the premium received for the option invested in Δ shares and cash and rebalanced at the chosen "
            + "frequency, against the option's model value; and the delta Δ held. Below, the hedge error over all M paths: "
            + "the hedge's value minus the option's. The small chart compares the spread of that error for the four "
            + "frequencies with an approximate rule.");
        En.Lab10.TheoryHedging.ShouldBe(
            "Black and Scholes priced the option by building it from shares and cash, rebalanced continuously. Real hedges "
            + "trade at discrete dates, so a residual error remains; its spread falls roughly like one over the square "
            + "root of the number of rebalances, and only continuous trading removes it. With transaction costs every "
            + "trade pays, so the mean error sinks below zero, and further the more often the hedge trades. Pricing and "
            + "hedging with a volatility σₕ other than the true σ moves the mean error away from zero: above it when σₕ "
            + "is too high, below it when too low.");
        En.Lab10.HedgingTheory.ShouldBe([En.Lab10.TheoryHedging]);
        En.Lab10.TheoryHedging.ShouldContain("a residual error remains");
        En.Lab10.TheoryHedging.ShouldContain("only continuous trading removes it");

        // The formulas: the self-financing rule, the cash growth, the error and the reference.
        En.Formulas.Lab10HedgeTheory.ShouldBe(
        [
            En.Formulas.Lab10HedgeSelfFinancing, En.Formulas.Lab10HedgeCashGrowth, En.Formulas.Lab10HedgeError,
            En.Formulas.Lab10HedgeReference,
        ]);
        En.Formulas.Lab10HedgeTheory.ShouldAllBe(f => En.Formulas.All.Contains(f));
        En.Formulas.Lab10HedgeSelfFinancing.Value.ShouldContain("<mi>κ</mi>");
        En.Formulas.Lab10HedgeReference.Value.ShouldContain("<msqrt><mi>n</mi></msqrt>");
        En.Lab10.HedgeReferenceNote.ShouldBe("With vega at the true σ and n the number of rebalances.");

        En.Lab10.HedgingCaveats.ShouldBe(
        [
            "The model value uses σₕ: the hedger marks the option to its own model.",
            "The error before maturity is the hedge's value minus the model value; at maturity it is against the payoff.",
            "The reference is Kamal and Derman's approximation for an option near the money, hedged at the true "
            + "volatility with no costs; elsewhere it is rougher.",
            "Costs are paid on every trade, the first purchase of Δ₀ shares included; the shares held at maturity are "
            + "not sold, so no cost is paid then.",
            "Only path 1 is drawn; the histogram and readouts count all M paths.",
        ]);

        // The headings and axes (the copy's *Hedging names, headings and axes*).
        (En.Lab10.HedgePriceHeading, En.Lab10.HedgeTimeAxisX, En.Lab10.HedgePriceAxisY)
            .ShouldBe(("Price S", "Time t (years)", "Price S"));
        (En.Lab10.HedgeValueHeading, En.Lab10.HedgeValueAxisY).ShouldBe(("Hedge and model value", "Value"));
        (En.Lab10.HedgeDeltaHeading, En.Lab10.HedgeDeltaAxisY).ShouldBe(("Delta Δ", "Delta Δ"));
        (En.Lab10.HedgeErrorHeading, En.Lab10.HedgeErrorAxisX, En.Lab10.HedgeErrorAxisY)
            .ShouldBe(("Hedge error", "Hedge error e", "Density"));
        (En.Lab10.SpreadHeading, En.Lab10.SpreadAxisX, En.Lab10.SpreadAxisY)
            .ShouldBe(("Spread against rebalances", "Rebalances", "Spread of e"));
        Lab10Text.HedgeErrorGapLabel.ShouldBe("e");
        En.Lab10.SpreadReferenceLabel.ShouldBe("≈ Kamal–Derman");

        // The captions (the copy's *Charts*): against the model value before maturity, the payoff at it.
        En.Lab10.HedgeErrorCaption(atMaturity: false, 0.5).ShouldBe(
            "At t = 0.500 years: the hedge's value minus the option's model value.");
        En.Lab10.HedgeErrorCaption(atMaturity: true, 1).ShouldBe("At maturity: the hedge's value minus the payoff.");
        const string Reference = " Dashed: Kamal and Derman's approximate rule for the spread at maturity, near the money.";
        En.Lab10.SpreadCaption(0, 252, 500, 0).ShouldBe(
            "At t = 0 every path has the same error, so there is no spread yet." + Reference);
        En.Lab10.SpreadCaption(126, 252, 500, 0.5).ShouldBe(
            "At t = 0.500 years: the spread so far, against the rebalances so far." + Reference);
        En.Lab10.SpreadCaption(252, 252, 500, 1).ShouldBe(
            "At maturity: the spread of the hedge error against the number of rebalances." + Reference);

        // M = 1 wins over every k.
        foreach (var k in new[] { 0, 126, 252 })
        {
            En.Lab10.SpreadCaption(k, 252, 1, k / 252.0).ShouldBe("Needs at least 2 paths." + Reference);
        }
    }

    [Fact]
    public void Hedging_DisabledReasonIsVerbatim()
    {
        En.Lab10.HedgingDisabled.ShouldBe("Hedging needs a maturity T > 0 and a volatility σ > 0.");
        En.Lab10.HedgingDisabledReason.ShouldBe("Needs T > 0 and σ > 0.");
        En.Lab10.ForUndefined(new NoTimeOrVolatility()).ShouldBe(En.Lab10.HedgingDisabledReason);

        // The summary, the DEC-54 summary and the announcement say it with no lead (T = 0 and sigma = 0).
        var hedging = Lab10Parameters.From(Lab10.Definition.Defaults()) with { Tab = Lab10Tab.Hedging, HedgePaths = 2 };
        foreach (var parameters in new[] { hedging with { Maturity = 0 }, hedging with { Volatility = 0, HedgeVolatility = 0 } })
        {
            var snapshot = new Lab10HedgeRun(parameters, Seed.Default).Snapshot(0);
            snapshot.IsDisabled.ShouldBeTrue();
            En.Lab10.HedgingSummary(parameters, snapshot, parameters.Spot, double.NaN, double.NaN)
                .ShouldBe(En.Lab10.HedgingDisabled);
            En.Lab10.HedgingAboveLevelSummary(parameters).ShouldBe(En.Lab10.HedgingDisabled);
            En.Lab10.HedgingAnnouncement(parameters, snapshot, lead: true).ShouldBe(En.Lab10.HedgingDisabled);
        }
    }

    // C6: the mean error is close to 0 with sigma_h = sigma and no costs; costs are paid on every trade.
    [Fact]
    public void Hedging_MeanErrorNoteAndCostCaveat_AreVerbatim()
    {
        En.Lab10.MeanHedgeError.ShouldBe("Mean hedge error");
        Lab10Text.MeanHedgeErrorTarget.ShouldBe("0");
        En.Lab10.MeanHedgeErrorNote.ShouldBe("Close to 0 when σₕ = σ and there are no costs.");
        En.Lab10.HedgingCaveats.ShouldContain(
            "Costs are paid on every trade, the first purchase of Δ₀ shares included; the shares held at maturity are "
            + "not sold, so no cost is paid then.");

        // The other readouts (the copy's *Readouts*).
        En.Lab10.Time.ShouldBe("Time");
        En.Lab10.TimeProgress(0.5, 1).ShouldBe(En.Lab08.TimeProgress(0.5, 1));
        En.Lab10.StepOfSteps(126, 252).ShouldBe(En.Lab08.StepOfSteps(126, 252));
        En.Lab10.Rebalances.ShouldBe("Rebalances");
        En.Lab10.Premium.ShouldBe("Premium V₀");
        En.Lab10.PremiumTooltip.ShouldBe("The model price at σₕ received for the option.");
        En.Lab10.HedgeErrorSpread.ShouldBe("Spread of hedge error");
        En.Lab10.HedgeErrorSpreadTarget.ShouldBe("≈ reference at maturity");
        En.Lab10.NeedsTwoPaths.ShouldBe("Needs at least 2 paths.");
    }

    // DEC-274 (spec Q-033), Q-010: verbatim, and a predicted value is hedged; settings are exact.
    [Fact]
    public void Hedging_TryThisTexts_AreVerbatimAndPromiseNoExactOutcome()
    {
        Lab10.Definition.TryThis.Select(t => t.Id).Skip(TryThisIds.Length).ShouldBe(HedgeTryThisIds);
        HedgeTryThisIds.Select(En.Lab10.TryThisTitle).ShouldBe(
            ["A weekly hedge", "Trade more, miss less", "Hedging with the wrong volatility", "Costs push the other way"]);
        En.Lab10.TryThisText("try-hedge-weekly").ShouldBe(
            "100 sellers of the same option each hedge it weekly along their own price path under P. The errors centre "
            + "near 0, with a spread close to the approximate rule and small next to the premium.");
        En.Lab10.TryThisText("try-hedge-daily").ShouldBe(
            "The same paths hedged daily: about five times as many trades, and the spread of the error falls by more "
            + "than half. Only continuous trading would remove it.");
        En.Lab10.TryThisText("try-wrong-hedge-volatility").ShouldBe(
            "The hedger prices and hedges with σₕ = 30 % while the stock moves with σ = 20 %. The mean error moves away "
            + "from 0, here above it, because the option turned out cheaper than the hedger assumed. Set σₕ below σ to "
            + "see the opposite.");
        En.Lab10.TryThisText("try-costs").ShouldBe(
            "Daily hedging with a cost of 0.5 % on every trade. The mean error sinks well below 0, because every trade "
            + "pays, and the spread widens too. Try weekly or monthly: fewer trades cost less, but each one misses more.");

        foreach (var id in HedgeTryThisIds)
        {
            var text = En.Lab10.TryThisText(id);
            text.ShouldNotContain("always");
            text.ShouldNotMatch(@"exactly\s+\d");
            foreach (Match value in Regex.Matches(text, @"\d+\.\d+|\d+\s?%|±\d+"))
            {
                HedgeSettings.ShouldContain(value.Value, $"\"{value.Value}\" in {id}");
            }
        }

        // The values the texts name are the items' values.
        var items = Lab10.Definition.TryThis.ToDictionary(t => t.Id);
        items["try-hedge-weekly"].Values[Lab10.HedgePathsId].ShouldBe(100);
        items["try-hedge-weekly"].Values[Lab10.RebalancingId].ShouldBe((int)Lab10Rebalancing.Weekly);
        items["try-hedge-daily"].Values[Lab10.RebalancingId].ShouldBe((int)Lab10Rebalancing.Daily);
        items["try-wrong-hedge-volatility"].Values[Lab10.HedgeVolatilityChoiceId].ShouldBe(Lab10.Own);
        items["try-wrong-hedge-volatility"].Values[Lab10.HedgeVolatilityId].ShouldBe(0.3);
        items["try-wrong-hedge-volatility"].Values[Lab10.VolatilityId].ShouldBe(0.2);
        items["try-costs"].Values[Lab10.CostId].ShouldBe(0.005);
        items["try-costs"].Values[Lab10.RebalancingId].ShouldBe((int)Lab10Rebalancing.Daily);
    }

    // The copy's *Work warning*: LAB08's format, "M × n = {total} path-steps", n the step count.
    [Fact]
    public void Hedging_WorkWarning_ShowsPathsTimesSteps()
    {
        En.Lab10.HedgeWorkWarning(500, 252).ShouldBe("M × n = 126" + Nbsp + "000 path-steps");
        En.Lab10.HedgeWorkWarning(100, Lab10.HedgeSteps(1)).ShouldBe(
            $"M × n = {NumberFormat.Prose.WorkTotal(Lab10.HedgeWorkWarningLevel)} path-steps");
        En.Lab10.HedgeWorkWarning(2_000, 756).ShouldBe($"M × n = {NumberFormat.Prose.WorkTotal(1_512_000)} path-steps");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab10.HedgeWorkWarning(-1, 252));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab10.HedgeWorkWarning(500, -1));
    }
}
