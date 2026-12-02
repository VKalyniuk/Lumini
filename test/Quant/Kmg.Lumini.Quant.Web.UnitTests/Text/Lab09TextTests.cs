using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// LAB09's copy (spec Q-031, "Q-031 - LAB09 page copy"): the undefined reasons (Q-030 *Domain* 5, F6),
// LAB09-1 in the Theory, the Q-010 rule that presets and Try this promise no exact outcome, the
// five Try-this items (Q-030 question 9), the summary, the announcement and the paper header.
public class Lab09TextTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // The group separator of a number in sans running text (DEC-183).
    private const string Nbsp = " ";

    private static readonly string[] Hedges = ["about", "About", "near", "close to", "≈"];

    // A value that is a setting, not a predicted outcome: the significance level 5 %, try-true-alpha's
    // alpha 0.5 % and s_eps 2 %, try-diversifiable's s_eps 10 %.
    private static readonly string[] Settings = ["5 %", "0.5", "2 %", "10 %"];

    private static readonly Lab09Parameters Defaults = new(0.006, 0.045, 1.2, 0, 0.05, 0.0025, 120, false);

    [Fact]
    public void Undefined_Reasons_AreVerbatim()
    {
        En.Lab09.ForUndefined(new NeedsAtLeastObservations(2)).ShouldBe("Needs at least 2 months.");
        En.Lab09.ForUndefined(new NeedsAtLeastObservations(3)).ShouldBe("Needs at least 3 months.");
        En.Lab09.ForUndefined(new NoSpread()).ShouldBe("The market returns have no spread.");
        En.Lab09.ForUndefined(new NoSpread(), Lab09NoSpread.Market).ShouldBe("The market returns have no spread.");
        En.Lab09.ForUndefined(new NoSpread(), Lab09NoSpread.Residuals).ShouldBe("The residuals have no spread.");
        En.Lab09.ForUndefined(new NoSpread(), Lab09NoSpread.Asset).ShouldBe("The asset returns have no spread.");
        En.Lab09.ForUndefined(new NoSpread(), Lab09NoSpread.Theory).ShouldBe("The asset has no variance: β = 0 and s_ε = 0.");

        // The copy names no one-month reason: at k = 0 every value LAB09 shows needs two months.
        En.Lab09.ForUndefined(new NeedsAtLeastObservations(1)).ShouldBe("Needs at least 2 months.");

        // A cause only matters for no spread.
        En.Lab09.ForUndefined(new NeedsAtLeastObservations(3), Lab09NoSpread.Theory).ShouldBe("Needs at least 3 months.");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab09.ForUndefined(new NeedsAtLeastObservations(4)));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab09.ForUndefined(new NoFiniteMean()));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab09.ForUndefined(new NoSpread(), (Lab09NoSpread)9));

        // The engine's reasons read so: k = 0, then k = 1 (two months), then k = 2 (three months).
        var run = new Lab09Run(Defaults with { Periods = 12 }, Seed.Default);
        var start = run.Snapshot(0);
        En.Lab09.ForUndefined(start.Beta.Reason!).ShouldBe("Needs at least 2 months.");
        En.Lab09.ForUndefined(start.RSquared.Reason!).ShouldBe("Needs at least 2 months.");
        En.Lab09.ForUndefined(run.Snapshot(1).Alpha.Reason!).ShouldBe("Needs at least 2 months.");
        var two = run.Snapshot(2);
        two.Beta.IsDefined.ShouldBeTrue();
        En.Lab09.ForUndefined(two.BetaStandardError.Reason!).ShouldBe("Needs at least 3 months.");
        En.Lab09.ForUndefined(two.AlphaT.Reason!).ShouldBe("Needs at least 3 months.");

        // Beta 0 and s_eps 0: the theory R² has no spread, read as the theory case.
        var flat = Lab09Theory.For(Defaults with { Beta = 0, IdiosyncraticVolatility = 0 });
        En.Lab09.ForUndefined(flat.RSquared.Reason!, Lab09NoSpread.Theory).ShouldBe("The asset has no variance: β = 0 and s_ε = 0.");
    }

    [Fact]
    public void Explanation_SeparatesCapmFromRegression()
    {
        // LAB09-1: the CAPM is an equilibrium claim, the regression a way to measure.
        En.Lab09.TheoryLead.ShouldBe(
            "Two different statements meet here. The CAPM is an equilibrium claim about expected returns: E[Rᵢ] − R_f "
            + "= βᵢ(E[Rₘ] − R_f), so an asset earns more only by carrying more market risk, and its alpha is 0. Here "
            + "E[Rₘ] − R_f is mₓ. The regression y = α + βx + ε is a way to measure β and α from data; it can be run "
            + "for any asset, whether the CAPM holds or not. A non-zero α̂ is evidence against the CAPM only when it is "
            + "large against its estimation noise, its standard error.");
        En.Lab09.TheoryRiskSplit.ShouldBe(
            "The variance of y is β²sₓ² + s_ε². The first part moves with the market and cannot be diversified away; "
            + "the second is the asset's own and averages out in a portfolio of many assets. R² is the market's share.");
        En.Lab09.Theory.ShouldBe([En.Lab09.TheoryRiskSplit]);
        Lab09Text.AlphaEstimate.ShouldBe("α̂");
        Lab09Text.BetaEstimate.ShouldBe("β̂");

        En.Lab09.Caveats.Count.ShouldBe(5);
        En.Lab09.Caveats[0].ShouldBe(
            "One month is one dot. With the defaults' 120 months, β̂ typically misses β by about 0.1 and α̂ misses α "
            + "by about 0.5 % a month; four times the months halves both.");
        En.Lab09.Caveats[1].ShouldBe(
            "All returns are excess returns over R_f unless raw returns are shown; the readouts always use excess returns.");
        En.Lab09.Caveats[4].ShouldBe(
            "The returns are simulated from the model above, not market data; real returns have fatter tails and betas "
            + "that drift.");
        En.Lab09.WhatYouSee.ShouldStartWith(
            "Each dot is one month, with the market's excess return across and the asset's excess return up. The dashed "
            + "line is the true relation y = α + βx; the solid line is the least-squares fit");
        En.Lab09.WhatYouSee.ShouldEndWith(
            "With raw returns shown, the scatter's dots and lines move up and right by R_f, and the Security Market Line "
            + "and its points move up by R_f.");

        // The formulas: the regression's estimates, the theory R² labelled as theory, then the CAPM.
        En.Formulas.Lab09Theory.Count.ShouldBe(9);
        En.Formulas.Lab09Theory.ShouldAllBe(f => En.Formulas.All.Contains(f));
        En.Formulas.Lab09Theory[0].ShouldBe(En.Formulas.Lab09Regression);
        En.Formulas.Lab09RSquared.Value.ShouldContain("<mtext>(theory)</mtext>");
        En.Formulas.Lab09Theory[^1].ShouldBe(En.Formulas.Lab09Capm);
    }

    [Fact]
    public void TryThisAndPresets_PromiseNoExactOutcome()
    {
        foreach (var tryThis in Lab09.Definition.TryThis)
        {
            En.Lab09.TryThisTitle(tryThis.Id).ShouldNotBeNullOrWhiteSpace();
            var text = En.Lab09.TryThisText(tryThis.Id);
            text.ShouldNotContain("always");
            text.ShouldNotMatch(@"exactly\s+\d");

            // A predicted value (an error, a share) is hedged; settings are exact.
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
        foreach (var preset in Lab09.Definition.Presets)
        {
            var label = En.Lab09.PresetLabel(preset.Id);
            var beta = Regex.Match(label, @"β = (\d+(\.\d+)?)");
            beta.Success.ShouldBeTrue(preset.Id);
            NumberFormat.Plain(preset.Values[Lab09.BetaId]).ShouldBe(beta.Groups[1].Value, preset.Id);
        }

        En.Lab09.PresetLabel("typical").ShouldBe("Typical stock (β = 1.2)");
        En.Lab09.PresetLabel("index-fund").ShouldBe("Index fund (β = 1, no own risk)");
        Lab09.Definition.Presets.Single(p => p.Id == "index-fund").Values[Lab09.IdiosyncraticVolatilityId].ShouldBe(0);
        En.Lab09.TryThisText("try-true-alpha").ShouldBe(
            "A true α of 0.5 % a month with little own risk, s_ε = 2 %. Over 240 months - 20 years - α̂ usually stands "
            + "several standard errors away from 0.");
        En.Lab09.TryThisText("try-sml").ShouldBe(
            "Over 2" + Nbsp + "000 months - about 170 years - the five assets settle near the line E[y] = β·mₓ: higher "
            + "beta, higher mean return. They still scatter a little, because even 170 years pin a mean down only roughly.");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab09.PresetLabel("standard"));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab09.TryThisTitle("try-pure-market"));
    }

    [Fact]
    public void Summary_StepZeroAndAboveLevelVariants()
    {
        // At k >= 2 the fitted slope is the estimate to 4 significant digits.
        En.Lab09.ChartSummary(120, Defaults, Estimate.Of(1.1834)).ShouldBe(
            "120 monthly returns of an asset against the market, with the true line of slope β = 1.2 and the fitted "
            + "line of slope 1.183. Below, the variance split into market and own risk, and five assets beside the "
            + "Security Market Line.");

        // Singular at k = 1, where the slope is undefined.
        En.Lab09.ChartSummary(1, Defaults, Estimate.Undefined(new NeedsAtLeastObservations(2))).ShouldStartWith(
            "1 monthly return of an asset against the market, with the true line of slope β = 1.2 and the fitted line "
            + "of slope —.");

        // At k = 0.
        En.Lab09.ChartSummary(0, Defaults, Estimate.Undefined(new NeedsAtLeastObservations(1))).ShouldBe(
            "No months yet: the true line of slope β = 1.2 and the Security Market Line are drawn.");

        // Above the work-warning level (DEC-54, rule 3): no dot yet, the theory drawn.
        En.Lab09.AboveLevelSummary(Defaults with { Periods = 2_000 }).ShouldBe(
            "Too many months to compute in advance: 2" + Nbsp + "000 months are computed in your browser. Shown "
            + "meanwhile: the true line of slope β = 1.2, the theory bar of the variance split and the Security "
            + "Market Line.");
        En.Lab.AboveLevelReason.ShouldBe(En.Lab.AboveLevelReason);
        En.Lab.AboveLevelCaption.ShouldBe(En.Lab.AboveLevelCaption);

        // The accessible names.
        En.Lab09.StageChartLabel.ShouldBe("Monthly asset returns against market returns, with the true and the fitted line");
        En.Lab09.CanvasLabel.ShouldBe("Returns, risk split and Security Market Line");
    }

    [Fact]
    public void Summary_RawOn_EndsWithTheRiskFreeSentence()
    {
        const string Raw = " Raw returns are shown: every return includes R_f = 0.25 %.";
        var raw = Defaults with { ShowRaw = true };

        En.Lab09.ChartSummary(120, raw, Estimate.Of(1.1834)).ShouldEndWith("beside the Security Market Line." + Raw);
        En.Lab09.ChartSummary(0, raw, Estimate.Undefined(new NeedsAtLeastObservations(1))).ShouldBe(
            "No months yet: the true line of slope β = 1.2 and the Security Market Line are drawn." + Raw);
        En.Lab09.AboveLevelSummary(raw).ShouldEndWith("the Security Market Line." + Raw);
        En.Lab09.ChartSummary(10, raw with { RiskFree = 0.01 }, Estimate.Of(1)).ShouldEndWith(
            " every return includes R_f = 1 %.");

        // Raw off: no sentence.
        En.Lab09.RawSentence(Defaults).ShouldBeEmpty();
        En.Lab09.ChartSummary(120, Defaults, Estimate.Of(1.1834)).ShouldNotContain("Raw");

        // The raw titles drop the letters x and y, which the theory defines as excess returns.
        En.Lab09.ScatterAxisX(raw: true).ShouldBe("Market return (% per month)");
        En.Lab09.ScatterAxisY(raw: true).ShouldBe("Asset return (% per month)");
        En.Lab09.ScatterAxisX(raw: false).ShouldBe("Market excess return x (% per month)");
        En.Lab09.ScatterAxisY(raw: false).ShouldBe("Asset excess return y (% per month)");
        En.Lab09.SmlAxisY(raw: true).ShouldBe("Mean return (% per month)");
        En.Lab09.SmlAxisY(raw: false).ShouldBe("Mean excess return (% per month)");
        En.Lab09.LegendSmlLine(raw: true).ShouldBe("E[R] = R_f + β·mₓ (dashed)");
        En.Lab09.LegendSmlLine(raw: false).ShouldBe("E[y] = β·mₓ (dashed)");
    }

    [Fact]
    public void TryThis_FiveItemsWithoutPureMarket()
    {
        // Q-030 question 9: the five items in order, no try-pure-market.
        Lab09.Definition.TryThis.Select(t => t.Id)
            .ShouldBe(["try-one-year", "try-noise-alpha", "try-true-alpha", "try-diversifiable", "try-sml"]);
        Lab09.Definition.TryThis.Select(t => En.Lab09.TryThisTitle(t.Id)).ShouldBe(
        [
            "One year is not enough", "Alpha out of nothing", "A real alpha", "Mostly own risk", "The Security Market Line",
        ]);
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab09.TryThisText("try-pure-market"));

        // try-one-year names the 600 of the ladder; try-sml names the n it sets.
        En.Lab09.TryThisText("try-one-year").ShouldBe(
            "Twelve months of returns: β̂ carries a standard error of about 0.3. Raise Periods n to 600 and watch the "
            + "standard errors shrink like 1/√n - about seven times.");
        var sml = Lab09.Definition.TryThis.Single(t => t.Id == "try-sml");
        En.Lab09.TryThisText("try-sml").ShouldContain(
            "Over " + NumberFormat.Prose.Integer((long)sml.Values[Lab09.PeriodsId]) + " months");
    }

    [Fact]
    public void Announcement_NamesEveryEstimateWithItsTheory()
    {
        var run = new Lab09Run(Defaults, Seed.Default);
        var snapshot = run.Snapshot(120);
        var theory = snapshot.Theory;
        var label = En.Lab09.AlphaLabel(snapshot.AlphaSignificant, 0)!;

        En.Lab09.ReadoutAnnouncement(snapshot).ShouldBe(
            $"120 of 120 months. Beta estimate {NumberFormat.EstimateSpoken(snapshot.Beta, En.Lab09.Powers)}, true 1.200. "
            + $"Alpha estimate {NumberFormat.RealSpoken(snapshot.Alpha.Value * 100, En.Lab09.Powers)} %, true 0.000 %, "
            + $"t {NumberFormat.EstimateSpoken(snapshot.AlphaT, En.Lab09.Powers)}, {label.TrimEnd('.')}. "
            + $"R² {NumberFormat.EstimateSpoken(snapshot.RSquared, En.Lab09.Powers)}, theory {NumberFormat.EstimateSpoken(theory.RSquared, En.Lab09.Powers)}.");

        // At k = 0 every estimate is "—" and there is no label; the theory stays.
        En.Lab09.ReadoutAnnouncement(run.Snapshot(0)).ShouldBe(
            $"0 of 120 months. Beta estimate —, true 1.200. Alpha estimate —, true 0.000 %, t —. "
            + $"R² —, theory {NumberFormat.RealSpoken(theory.RSquared.Value, En.Lab09.Powers)}.");

        // At k = 2 the alpha has a value but no t, so no label.
        var two = En.Lab09.ReadoutAnnouncement(run.Snapshot(2));
        two.ShouldContain(", t —. R² ");
        two.ShouldNotContain("ignificant");

        // A true alpha of 0.5 %: the label names the true alpha's case.
        var alpha = new Lab09Run(Defaults with { Alpha = 0.005, IdiosyncraticVolatility = 0.02, Periods = 240 }, Seed.Default)
            .Snapshot(240);
        var text = En.Lab09.ReadoutAnnouncement(alpha);
        text.ShouldContain(", true 0.5000 %, ");
        text.ShouldContain(En.Lab09.AlphaLabel(alpha.AlphaSignificant, 0.005)!.TrimEnd('.') + ". R² ");

        // LAB09-2's four labels, verbatim.
        En.Lab09.AlphaLabel(false, 0).ShouldBe("Not significant at 5 %: within estimation noise.");
        En.Lab09.AlphaLabel(false, 0.005).ShouldBe(
            "Not significant at 5 %: the true α is not 0, but the data cannot yet tell it from noise.");
        En.Lab09.AlphaLabel(true, -0.005).ShouldBe("Significant at 5 %.");
        En.Lab09.AlphaLabel(true, 0).ShouldBe("Significant at 5 %, yet the true α is 0: a false positive, about 1 run in 20.");
        En.Lab09.AlphaLabel(null, 0).ShouldBeNull();

        // The readouts' own lines and the phone strip.
        En.Lab09.WithStandardError("1.183", "0.08800").ShouldBe("1.183 (SE 0.08800)");
        En.Lab09.AlphaTest("0.4100", "0.6800").ShouldBe("t = 0.4100, p = 0.6800");
        En.Lab09.AlphaEstimateTooltip.ShouldEndWith("from Student's t with k − 2 degrees of freedom over the k months so far.");
        Lab09Text.StripBeta.ShouldBe("β̂ | β");
        Lab09Text.StripAlphaT.ShouldBe("α̂ t");
    }

    [Fact]
    public void PaperParagraphs_LengthsAndCount_AreWithinTheEssayBudget()
    {
        // E2 (DEC-419): two to three paragraphs of 70-130 words each, 220-330 words in all.
        var words = En.Lab09.PaperParagraphs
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
        foreach (var paragraph in En.Lab09.PaperParagraphs)
        {
            paragraph.ShouldNotContain("http", Case.Insensitive);
            paragraph.ShouldNotContain("www.", Case.Insensitive);
            paragraph.ShouldNotContain("doi", Case.Insensitive);
        }
    }

    [Fact]
    public void Paper_IsYearParagraphsAndCitation()
    {
        var paper = En.Lab09.Paper;

        paper.Year.ShouldBe(1964);
        paper.Citation.ShouldBe(AboutText.References[1]);
        paper.Citation.ShouldStartWith("W. F. Sharpe, ");
        paper.Paragraphs.ShouldBeSameAs(En.Lab09.PaperParagraphs);
        paper.Paragraphs.ShouldBe(
        [
            "In 1952 Harry Markowitz showed how an investor should choose a portfolio: by weighing expected return "
            + "against variance, and by holding many assets whose ups and downs partly cancel. His method needed the "
            + "covariance of every pair of assets, a heavy load for the computers of the time, and it said nothing "
            + "about the prices that would result if every investor followed it. William Sharpe, a doctoral student "
            + "at UCLA, met Markowitz at the RAND Corporation, and his thesis simplified the method by tying each "
            + "asset to a single market index.",
            "The 1964 paper took the next step, from one investor to the whole market. If all investors agree on the "
            + "prospects of every asset and can lend and borrow at one riskless rate, they all hold the same mix of "
            + "risky assets - in equilibrium, the market itself - and differ only in how much they lend or borrow. "
            + "The expected excess return of any asset is then its beta, the part of its risk that moves with the "
            + "market, times the market's excess return. Risk that diversification removes earns no premium at all.",
            "Jack Treynor, John Lintner and Jan Mossin reached the same model independently within a few years, and in "
            + "1990 Sharpe shared the Nobel Memorial Prize in Economic Sciences with Markowitz and Merton Miller. "
            + "Tests on real returns found the relation flatter than the theory predicts, and later work added "
            + "factors besides the market, yet the model remains the usual starting point for a cost of capital and "
            + "for judging a fund's performance. The lab draws monthly returns from the model itself, so a fitted "
            + "beta can be set against the true one.",
        ]);

        // The card's strings (the copy's *Card*).
        new CatalogueText().Lab09Title.ShouldBe("Sharpe and the CAPM");
        new CatalogueText().Lab09Question.ShouldBe(En.Catalogue.Lab09Question);
        new CatalogueText().Lab09Prerequisites.ShouldBe(
            "basic statistics (mean, variance, a straight-line fit); the Hypothesis tests lab helps");
    }
}
