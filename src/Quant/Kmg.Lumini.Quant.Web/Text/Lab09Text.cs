using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// Which spread is missing when a LAB09 value is <see cref="NoSpread"/> (spec Q-030, *Domain* 5 and
/// R5; spec Q-031 copy, *Undefined*): the engine reports one reason for four causes, and the readout
/// that shows the value knows which one it is.
/// </summary>
public enum Lab09NoSpread
{
    /// <summary>Every market shock is equal (<c>Sxx = 0</c>): the regression and its parts.</summary>
    Market,

    /// <summary>The residuals have no spread (the alpha's standard error is 0): its t and p.</summary>
    Residuals,

    /// <summary>The sample asset variance is 0: the sample asset variance and the sample R².</summary>
    Asset,

    /// <summary>The theory's asset variance is 0 (beta 0 and s_eps 0): the theory R².</summary>
    Theory,
}

/// <summary>
/// LAB09's UI strings (spec Q-031, "Q-031 - LAB09 page copy": *LAB09 copy*, *Charts*, *Panel* and
/// *LAB09-2's label*), verbatim: the page's title and description, the paper header, the
/// explanation blocks, parameter labels and symbols, presets, Try this, readouts with their
/// tooltips, LAB09-2's label, the undefined reasons, the work warning, the phone strip, the
/// announcement and the summary, the accessible names, the legend, the axes, headings and captions
/// of the three charts. Its formulas are in <see cref="Formulas.Lab09Theory"/>; strings every lab
/// shares are in <see cref="LabText"/>; the card's strings are in <see cref="CatalogueText"/>; the
/// Methodology paragraphs are in <see cref="MethodologyText"/>. The returns are fractions per month
/// in the engine and the link and shown in percent (DEC-240), through the percent controls' spec
/// (<see cref="Lab09Controls"/>). LAB09 has no product limit and no constraint, so it has no limit
/// message.
/// </summary>
public class Lab09Text
{
    /// <summary>
    /// How assistive technology reads a value in E notation with a positive exponent: {0} the
    /// mantissa as <see cref="NumberFormat.Real"/> writes it, {1} the exponent; no "plus" word
    /// (DEC-57, DEC-446; spec Q-061, R1).
    /// </summary>
    public virtual string PowerOfTenSpoken => "{0} times 10 to the power {1}";

    /// <summary>
    /// <see cref="PowerOfTenSpoken"/> for a negative exponent: {1} is the exponent without its
    /// sign, which the template says in words.
    /// </summary>
    public virtual string NegativePowerOfTenSpoken => "{0} times 10 to the power minus {1}";

    /// <summary>The templates <see cref="NumberFormat.RealSpoken"/> reads this lab's E notation with.</summary>
    public SpokenPowers Powers => new(PowerOfTenSpoken, NegativePowerOfTenSpoken);

    /// <summary>The page's meta description.</summary>
    public virtual string Description =>
        "Simulate an asset's monthly returns against the market, estimate its beta and alpha by regression, and see "
        + "which part of its risk the market rewards.";

    // The paper section (DEC-238; spec Q-048).

    /// <summary>
    /// The paper section's essay (spec Q-048, DEC-419), one paragraph each. Declared above
    /// <see cref="Paper"/>, which reads it: static initializers run in textual order.
    /// </summary>
    public virtual IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "In 1952 Harry Markowitz showed how an investor should choose a portfolio: by weighing expected return against "
        + "variance, and by holding many assets whose ups and downs partly cancel. His method needed the covariance "
        + "of every pair of assets, a heavy load for the computers of the time, and it said nothing about the prices "
        + "that would result if every investor followed it. William Sharpe, a doctoral student at UCLA, met Markowitz "
        + "at the RAND Corporation, and his thesis simplified the method by tying each asset to a single market "
        + "index.",
        "The 1964 paper took the next step, from one investor to the whole market. If all investors agree on the "
        + "prospects of every asset and can lend and borrow at one riskless rate, they all hold the same mix of risky "
        + "assets - in equilibrium, the market itself - and differ only in how much they lend or borrow. The expected "
        + "excess return of any asset is then its beta, the part of its risk that moves with the market, times the "
        + "market's excess return. Risk that diversification removes earns no premium at all.",
        "Jack Treynor, John Lintner and Jan Mossin reached the same model independently within a few years, and in "
        + "1990 Sharpe shared the Nobel Memorial Prize in Economic Sciences with Markowitz and Merton Miller. Tests "
        + "on real returns found the relation flatter than the theory predicts, and later work added factors besides "
        + "the market, yet the model remains the usual starting point for a cost of capital and for judging a fund's "
        + "performance. The lab draws monthly returns from the model itself, so a fitted beta can be set against the "
        + "true one.",
    ];

    /// <summary>
    /// LAB09's paper section: the year 1964, the essay and About's citation of Sharpe's paper
    /// (<see cref="AboutText.References"/>, unchanged), as plain text (DEC-418). The paper is in English, so the section names no language.
    /// </summary>
    public LabPaperEntry Paper => new(1964, PaperParagraphs, AboutText.References[1]);

    // What you see.

    /// <summary>The "What you see" block.</summary>
    public virtual string WhatYouSee =>
        "Each dot is one month, with the market's excess return across and the asset's excess return up. The dashed "
        + "line is the true relation y = α + βx; the solid line is the least-squares fit through the dots so far, whose "
        + "slope and intercept are the estimates β̂ and α̂. Below left, the asset's variance split into market risk "
        + "β²sₓ² and its own risk s_ε², in theory and in the sample. Below right, five more assets with α = 0 and "
        + "betas from 0.5 to 2, and the studied asset highlighted, plotted as estimated beta against mean excess "
        + "return beside the Security Market Line E[y] = β·mₓ. With raw returns shown, the scatter's dots and lines "
        + "move up and right by R_f, and the Security Market Line and its points move up by R_f.";

    // Theory (formulas from Formulas.Lab09Theory between the lead and the paragraphs).

    /// <summary>The lead of the Theory block: the CAPM against the regression (LAB09-1).</summary>
    public virtual string TheoryLead =>
        "Two different statements meet here. The CAPM is an equilibrium claim about expected returns: E[Rᵢ] − R_f = "
        + "βᵢ(E[Rₘ] − R_f), so an asset earns more only by carrying more market risk, and its alpha is 0. Here "
        + "E[Rₘ] − R_f is mₓ. The regression y = α + βx + ε is a way to measure β and α from data; it can be run for "
        + "any asset, whether the CAPM holds or not. A non-zero α̂ is evidence against the CAPM only when it is large "
        + "against its estimation noise, its standard error.";

    /// <summary>The Theory paragraph on the risk split.</summary>
    public virtual string TheoryRiskSplit =>
        "The variance of y is β²sₓ² + s_ε². The first part moves with the market and cannot be diversified away; the "
        + "second is the asset's own and averages out in a portfolio of many assets. R² is the market's share.";

    /// <summary>The Theory block's paragraphs after the lead and the formulas.</summary>
    public virtual IReadOnlyList<string> Theory => [TheoryRiskSplit];

    // Caveats.

    /// <summary>The Caveats block, one paragraph each.</summary>
    public virtual IReadOnlyList<string> Caveats { get; } =
    [
        "One month is one dot. With the defaults' 120 months, β̂ typically misses β by about 0.1 and α̂ misses α by "
        + "about 0.5 % a month; four times the months halves both.",
        "All returns are excess returns over R_f unless raw returns are shown; the readouts always use excess returns.",
        "Changing a model value transforms the same random shocks; more months add new ones at the end.",
        "Dots beyond the chart's edges are not drawn but counted under it; the readouts use every month.",
        "The returns are simulated from the model above, not market data; real returns have fatter tails and betas "
        + "that drift.",
    ];

    // Presets (labels; ids and values Q-030 *Presets*).

    /// <summary>A preset's label, by its Q-030 id.</summary>
    public virtual string PresetLabel(string id) => id switch
    {
        "typical" => "Typical stock (β = 1.2)",
        "defensive" => "Defensive stock (β = 0.6)",
        "aggressive" => "Aggressive stock (β = 1.8)",
        "index-fund" => "Index fund (β = 1, no own risk)",
        _ => throw Unknown(nameof(id), id),
    };

    // Try this, in Q-030's order.

    /// <summary>The title of a Try-this experiment, by its Q-030 id.</summary>
    public virtual string TryThisTitle(string id) => id switch
    {
        "try-one-year" => "One year is not enough",
        "try-noise-alpha" => "Alpha out of nothing",
        "try-true-alpha" => "A real alpha",
        "try-diversifiable" => "Mostly own risk",
        "try-sml" => "The Security Market Line",
        _ => throw Unknown(nameof(id), id),
    };

    /// <summary>What to watch for in a Try-this experiment, by its Q-030 id.</summary>
    public virtual string TryThisText(string id) => id switch
    {
        "try-one-year" =>
            "Twelve months of returns: β̂ carries a standard error of about 0.3. Raise Periods n to 600 and watch the "
            + "standard errors shrink like 1/√n - about seven times.",
        "try-noise-alpha" =>
            "The true α is 0, yet α̂ is not. Its t-statistic tells whether it stands out from estimation noise: with a "
            + "true α of 0, about one run in 20 still looks significant at 5 %. Change the seed to see other runs.",
        "try-true-alpha" =>
            "A true α of 0.5 % a month with little own risk, s_ε = 2 %. Over 240 months - 20 years - α̂ usually stands "
            + "several standard errors away from 0.",
        "try-diversifiable" =>
            "With β = 1 and s_ε = 10 %, most of the variance is the asset's own: R² is about 0.17. In a portfolio of "
            + "many such assets the own risk averages out and only the market risk remains.",
        "try-sml" =>
            "Over 2" + Nbsp + "000 months - about 170 years - the five assets settle near the line E[y] = β·mₓ: higher "
            + "beta, higher mean return. They still scatter a little, because even 170 years pin a mean down only "
            + "roughly.",
        _ => throw Unknown(nameof(id), id),
    };

    // Parameters (the copy's *Panel*).

    /// <summary>
    /// A parameter's panel label, by its Q-030 id, with its unit where it has one; also the label a
    /// rejected link key names.
    /// </summary>
    public virtual string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab09.MarketMeanId => "Market mean excess return mₓ (% per month)",
        Lab09.MarketVolatilityId => "Market volatility sₓ (% per month)",
        Lab09.BetaId => "True beta β",
        Lab09.AlphaId => "True alpha α (% per month)",
        Lab09.IdiosyncraticVolatilityId => "Idiosyncratic volatility s_ε (% per month)",
        Lab09.RiskFreeId => "Risk-free rate R_f (% per month)",
        Lab09.PeriodsId => "Periods n (months)",
        Lab09.RawId => "Show raw returns (add R_f)",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// <see cref="ParameterLabel"/> split before its symbol - "True alpha α (% per month)" is
    /// ("True alpha", "α (% per month)") - so the markup can keep the symbol's and the unit's case
    /// under a label whose case a token changes (spec Q-008). The raw checkbox has no symbol.
    /// </summary>
    public (string Name, string? Symbol) ParameterLabelParts(string parameterId)
    {
        var label = ParameterLabel(parameterId);
        if (parameterId is Lab09.RawId)
        {
            return (label, null);
        }

        var at = label.IndexOf(" " + ParameterSymbol(parameterId), StringComparison.Ordinal);
        return (label[..at], label[(at + 1)..]);
    }

    /// <summary>A numeric parameter's symbol, by its Q-030 id, as an input message names it.</summary>
    public virtual string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab09.MarketMeanId => "mₓ",
        Lab09.MarketVolatilityId => "sₓ",
        Lab09.BetaId => "β",
        Lab09.AlphaId => "α",
        Lab09.IdiosyncraticVolatilityId => "s_ε",
        Lab09.RiskFreeId => "R_f",
        Lab09.PeriodsId => "n",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// The label of a rejected link key (ENG-42), as LAB08's: <c>s</c> "Seed", <c>t</c> "Progress",
    /// <c>v</c> "Engine version"; a parameter key names the panel label of <paramref name="parameterId"/>.
    /// </summary>
    public string RejectedKeyLabel(string key, string? parameterId) => key switch
    {
        _ when parameterId is not null => ParameterLabel(parameterId),
        _ => throw Unknown(nameof(key), key),
    };

    // The work warning (ENG-63, DEC-49).

    /// <summary>The work-warning line for <paramref name="periods"/> n: "n = 2 000 months".</summary>
    public virtual string WorkWarning(long periods)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(periods);
        return $"n = {NumberFormat.Prose.WorkTotal(periods)} months";
    }

    // Undefined readouts (Q-030 *Domain* 5; the copy's *Undefined*).

    /// <summary>The reason of a value that needs two months: every estimate at k = 0 and k = 1.</summary>
    public virtual string NeedsTwoMonths => "Needs at least 2 months.";

    /// <summary>The reason of a value that needs three months: the standard errors, t and p at k = 2.</summary>
    public virtual string NeedsThreeMonths => "Needs at least 3 months.";

    /// <summary>The reason of a value the market's lack of spread leaves undefined.</summary>
    public virtual string MarketNoSpread => "The market returns have no spread.";

    /// <summary>The reason of the alpha's t and p when the residuals have no spread.</summary>
    public virtual string ResidualsNoSpread => "The residuals have no spread.";

    /// <summary>The reason of the sample asset variance and the sample R² when the asset returns have no spread.</summary>
    public virtual string AssetNoSpread => "The asset returns have no spread.";

    /// <summary>The reason of the theory R² when the asset has no variance in theory (beta 0, s_eps 0).</summary>
    public virtual string AssetNoVariance => "The asset has no variance: β = 0 and s_ε = 0.";

    /// <summary>
    /// Why an empirical or theory value has no value. The engine's
    /// <c>NeedsAtLeastObservations(1)</c> (every estimate at k = 0) and
    /// <c>NeedsAtLeastObservations(2)</c> (at k = 1) both read "Needs at least 2 months.": every
    /// estimate LAB09 shows needs two months, and the copy names no one-month reason.
    /// <c>NeedsAtLeastObservations(3)</c> reads "Needs at least 3 months.". <see cref="NoSpread"/>
    /// reads the sentence of <paramref name="noSpread"/>, the cause the caller knows from the value
    /// it shows (<see cref="Lab09NoSpread"/>); the market's by default.
    /// </summary>
    public virtual string ForUndefined(UndefinedReason reason, Lab09NoSpread noSpread = Lab09NoSpread.Market) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 or 2 } => NeedsTwoMonths,
        NeedsAtLeastObservations { Count: 3 } => NeedsThreeMonths,
        NoSpread => noSpread switch
        {
            Lab09NoSpread.Market => MarketNoSpread,
            Lab09NoSpread.Residuals => ResidualsNoSpread,
            Lab09NoSpread.Asset => AssetNoSpread,
            Lab09NoSpread.Theory => AssetNoVariance,
            _ => throw new ArgumentOutOfRangeException(nameof(noSpread), noSpread, "Unknown no-spread case."),
        },
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    // Readouts: names and tooltips (Q-031 *Open questions* 8-9). Every theory value is at the
    // snapshot's progress, every empirical value at its prefix.

    /// <summary>Readout "Periods".</summary>
    public virtual string Periods => "Periods";

    /// <summary>Tooltip of "Periods".</summary>
    public virtual string PeriodsTooltip => "Months simulated and the sample size n.";

    /// <summary>The Periods readout: "60 / 120 months".</summary>
    public virtual string PeriodsProgress(long k, long n) => $"{NumberFormat.Progress(k, n)} months";

    /// <summary>Readout "β̂", the beta estimate.</summary>
    public const string BetaEstimate = "β̂";

    /// <summary>Tooltip of "β̂".</summary>
    public virtual string BetaEstimateTooltip => "Least-squares slope with its standard error.";

    /// <summary>The beta estimate's theory, "β".</summary>
    public const string TrueBeta = "β";

    /// <summary>Tooltip of "β".</summary>
    public virtual string TrueBetaTooltip => "The true beta.";

    /// <summary>Readout "α̂", the alpha estimate.</summary>
    public const string AlphaEstimate = "α̂";

    /// <summary>Tooltip of "α̂" (F7).</summary>
    public virtual string AlphaEstimateTooltip =>
        "Least-squares intercept with its standard error, t-statistic and two-sided p-value, from Student's t with "
        + "k − 2 degrees of freedom over the k months so far.";

    /// <summary>The alpha estimate's theory, "α".</summary>
    public const string TrueAlpha = "α";

    /// <summary>Tooltip of "α".</summary>
    public virtual string TrueAlphaTooltip => "The true alpha.";

    /// <summary>Readout "R² (market share of variance)".</summary>
    public virtual string RSquared => "R² (market share of variance)";

    /// <summary>Tooltip of "R² (market share of variance)".</summary>
    public virtual string RSquaredTooltip =>
        "β̂²·Var(x)/Var(y), the share of the sample variance explained by the market.";

    /// <summary>The R² readout's theory, "R²".</summary>
    public const string TheoryRSquared = "R²";

    /// <summary>Tooltip of the theory "R²".</summary>
    public const string TheoryRSquaredTooltip = "β²sₓ²/(β²sₓ² + s_ε²).";

    /// <summary>An estimate with its standard error, as the β̂ and α̂ readouts show it: "1.18 (SE 0.09)".</summary>
    public virtual string WithStandardError(string estimate, string standardError) => $"{estimate} (SE {standardError})";

    /// <summary>The α̂ readout's second line: "t = 0.42, p = 0.68".</summary>
    public virtual string AlphaTest(string t, string p) => $"t = {t}, p = {p}";

    // LAB09-2's label (rule 5): the α̂ readout's third line and the announcement's.

    /// <summary>Not significant at 5 %, true α = 0.</summary>
    public virtual string AlphaNoiseLabel => "Not significant at 5 %: within estimation noise.";

    /// <summary>Not significant at 5 %, true α ≠ 0.</summary>
    public virtual string AlphaMissedLabel =>
        "Not significant at 5 %: the true α is not 0, but the data cannot yet tell it from noise.";

    /// <summary>Significant at 5 %, true α ≠ 0.</summary>
    public virtual string AlphaFoundLabel => "Significant at 5 %.";

    /// <summary>Significant at 5 %, true α = 0.</summary>
    public virtual string AlphaFalsePositiveLabel => "Significant at 5 %, yet the true α is 0: a false positive, about 1 run in 20.";

    /// <summary>
    /// LAB09-2's label for the alpha estimate: one of the four cases by
    /// <paramref name="significant"/> (the snapshot's <c>AlphaSignificant</c>) and whether
    /// <paramref name="trueAlpha"/> is 0; null when <paramref name="significant"/> is null, where the
    /// readout shows the reason instead.
    /// </summary>
    public string? AlphaLabel(bool? significant, double trueAlpha) => significant switch
    {
        null => null,
        false => trueAlpha == 0 ? AlphaNoiseLabel : AlphaMissedLabel,
        true => trueAlpha == 0 ? AlphaFalsePositiveLabel : AlphaFoundLabel,
    };

    /// <summary>
    /// The readouts' polite announcement (A11Y-06), from final values only: "{k} of {n} months.
    /// Beta estimate {b}, true {beta}. Alpha estimate {a}, t {t}, {label}. R² {r}, theory {rt}."
    /// The alphas are in percent (DEC-240) and carry "%"; an undefined value reads "—"; without a
    /// label (<see cref="AlphaLabel"/> null) the label and its comma are left out.
    /// </summary>
    public virtual string ReadoutAnnouncement(Lab09Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var label = AlphaLabel(snapshot.AlphaSignificant, theory.Alpha) is { } text
            ? $", {text.TrimEnd('.')}"
            : string.Empty;

        return $"{NumberFormat.Prose.Integer(snapshot.Progress)} of {NumberFormat.Prose.Integer(snapshot.Periods)} months. "
            + $"Beta estimate {NumberFormat.EstimateSpoken(snapshot.Beta, Powers)}, true {NumberFormat.RealSpoken(theory.Beta, Powers)}. "
            + $"Alpha estimate {PercentSpoken(snapshot.Alpha)}, true {PercentSpoken(Estimate.Of(theory.Alpha))}, "
            + $"t {NumberFormat.EstimateSpoken(snapshot.AlphaT, Powers)}{label}. "
            + $"R² {NumberFormat.EstimateSpoken(snapshot.RSquared, Powers)}, theory {NumberFormat.EstimateSpoken(theory.RSquared, Powers)}.";
    }

    // The phone strip (under 768 px): Periods, then the beta pair, then the alpha's t.

    /// <summary>The strip's periods.</summary>
    public virtual string StripPeriods => "Periods";

    /// <summary>The strip's beta pair: "β̂ | β".</summary>
    public const string StripBeta = "β̂ | β";

    /// <summary>The strip's alpha t: "α̂ t".</summary>
    public const string StripAlphaT = "α̂ t";

    // The charts' text alternatives (A11Y-05; Accessible names and Summary).

    /// <summary>The stage's (the scatter's) accessible name.</summary>
    public virtual string StageChartLabel => "Monthly asset returns against market returns, with the true and the fitted line";

    /// <summary>The risk decomposition's accessible name.</summary>
    public virtual string DecompositionChartLabel => "Variance of the asset split into market and own risk, theory and sample";

    /// <summary>The Security Market Line chart's accessible name.</summary>
    public virtual string SmlChartLabel =>
        "Mean excess return against beta for five assets and the studied asset, with the Security Market Line";

    /// <summary>The canvas's accessible name: it draws every chart.</summary>
    public virtual string CanvasLabel => "Returns, risk split and Security Market Line";

    /// <summary>
    /// The summary sentence of the stage (<c>#lab09-summary</c>, A11Y-04) at period
    /// <paramref name="k"/> of <paramref name="parameters"/>, with <paramref name="fittedSlope"/> the
    /// beta estimate at that prefix (4 significant digits, "—" undefined); singular at k = 1; at
    /// k = 0 the "No months yet" sentence. With raw returns on, every variant ends with
    /// <see cref="RawSentence"/>.
    /// </summary>
    public virtual string ChartSummary(long k, Lab09Parameters parameters, Estimate fittedSlope)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(fittedSlope);
        var beta = NumberFormat.Prose.Plain(parameters.Beta);

        if (k < 1)
        {
            return $"No months yet: the true line of slope β = {beta} and the Security Market Line are drawn."
                + RawSentence(parameters);
        }

        var b = fittedSlope.IsDefined ? NumberFormat.Prose.Real(fittedSlope.Value) : NumberFormat.Undefined;
        var returns = k == 1 ? "monthly return" : "monthly returns";
        return $"{NumberFormat.Prose.Integer(k)} {returns} of an asset against the market, with the true line of slope "
            + $"β = {beta} and the fitted line of slope {b}. Below, the variance split into market and own risk, and "
            + $"five assets beside the Security Market Line.{RawSentence(parameters)}";
    }

    /// <summary>
    /// The summary sentence of the stage in the DEC-54 state (above the work-warning level, before
    /// the first complete live frame), at any period: no dot is drawn yet, so it names the months
    /// computed in the browser and what is drawn meanwhile - the true line, the theory bar of the variance
    /// split and the Security Market Line (rule 3). With raw returns on, it ends with <see cref="RawSentence"/>.
    /// </summary>
    public virtual string AboveLevelSummary(Lab09Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return $"Too many months to compute in advance: {NumberFormat.Prose.Integer(parameters.Periods)} months are "
            + "computed in your browser. Shown meanwhile: the true line of slope β = "
            + $"{NumberFormat.Prose.Plain(parameters.Beta)}, the theory bar of the variance split and the Security "
            + "Market Line."
            + RawSentence(parameters);
    }

    /// <summary>
    /// The summary's closing sentence while raw returns are shown, after a space: " Raw returns are
    /// shown: every return includes R_f = 0.25 %.", R_f in percent; empty otherwise.
    /// </summary>
    public virtual string RawSentence(Lab09Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return parameters.ShowRaw
            ? $" Raw returns are shown: every return includes R_f = {NumberFormat.Prose.Plain(PercentOf(Lab09.RiskFreeId, parameters.RiskFree))} %."
            : string.Empty;
    }

    // Legend: one, after every chart, in three groups in chart order.

    /// <summary>The legend group of the scatter.</summary>
    public virtual string LegendScatterGroup => "Scatter";

    /// <summary>The scatter: the dots.</summary>
    public virtual string LegendMonths => "Months (dots)";

    /// <summary>The scatter: the newest dot.</summary>
    public virtual string LegendNewestMonth => "Newest month";

    /// <summary>The scatter: the true line.</summary>
    public virtual string LegendTrueLine => "True line α + βx (dashed)";

    /// <summary>The scatter: the least-squares line.</summary>
    public virtual string LegendFittedLine => "Fitted line α̂ + β̂x";

    /// <summary>The legend group of the risk decomposition.</summary>
    public virtual string LegendRiskSplitGroup => "Risk split";

    /// <summary>The risk decomposition: the market part.</summary>
    public virtual string LegendMarketRisk => "Market risk";

    /// <summary>The risk decomposition: the own part.</summary>
    public virtual string LegendOwnRisk => "Own risk";

    /// <summary>The legend group of the Security Market Line chart.</summary>
    public virtual string LegendSmlGroup => "SML";

    /// <summary>The Security Market Line chart: the five assets.</summary>
    public virtual string LegendFiveAssets => "Five assets (estimated)";

    /// <summary>The Security Market Line chart: the studied asset.</summary>
    public virtual string LegendStudiedAsset => "Studied asset";

    /// <summary>The Security Market Line chart: the true positions.</summary>
    public virtual string LegendTruePosition => "True position (tick)";

    /// <summary>The Security Market Line chart: the line, in excess returns.</summary>
    public virtual string LegendSmlLineExcess => "E[y] = β·mₓ (dashed)";

    /// <summary>The Security Market Line chart: the line, with raw returns shown.</summary>
    public virtual string LegendSmlLineRaw => "E[R] = R_f + β·mₓ (dashed)";

    /// <summary>The legend's Security Market Line, by whether raw returns are shown.</summary>
    public string LegendSmlLine(bool raw) => raw ? LegendSmlLineRaw : LegendSmlLineExcess;

    // Axes, headings and captions (the copy's *Charts*). The y titles each have a ChartTitleWidths entry.

    /// <summary>The scatter's x-axis label, in excess returns.</summary>
    public virtual string ScatterAxisXExcess => "Market excess return x (% per month)";

    /// <summary>The scatter's x-axis label, with raw returns shown.</summary>
    public virtual string ScatterAxisXRaw => "Market return (% per month)";

    /// <summary>The scatter's y-axis label, in excess returns.</summary>
    public virtual string ScatterAxisYExcess => "Asset excess return y (% per month)";

    /// <summary>The scatter's y-axis label, with raw returns shown.</summary>
    public virtual string ScatterAxisYRaw => "Asset return (% per month)";

    /// <summary>The scatter's x-axis label, by whether raw returns are shown.</summary>
    public string ScatterAxisX(bool raw) => raw ? ScatterAxisXRaw : ScatterAxisXExcess;

    /// <summary>The scatter's y-axis label, by whether raw returns are shown.</summary>
    public string ScatterAxisY(bool raw) => raw ? ScatterAxisYRaw : ScatterAxisYExcess;

    /// <summary>The scatter's caption template when c &gt; 0 dots are beyond the axes: "{0} of {1} months beyond the chart's edges".</summary>
    public virtual string ScatterOutsideTemplate => "{0} of {1} months beyond the chart's edges";

    /// <summary>The scatter's caption: "3 of 120 months beyond the chart's edges".</summary>
    public virtual string ScatterOutside(long outside, long points) => Fill(ScatterOutsideTemplate, outside, points);

    /// <summary>What joins several captions of a chart: " · ".</summary>
    public const string CaptionSeparator = " · ";

    /// <summary>The risk decomposition's heading.</summary>
    public virtual string DecompositionHeading => "Variance of y: market and own risk";

    /// <summary>The risk decomposition's theory bar.</summary>
    public virtual string TheoryBar => "Theory";

    /// <summary>The risk decomposition's sample bar.</summary>
    public virtual string SampleBar => "Sample";

    /// <summary>The risk decomposition's y-axis label.</summary>
    public virtual string DecompositionAxisY => "Variance ((% per month)²)";

    /// <summary>The label above each bar of the risk decomposition: "R² = {0}".</summary>
    public const string BarRSquaredTemplate = "R² = {0}";

    /// <summary>The label above a bar: "R² = 0.4651", the value already formatted.</summary>
    public virtual string BarRSquared(string value) =>
        string.Format(CultureInfo.InvariantCulture, BarRSquaredTemplate, value);

    /// <summary>The sample bar's reason when its parts are undefined.</summary>
    public virtual string SampleBarUndefined => NeedsTwoMonths;

    /// <summary>The Security Market Line chart's heading.</summary>
    public virtual string SmlHeading => "Security Market Line";

    /// <summary>The Security Market Line chart's x-axis label.</summary>
    public virtual string SmlAxisX => "Beta β";

    /// <summary>The Security Market Line chart's y-axis label, in excess returns.</summary>
    public virtual string SmlAxisYExcess => "Mean excess return (% per month)";

    /// <summary>The Security Market Line chart's y-axis label, with raw returns shown.</summary>
    public virtual string SmlAxisYRaw => "Mean return (% per month)";

    /// <summary>The Security Market Line chart's y-axis label, by whether raw returns are shown.</summary>
    public string SmlAxisY(bool raw) => raw ? SmlAxisYRaw : SmlAxisYExcess;

    /// <summary>The Security Market Line chart's caption template: "{0} of 6 assets beyond the chart's edges".</summary>
    public virtual string SmlOutsideTemplate => "{0} of 6 assets beyond the chart's edges";

    /// <summary>The Security Market Line chart's caption: "1 of 6 assets beyond the chart's edges".</summary>
    public virtual string SmlOutside(long outside) => Fill(SmlOutsideTemplate, outside);

    // A group separator inside a constant of running text (DEC-183): no-break space.
    private const string Nbsp = " ";

    // A stored return in percent, as its control shows it (decimal maths, so 0.0025 is 0.25).
    private static double PercentOf(string parameterId, double stored) => Lab09Controls.Spec(parameterId).ToDisplay(stored);

    // An alpha in percent as assistive technology reads it, followed by " %"; "—" when undefined.
    private string PercentSpoken(Estimate alpha) =>
        alpha.IsDefined
            ? NumberFormat.RealSpoken(PercentOf(Lab09.AlphaId, alpha.Value), Powers) + " %"
            : NumberFormat.Undefined;

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
