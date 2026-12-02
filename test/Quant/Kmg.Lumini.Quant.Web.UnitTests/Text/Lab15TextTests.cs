using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// LAB15's copy (spec Q-069, "Q-069 copy - the LAB15 page, Smile tab"): what rho, xi, kappa and theta
// do to the smile and the characteristic function LAB12 inverts (LAB15-6), the formulas in their
// order (rule 11), the undefined reasons, Try this and the presets, the paper header, the
// shared-model line (FIN-05), the Feller readout (LAB15-4), the caveats and the variances'
// approximate volatility (rule 6).
public class Lab15TextTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static Lab15Parameters Defaults() => Lab15Parameters.From(Lab15.Definition.Defaults());

    [Fact]
    public void Explanation_StatesWhatRhoXiKappaThetaDoToTheSmile()
    {
        En.Lab15.TheoryDynamics.ShouldBe(
            "Under the risk-neutral measure the stock and its variance move together: dS = r S dt + √v S dW^S, "
            + "dv = κ(θ − v) dt + ξ √v dW^v, with correlation ρ between the two shocks.");
        En.Lab15.TheoryParameters.ShouldBe(
            "v₀ is today's variance and θ the long-run variance it is pulled towards at speed κ; ξ, the vol of vol, "
            + "sets how much the variance itself moves.");

        En.Lab15.Theory.Select(paragraph => paragraph.Title).ShouldBe(
        [
            "ρ sets the skew.", "ξ sets the curvature.", "κ and θ set the term structure.", "The Feller condition",
            "How the prices are computed.",
        ]);
        En.Lab15.Theory[0].Text.ShouldBe(
            "With ρ < 0 the variance rises when the stock falls, so low strikes are worth more than Black–Scholes says "
            + "and the smile slopes down. With ρ > 0 it slopes up; with ρ = 0 it is symmetric.");
        En.Lab15.Theory[1].Text.ShouldBe(
            "A larger vol of vol fattens both tails of the stock's distribution and deepens the smile; as ξ approaches "
            + "0 the variance follows a fixed path and the smile flattens in strike, as in Black–Scholes.");
        En.Lab15.Theory[2].Text.ShouldBe(
            "At-the-money volatility starts near √v₀ and moves towards √θ; a large κ gets there quickly, and longer "
            + "maturities show smaller smiles because the variance has time to average out.");
        En.Lab15.Theory[3].Text.ShouldBe(
            "2κθ ≥ ξ² keeps the variance away from 0. Realistic parameters often break it; the model still prices, but "
            + "simulated variance touches 0 (the Paths tab).");
    }

    [Fact]
    public void Formulas_ShowHestonP1P2ThenLewisIntegral()
    {
        // In the copy's order: the SDEs, Heston's price with its note, Lewis's integral under its lead.
        En.Formulas.Lab15Theory.ShouldBe([En.Formulas.Lab15Dynamics, En.Formulas.Lab15Price, En.Formulas.Lab15LewisIntegral]);

        En.Formulas.Lab15Dynamics.Value.ShouldContain("<mi>κ</mi><mo>(</mo><mi>θ</mi><mo>−</mo><mi>v</mi><mo>)</mo>");
        En.Formulas.Lab15Dynamics.Value.ShouldContain("<mo>=</mo><mi>ρ</mi><mi>d</mi><mi>t</mi>");
        En.Formulas.Lab15Price.Value.ShouldContain("<msub><mi>P</mi><mn>1</mn></msub><mo>−</mo><mi>K</mi>");
        En.Formulas.Lab15Price.Value.ShouldEndWith("<msub><mi>P</mi><mn>2</mn></msub></mrow></math>");
        En.Formulas.Lab15LewisIntegral.Value.ShouldContain("<munderover><mo>∫</mo><mn>0</mn><mi>∞</mi></munderover>");
        En.Formulas.Lab15LewisIntegral.Value.ShouldContain("<mi>φ</mi><mo>(</mo><mi>u</mi><mo>−</mo><mi>i</mi><mo>/</mo><mn>2</mn><mo>)</mo>");
        En.Formulas.Lab15LewisIntegral.Value.ShouldContain(
            "<mi>F</mi><mo>=</mo><msub><mi>S</mi><mn>0</mn></msub><msup><mi>e</mi><mrow><mi>r</mi><mi>T</mi></mrow></msup>");

        En.Lab15.PriceFormulaNote.ShouldBe("P₁, P₂: probabilities recovered from the characteristic function (Heston 1993)");
        En.Lab15.LewisFormulaLead.ShouldBe("Computed here as one integral (Lewis):");
    }

    [Fact]
    public void Explanation_NamesTheCharacteristicFunctionThatLab12Inverts()
    {
        En.Lab15.TheoryPricingTitle.ShouldBe("How the prices are computed.");
        En.Lab15.Theory[4].Text.ShouldBe(
            "The characteristic function of ln S_T is known in closed form; one numerical integral over it gives each "
            + "call price, and inverting Black–Scholes gives the implied volatility. The same characteristic function "
            + "is what Carr–Madan's FFT inverts in LAB12, for a whole strip of strikes at once.");
        En.Lab15.TheoryPricing.ShouldContain("Carr–Madan's FFT inverts in LAB12");
    }

    [Fact]
    public void Undefined_ReasonsAreVerbatim()
    {
        En.Lab15.ForUndefined(new NoImpliedVolatility()).ShouldBe("No implied volatility for this price.");
        En.Lab15.NoImpliedVolatilityReason.ShouldBe("No implied volatility for this price.");
        En.Lab15.NoData.ShouldBe("No implied volatility for these parameters.");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab15.ForUndefined(new NeedsAtLeastObservations(3)));
        Should.Throw<ArgumentNullException>(() => En.Lab15.ForUndefined(null!));

        // The announcement reads an undefined value as its reason, and no value at all as NoData's.
        En.Lab15.Announcement(1, null, null, fellerHolds: false, 3).ShouldBe(
            "At T = 1, at-the-money implied volatility No implied volatility for this price., skew No implied "
            + "volatility for this price.. Feller condition violated: variance can reach 0. 3 of 580 cells have no "
            + "implied volatility.");
        En.Lab15.Announcement(1, "19.6 %", "+4.1 pp", fellerHolds: true, 0).ShouldBe(
            "At T = 1, at-the-money implied volatility 19.6 %, skew +4.1 pp. Feller condition holds. 0 of 580 cells "
            + "have no implied volatility.");
    }

    [Fact]
    public void TryThisAndPresets_AreVerbatim()
    {
        Lab15.Definition.Presets.Select(preset => En.Lab15.PresetLabel(preset.Id)).ShouldBe(
            ["Equity skew", "Symmetric smile", "Near Black–Scholes", "Rising term structure"]);

        // The Smile tab's items (the Paths items are PathsTryThisAndReadouts_AreVerbatim's).
        var smile = Lab15.Definition.TryThis.Where(item => item.Values[Lab15.TabId] == Lab15.Smile).Select(item => item.Id).ToList();
        smile.ShouldBe(["try-flip-skew", "try-vol-of-vol", "try-fast-reversion", "try-falling-term", "try-black-scholes"]);
        smile.Select(En.Lab15.TryThisTitle).ShouldBe(
            ["Flip the skew", "More vol of vol", "Fast mean reversion", "Falling term structure", "Back to Black–Scholes"]);
        smile.Select(En.Lab15.TryThisText).ShouldBe(
        [
            "Set ρ to +0.6: the smile now slopes up. ρ sets the sign of the skew.",
            "Raise ξ to 1.2: the smile curves more strongly, and with ρ at −0.7 the low strikes rise the most.",
            "Set κ to 8: the term structure reaches √θ almost at once and the long smiles flatten.",
            "Start at v₀ = 0.09: at-the-money volatility falls from about 30 % towards 20 %.",
            "Set ξ to 0.01 and ρ to 0: an almost flat smile at 20 %.",
        ]);
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab15.TryThisTitle("try-unknown"));
    }

    // Spec Q-070 copy, *Try this (Paths items)* and *Paths readouts*: verbatim, the undefined
    // reasons and the quadrature-bound line (DEC-588) included.
    [Fact]
    public void PathsTryThisAndReadouts_AreVerbatim()
    {
        var paths = Lab15.Definition.TryThis.Where(item => item.Values[Lab15.TabId] == Lab15.Paths).Select(item => item.Id).ToList();
        paths.ShouldBe(["try-variance-hits-zero"]);
        paths.Select(En.Lab15.TryThisTitle).ShouldBe(["Variance hits zero"]);
        paths.Select(En.Lab15.TryThisText).ShouldBe(
        [
            "Set ξ to 1 and κ to 1: the Feller condition fails (2κθ = 0.08 < ξ² = 1), highlighted paths show variance "
            + "touching 0, and the share readout rises.",
        ]);

        En.Lab15.MonteCarloPrice.ShouldBe("Monte Carlo price at K");
        En.Lab15.PlusMinusStandardError.ShouldBe("± SE");
        En.Lab15.SemiClosedPrice.ShouldBe("Semi-closed-form price at K");
        En.Lab15.ErrorInStandardErrors.ShouldBe("Error in standard errors");
        En.Lab15.ZeroShare.ShouldBe("Paths whose variance reached 0");
        En.Lab15.ForUndefined(new NeedsAtLeastObservations(1)).ShouldBe("Needs at least 1 path.");
        En.Lab15.ForUndefined(new NeedsAtLeastObservations(2)).ShouldBe("Needs at least 2 paths.");
        En.Lab15.QuadratureBound("0.0001").ShouldBe("Quadrature error at most 0.0001");

        // The tabs, Smile then Paths, and the strike beside K/S₀.
        En.Lab15.TabLabel(Lab15Tab.Smile).ShouldBe("Smile");
        En.Lab15.TabLabel(Lab15Tab.Paths).ShouldBe("Paths");
        En.Lab15.CheckStrike(Defaults() with { CheckMoneyness = 1.37 }).ShouldBe(137);
        En.Lab15.CheckStrikePrice(137).ShouldBe("K = 137");
    }

    // Spec Q-070 copy, *Paths tab: What you see*: one item per chart, then the check (K on every
    // LAB15 string, open question 19).
    [Fact]
    public void PathsWhatYouSee_IsVerbatim()
    {
        En.Lab15.PathsWhatYouSee.ShouldBe(
        [
            "The top chart shows the first 50 simulated stock paths under the risk-neutral measure; a path drawn in "
            + "the highlight colour had its variance reach 0 somewhere.",
            "The middle chart shows the same paths' variance, pulled towards θ (dashed). Variance is never drawn below "
            + "0: the simulation uses only its positive part. Even when the Feller condition holds a few paths can "
            + "touch 0: the exact process would not, but a time step can overshoot. The share of paths that reach 0 "
            + "depends on the steps per year and shrinks as they grow.",
            "The bottom chart compares the distribution of ln S_T over all paths with the normal curve Black–Scholes "
            + "would give at the at-the-money implied volatility. With ρ < 0 the left tail is heavier; with a large ξ "
            + "both are.",
            "The check prices one call at K by simulation and by the semi-closed form. The simulation's error shrinks "
            + "like 1/√paths; the semi-closed form does not depend on the seed.",
        ]);

        // The Smile tab's block is unchanged.
        En.Lab15.WhatYouSee.Count.ShouldBe(3);
    }

    // DEC-586: the Paths "What you see" says why paths reach 0 although Feller holds, and that the
    // share depends on the steps per year; no estimated percentage.
    [Fact]
    public void PathsWhatYouSee_SaysTheZeroShareDependsOnSteps()
    {
        var variance = En.Lab15.PathsWhatYouSee[1];
        variance.ShouldContain("Even when the Feller condition holds a few paths can touch 0");
        variance.ShouldContain("a time step can overshoot");
        variance.ShouldContain("depends on the steps per year and shrinks as they grow");
        En.Lab15.PathsWhatYouSee.ShouldAllBe(item => !item.Contains('%'));
    }

    // Spec Q-070 copy, *Paths panel* (DEC-585): each rung of the steps ladder has its name; an
    // off-rung value has none and shows as a bare number.
    [Fact]
    public void StepsRungName_NamesEveryRungAndNoOther()
    {
        Lab15Controls.StepsLadder.Select(rung => En.Lab15.StepsRungName((int)rung)).ShouldBe(
            ["12 · monthly", "52 · weekly", "126 · every 2 days", "252 · daily", "504 · twice daily"]);

        foreach (var steps in new[] { 13, 51, 100, 125, 127, 251, 253, 503 })
        {
            En.Lab15.StepsRungName(steps).ShouldBeNull($"{steps}");
        }
    }

    [Fact]
    public void Paper_IsYearEssayAndCitation()
    {
        var paper = En.Lab15.Paper;

        paper.Year.ShouldBe(1993);
        paper.CitationLanguage.ShouldBe("en");
        paper.Citation.ShouldBe(
            "S. L. Heston, A closed-form solution for options with stochastic volatility with applications to bond and "
            + "currency options, The Review of Financial Studies 6(2), 327–343, 1993.");
        paper.Citation.ShouldNotContain("http");
        paper.Paragraphs.ShouldBeSameAs(En.Lab15.PaperParagraphs);
        paper.Paragraphs.Count.ShouldBe(3);
        paper.Paragraphs[0].ShouldStartWith("By the late 1980s traders knew that Black–Scholes was missing something.");
        paper.Paragraphs[1].ShouldEndWith(
            "The correlation produced the skew; the volatility of variance produced the curvature of the smile.");
        paper.Paragraphs[2].ShouldEndWith(
            "the method Carr and Madan turned into an FFT six years later, in the last lab of this group.");
    }

    [Fact]
    public void SharedModelLine_YearSingularAtOneAndPercentRate()
    {
        En.Lab15.SharedModelLine(Defaults()).ShouldBe(
            "European call prices · Heston model under Q, no dividends · S₀ = 100 · r = 3 % · v₀ = 0.04 · θ = 0.04 · "
            + "κ = 2 · ξ = 0.3 · ρ = −0.7 · T = 1 year");
        En.Lab15.SharedModelLine(Defaults() with { Maturity = 2.5, Rate = 0.031 }).ShouldEndWith("· T = 2.5 years");
        En.Lab15.SharedModelLine(Defaults() with { Rate = 0.031 }).ShouldContain("· r = 3.1 % ·");
    }

    [Fact]
    public void Feller_TextsAreVerbatim()
    {
        En.Lab15.FellerComparison("0.16", "0.09").ShouldBe("2κθ = 0.16 vs ξ² = 0.09");
        En.Lab15.FellerHolds.ShouldBe("Feller condition holds");
        En.Lab15.FellerViolated.ShouldBe("Feller condition violated: variance can reach 0");

        // The line follows the theory's condition 2κθ ≥ ξ² (LAB15-4).
        var defaults = Lab15Theory.For(Defaults());
        defaults.FellerHolds.ShouldBeTrue();
        En.Lab15.FellerLine(defaults.FellerHolds).ShouldBe("Feller condition holds");
        var violated = Lab15Theory.For(Defaults() with { VolOfVol = 1 });
        violated.FellerHolds.ShouldBeFalse();
        En.Lab15.FellerLine(violated.FellerHolds).ShouldBe("Feller condition violated: variance can reach 0");
    }

    [Fact]
    public void Caveats_AreVerbatim()
    {
        En.Lab15.Caveats.ShouldBe(
        [
            "European calls on one stock with no dividends and a constant rate; the model is stated under Q only.",
            "An implied volatility needs a price with time value that the pricer can compute accurately: where the "
            + "out-of-the-money option is worth less than 10⁻⁹ of the spot (far from the money at short maturities), "
            + "is too small for the pricer's accuracy (very small variance with a large vol of vol), or no volatility "
            + "reproduces its price, the readout shows — and the surface cell is hatched (DEC-533).",
            "A violated Feller condition does not stop the pricing: the formula holds either way, and no parameter is "
            + "clamped.",
            "The prices and implied volatilities do not depend on the seed.",
        ]);
    }

    [Fact]
    public void ApproximateVolatility_IsRootVarianceInPercentOneDecimal()
    {
        En.Lab15.ApproximateVolatility(0.04).ShouldBe("≈ 20.0 % vol");
        En.Lab15.ApproximateVolatility(0.02).ShouldBe("≈ 14.1 % vol");
        En.Lab15.ApproximateVolatility(0.06).ShouldBe("≈ 24.5 % vol");
        En.Lab15.ApproximateVolatility(0.25).ShouldBe("≈ 50.0 % vol");

        // The summary's √v₀ and √θ read the same digits.
        var summary = En.Lab15.Summary(Defaults() with { InitialVariance = 0.02, LongRunVariance = 0.06 }, 0);
        summary.ShouldContain("starting at √v₀ = 14.1 % and moving towards √θ = 24.5 % in the long run.");
        summary.ShouldContain("at maturities T = 1, 0.5 and 0.25.");
        summary.ShouldEndWith("0 of 580 cells have no implied volatility.");
    }

    // Spec Q-070 review R1-5: one path below the histogram's range reads "1 path lies below".
    [Fact]
    public void PathsSummary_OnePathBelowRange_IsSingular()
    {
        var parameters = Defaults() with
        {
            Tab = Lab15Tab.Paths, Paths = 100, StepsPerYear = 12, VolOfVol = 1, MeanReversion = 1,
        };
        var run = new Lab15Run(parameters, new Seed(4));
        run.Fill(5, 5);
        var snapshot = run.Snapshot(5);
        snapshot.Paths!.LogTerminal.Below.ShouldBe(1);
        snapshot.Paths.LogTerminal.Above.ShouldBe(0);

        var summary = En.Lab15.PathsSummary(parameters, snapshot, 0);

        summary.ShouldContain("; 1 path lies below and 0 above its range.");
        summary.ShouldNotContain("paths lie");
    }
}
