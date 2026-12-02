using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// LAB15's UI strings on the Smile tab (spec Q-069, "Q-069 copy - the LAB15 page, Smile tab": *Page*,
/// *Model line*, *Paper*, *Theory*, *What you see*, *Readouts*, *Panel*, *Caveats*, *Presets and Try
/// this*, *Formulas*, *Chart titles* and *Island text*), verbatim: the page's description, the
/// shared-model line, the paper header, the Theory and its caveats, the "What you see" block,
/// presets, the Smile tab's Try this, the panel's labels and the variances' approximate volatility,
/// the labels of the keys not on the panel, the readouts with the Feller readout and the undefined
/// reasons, the formulas' note and lead, the three charts' axes, headings, labels, caption and
/// held-panel tags, the accessible names, the summary, the legend and the announcement. Its formulas
/// are in <see cref="Formulas.Lab15Theory"/>; strings every lab shares are in <see cref="LabText"/>;
/// the title is in <see cref="CatalogueText"/>; the Methodology paragraph is in
/// <see cref="MethodologyText"/>. A template's {0} is filled by the stage module from <c>data-*</c>
/// attributes (lab-stage/kinds/smile.js), or here by the matching method. LAB15 has no constraint
/// and no product limit, and on Smile no work warning (rule 2). The Paths tab's strings (spec Q-070,
/// "Q-070 copy - the LAB15 page, Paths tab": *Tabs*, *Paths tab: What you see*, *Paths readouts*,
/// *Paths panel*, *Try this (Paths items)*, *Chart titles* and *Island texts (start gate)*): the
/// tab labels, its "What you see" block and Try this, the check strike, the steps' rung names, the
/// work warning, the progress and preview tag, the readouts with their tooltips, reasons and the
/// quadrature-bound line, the three charts' axes, headings, labels and counters, the accessible
/// names, the summaries, the announcement and the legend. The Spanish and Ukrainian subclasses,
/// <see cref="Lab15TextEs"/> and <see cref="Lab15TextUk"/>, came by the translation recipe.
/// </summary>
public class Lab15Text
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

    /// <summary>The surface's cells: 20 maturities by 29 strikes (Q-067).</summary>
    public const int SurfaceCellCount = Lab15.SurfaceMaturityCount * Lab15.SurfaceStrikeCount;

    /// <summary>The page's meta description.</summary>
    public virtual string Description =>
        "Let volatility move at random and watch the implied-volatility smile appear: change the correlation, the vol "
        + "of vol and the mean reversion and see what each does to the smile, its term structure and the whole surface.";

    // The paper section (DEC-454, DEC-418, DEC-419): plain text, no link, in English.

    /// <summary>
    /// The paper's citation under the essay, plain text, no link (DEC-418), as published in every
    /// language (DEC-445); verified against RePEc and Scilit.
    /// </summary>
    public const string PaperCitation =
        "S. L. Heston, A closed-form solution for options with stochastic volatility with applications to bond and "
        + "currency options, The Review of Financial Studies 6(2), 327–343, 1993.";

    /// <summary>
    /// The paper section's essay (DEC-419), one paragraph each. Declared above <see cref="Paper"/>,
    /// which reads it: static initializers run in textual order.
    /// </summary>
    public virtual IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "By the late 1980s traders knew that Black–Scholes was missing something. Since the 1987 crash, options on "
        + "the same stock with different strikes traded at different implied volatilities - a skew that a single "
        + "constant volatility cannot produce. Letting volatility move at random was the obvious repair, but the "
        + "earlier models either had no closed-form price or let volatility move independently of the stock, so they "
        + "could not produce the skew.",
        "Steven Heston's 1993 paper gave a stochastic volatility model with a price formula. Variance follows a "
        + "mean-reverting square-root process, and its random shocks may be correlated with those of the stock. He "
        + "wrote the call price as in Black–Scholes - the stock times one probability minus the discounted strike "
        + "times another - found the characteristic functions behind the two probabilities in closed form, and "
        + "recovered each probability by one numerical integral. The correlation produced the skew; the volatility "
        + "of variance produced the curvature of the smile.",
        "The paper applied the same method to bond and currency options, but its lasting effect was on equity "
        + "derivatives: the Heston model became the standard first step beyond Black–Scholes and the benchmark for "
        + "calibration. Its characteristic function is also why Fourier pricing caught on - the method Carr and Madan "
        + "turned into an FFT six years later, in the last lab of this group.",
    ];

    /// <summary>
    /// LAB15's paper section: the year 1993, the essay and Heston's paper, cited as plain text
    /// (<see cref="PaperCitation"/>). The paper is in English, so the section names no language.
    /// </summary>
    public LabPaperEntry Paper => new(1993, PaperParagraphs, PaperCitation);

    // Theory (the copy's *Theory*; LAB15-6): the dynamics and the parameters, then five paragraphs
    // each after its bold title. The formulas are Formulas.Lab15Theory.

    /// <summary>The Theory block's first paragraph: the stock and its variance under Q.</summary>
    public virtual string TheoryDynamics =>
        "Under the risk-neutral measure the stock and its variance move together: dS = r S dt + √v S dW^S, "
        + "dv = κ(θ − v) dt + ξ √v dW^v, with correlation ρ between the two shocks.";

    /// <summary>The Theory block's second paragraph: what v₀, θ, κ and ξ are.</summary>
    public virtual string TheoryParameters =>
        "v₀ is today's variance and θ the long-run variance it is pulled towards at speed κ; ξ, the vol of vol, sets "
        + "how much the variance itself moves.";

    /// <summary>The title of the Theory paragraph on the correlation.</summary>
    public virtual string TheorySkewTitle => "ρ sets the skew.";

    /// <summary>The Theory paragraph on the correlation: the sign of the skew.</summary>
    public virtual string TheorySkew =>
        "With ρ < 0 the variance rises when the stock falls, so low strikes are worth more than Black–Scholes says and "
        + "the smile slopes down. With ρ > 0 it slopes up; with ρ = 0 it is symmetric.";

    /// <summary>The title of the Theory paragraph on the vol of vol.</summary>
    public virtual string TheoryCurvatureTitle => "ξ sets the curvature.";

    /// <summary>The Theory paragraph on the vol of vol: the depth of the smile.</summary>
    public virtual string TheoryCurvature =>
        "A larger vol of vol fattens both tails of the stock's distribution and deepens the smile; as ξ approaches 0 "
        + "the variance follows a fixed path and the smile flattens in strike, as in Black–Scholes.";

    /// <summary>The title of the Theory paragraph on the mean reversion and the long-run variance.</summary>
    public virtual string TheoryTermStructureTitle => "κ and θ set the term structure.";

    /// <summary>The Theory paragraph on κ and θ: at-the-money volatility from √v₀ towards √θ.</summary>
    public virtual string TheoryTermStructure =>
        "At-the-money volatility starts near √v₀ and moves towards √θ; a large κ gets there quickly, and longer "
        + "maturities show smaller smiles because the variance has time to average out.";

    /// <summary>The title of the Theory paragraph on the Feller condition, the start of its sentence.</summary>
    public virtual string TheoryFellerTitle => "The Feller condition";

    /// <summary>The Theory paragraph on the Feller condition, after its title.</summary>
    public virtual string TheoryFeller =>
        "2κθ ≥ ξ² keeps the variance away from 0. Realistic parameters often break it; the model still prices, but "
        + "simulated variance touches 0 (the Paths tab).";

    /// <summary>The title of the Theory paragraph on the pricing.</summary>
    public virtual string TheoryPricingTitle => "How the prices are computed.";

    /// <summary>
    /// The Theory paragraph on the pricing: one integral over the characteristic function per price,
    /// the Black–Scholes inversion, and the same characteristic function inverted by LAB12's FFT.
    /// </summary>
    public virtual string TheoryPricing =>
        "The characteristic function of ln S_T is known in closed form; one numerical integral over it gives each "
        + "call price, and inverting Black–Scholes gives the implied volatility. The same characteristic function is "
        + "what Carr–Madan's FFT inverts in LAB12, for a whole strip of strikes at once.";

    /// <summary>
    /// The Theory block's titled paragraphs, each with its title, in the copy's order, after
    /// <see cref="TheoryDynamics"/> and <see cref="TheoryParameters"/>.
    /// </summary>
    public IReadOnlyList<(string Title, string Text)> Theory =>
    [
        (TheorySkewTitle, TheorySkew),
        (TheoryCurvatureTitle, TheoryCurvature),
        (TheoryTermStructureTitle, TheoryTermStructure),
        (TheoryFellerTitle, TheoryFeller),
        (TheoryPricingTitle, TheoryPricing),
    ];

    // The formulas' prose (the copy's *Formulas*; rule 11): the note under Heston's price and the
    // lead of Lewis's integral.

    /// <summary>The note under Heston's price C = S₀ P₁ − K e^{−rT} P₂.</summary>
    public virtual string PriceFormulaNote => "P₁, P₂: probabilities recovered from the characteristic function (Heston 1993)";

    /// <summary>The lead of Lewis's single integral, the form the lab computes.</summary>
    public virtual string LewisFormulaLead => "Computed here as one integral (Lewis):";

    // What you see.

    /// <summary>The "What you see" block, one item per chart.</summary>
    public virtual IReadOnlyList<string> WhatYouSee { get; } =
    [
        "The smile chart shows implied volatility against strike divided by spot for three maturities: T (solid), T/2 "
        + "(dashed) and T/4 (dotted), each labelled at its right end.",
        "The term structure shows at-the-money volatility from today out to T, with √θ as a dashed line.",
        "The surface shows implied volatility over strike and maturity; a hatched cell has a price too small to give a "
        + "volatility.",
    ];

    // Caveats.

    /// <summary>The Caveats block, one paragraph each.</summary>
    public virtual IReadOnlyList<string> Caveats { get; } =
    [
        "European calls on one stock with no dividends and a constant rate; the model is stated under Q only.",
        "An implied volatility needs a price with time value that the pricer can compute accurately: where the "
        + "out-of-the-money option is worth less than 10⁻⁹ of the spot (far from the money at short maturities), is "
        + "too small for the pricer's accuracy (very small variance with a large vol of vol), or no volatility "
        + "reproduces its price, the readout shows — and the surface cell is hatched (DEC-533).",
        "A violated Feller condition does not stop the pricing: the formula holds either way, and no parameter is "
        + "clamped.",
        "The prices and implied volatilities do not depend on the seed.",
    ];

    // Presets (labels; ids and values Q-067).

    /// <summary>A preset's label, by its Q-067 id.</summary>
    public virtual string PresetLabel(string id) => id switch
    {
        "equity-skew" => "Equity skew",
        "symmetric-smile" => "Symmetric smile",
        "near-black-scholes" => "Near Black–Scholes",
        "rising-term" => "Rising term structure",
        _ => throw Unknown(nameof(id), id),
    };

    // Try this, in Q-067's order: the Smile tab's items (Q-069's copy), then the Paths items (Q-070's).

    /// <summary>The title of a Try-this experiment, by its Q-067 id.</summary>
    public virtual string TryThisTitle(string id) => id switch
    {
        "try-flip-skew" => "Flip the skew",
        "try-vol-of-vol" => "More vol of vol",
        "try-fast-reversion" => "Fast mean reversion",
        "try-falling-term" => "Falling term structure",
        "try-black-scholes" => "Back to Black–Scholes",
        "try-variance-hits-zero" => "Variance hits zero",
        _ => throw Unknown(nameof(id), id),
    };

    /// <summary>What to watch for in a Try-this experiment, by its Q-067 id.</summary>
    public virtual string TryThisText(string id) => id switch
    {
        "try-flip-skew" => "Set ρ to +0.6: the smile now slopes up. ρ sets the sign of the skew.",
        "try-vol-of-vol" =>
            "Raise ξ to 1.2: the smile curves more strongly, and with ρ at −0.7 the low strikes rise the most.",
        "try-fast-reversion" =>
            "Set κ to 8: the term structure reaches √θ almost at once and the long smiles flatten.",
        "try-falling-term" => "Start at v₀ = 0.09: at-the-money volatility falls from about 30 % towards 20 %.",
        "try-black-scholes" => "Set ξ to 0.01 and ρ to 0: an almost flat smile at 20 %.",
        "try-variance-hits-zero" =>
            "Set ξ to 1 and κ to 1: the Feller condition fails (2κθ = 0.08 < ξ² = 1), highlighted paths show variance "
            + "touching 0, and the share readout rises.",
        _ => throw Unknown(nameof(id), id),
    };

    // The panel (the copy's *Panel*) and the labels of the keys not on it (DEC-564).

    /// <summary>
    /// A parameter's label, by its Q-067 id: the panel label of a model parameter, and for the Paths
    /// tab's keys, which the Smile panel does not render, the label a rejected link key names
    /// (DEC-564; Q-070 renders the same strings as its panel labels).
    /// </summary>
    public virtual string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab15.SpotId => "Spot S₀",
        Lab15.RateId => "Rate r",
        Lab15.InitialVarianceId => "Initial variance v₀",
        Lab15.LongRunVarianceId => "Long-run variance θ",
        Lab15.MeanReversionId => "Mean reversion κ",
        Lab15.VolOfVolId => "Vol of vol ξ",
        Lab15.CorrelationId => "Correlation ρ",
        Lab15.MaturityId => "Longest maturity T",
        Lab15.TabId => "Tab",
        Lab15.CheckMoneynessId => "Check strike K/S₀",
        Lab15.PathsId => "Monte Carlo paths",
        Lab15.StepsId => "Steps per year",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// <see cref="ParameterLabel"/> split before its symbol - "Check strike K/S₀" is ("Check strike",
    /// "K/S₀") - so the markup can keep the symbol's case under a label whose case a token changes
    /// (spec Q-008). The tab, the paths and the steps have no symbol.
    /// </summary>
    public (string Name, string? Symbol) ParameterLabelParts(string parameterId)
    {
        var label = ParameterLabel(parameterId);
        if (Lab15.Definition.Parameter(parameterId).Kind == ParameterKind.Choice
            || string.Equals(parameterId, Lab15.PathsId, StringComparison.Ordinal)
            || string.Equals(parameterId, Lab15.StepsId, StringComparison.Ordinal))
        {
            return (label, null);
        }

        var at = label.IndexOf(" " + ParameterSymbol(parameterId), StringComparison.Ordinal);
        return (label[..at], label[(at + 1)..]);
    }

    /// <summary>A numeric parameter's symbol, by its Q-067 id, as an input message names it.</summary>
    public virtual string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab15.SpotId => "S₀",
        Lab15.RateId => "r",
        Lab15.InitialVarianceId => "v₀",
        Lab15.LongRunVarianceId => "θ",
        Lab15.MeanReversionId => "κ",
        Lab15.VolOfVolId => "ξ",
        Lab15.CorrelationId => "ρ",
        Lab15.MaturityId => "T",
        Lab15.CheckMoneynessId => "K/S₀",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// The secondary text beside a variance field (rule 6; <c>LabSlider.SecondaryText</c>): "≈ {value}
    /// % vol", {value} = √<paramref name="variance"/> · 100 with one decimal.
    /// </summary>
    public virtual string ApproximateVolatility(double variance) => $"≈ {RootPercent(variance)} % vol";

    /// <summary>
    /// The label of a rejected link key (ENG-42), as LAB12's: <c>s</c> "Seed", <c>t</c> "Progress",
    /// <c>v</c> "Engine version"; a parameter key names the label of <paramref name="parameterId"/>.
    /// </summary>
    public string RejectedKeyLabel(string key, string? parameterId) => key switch
    {
        _ when parameterId is not null => ParameterLabel(parameterId),
        _ => throw Unknown(nameof(key), key),
    };

    // Readouts (the copy's *Readouts*). Values are formatted by the caller.

    /// <summary>The at-the-money readout's name.</summary>
    public virtual string AtmVolatility => "At-the-money implied volatility (T)";

    /// <summary>The skew readout's name.</summary>
    public virtual string Skew => "Skew at T: IV(0.9 S₀) − IV(1.1 S₀)";

    /// <summary>The skew's unit, percentage points.</summary>
    public virtual string SkewUnit => "pp";

    /// <summary>The Feller readout's comparison template: "2κθ = {0} vs ξ² = {1}".</summary>
    public virtual string FellerComparisonTemplate => "2κθ = {0} vs ξ² = {1}";

    /// <summary>The Feller readout's comparison, both sides formatted by the caller.</summary>
    public virtual string FellerComparison(string left, string right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return string.Format(CultureInfo.InvariantCulture, FellerComparisonTemplate, left, right);
    }

    /// <summary>The Feller readout's line when 2κθ ≥ ξ².</summary>
    public virtual string FellerHolds => "Feller condition holds";

    /// <summary>The Feller readout's line when 2κθ &lt; ξ².</summary>
    public virtual string FellerViolated => "Feller condition violated: variance can reach 0";

    /// <summary>The Feller readout's line for <paramref name="holds"/>.</summary>
    public string FellerLine(bool holds) => holds ? FellerHolds : FellerViolated;

    // Undefined values (the copy's *Readouts*).

    /// <summary>The reason an implied volatility has no value (<see cref="NoImpliedVolatility"/>).</summary>
    public virtual string NoImpliedVolatilityReason => "No implied volatility for this price.";

    /// <summary>The NoData text: no implied volatility is defined at all.</summary>
    public virtual string NoData => "No implied volatility for these parameters.";

    /// <summary>The Monte Carlo price's and the zero share's reason at 0 paths (the Paths readouts).</summary>
    public virtual string NeedsOnePath => "Needs at least 1 path.";

    /// <summary>The standard error's and the error in standard errors' reason below 2 paths (the Paths readouts).</summary>
    public virtual string NeedsTwoPaths => "Needs at least 2 paths.";

    /// <summary>The error in standard errors' reason when every discounted payoff is the same (the Paths readouts; as <see cref="Lab10Text.PayoffsNoSpread"/>).</summary>
    public virtual string PayoffsNoSpread => "The discounted payoffs have no spread: every path pays the same.";

    /// <summary>
    /// Why a LAB15 value has no value: <see cref="NoImpliedVolatility"/>
    /// <see cref="NoImpliedVolatilityReason"/>; on Paths <c>NeedsAtLeastObservations(1)</c>
    /// <see cref="NeedsOnePath"/>, <c>NeedsAtLeastObservations(2)</c> <see cref="NeedsTwoPaths"/>
    /// and <c>NoSpread</c> <see cref="PayoffsNoSpread"/>. The copies name no other reason.
    /// </summary>
    public virtual string ForUndefined(UndefinedReason reason) => reason switch
    {
        NoImpliedVolatility => NoImpliedVolatilityReason,
        NeedsAtLeastObservations { Count: 1 } => NeedsOnePath,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoPaths,
        NoSpread => PayoffsNoSpread,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    // The shared-model line (FIN-05, FIN-03): above the stage, after the Q badge.

    /// <summary>
    /// The shared-model line for <paramref name="parameters"/>: "European call prices · Heston model
    /// under Q, no dividends · S₀ = {s0} · r = {rate} % · v₀ = {v0} · θ = {theta} · κ = {kappa} · ξ =
    /// {xi} · ρ = {rho} · T = {T} {years}", the rate in percent as its control shows it, the variances
    /// as stored, "year" when T = 1, else "years".
    /// </summary>
    public virtual string SharedModelLine(Lab15Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return "European call prices · Heston model under Q, no dividends · "
            + $"S₀ = {Plain(parameters.Spot)} · r = {Percent(parameters.Rate)} % · "
            + $"v₀ = {Plain(parameters.InitialVariance)} · θ = {Plain(parameters.LongRunVariance)} · "
            + $"κ = {Plain(parameters.MeanReversion)} · ξ = {Plain(parameters.VolOfVol)} · "
            + $"ρ = {Plain(parameters.Correlation)} · "
            + $"T = {Plain(parameters.Maturity)} {(parameters.Maturity == 1 ? "year" : "years")}";
    }

    // The charts (the copy's *Chart titles*). The y titles each have a ChartTitleWidths entry.

    /// <summary>The smile's and the surface's x-axis label (<c>data-axis-strike</c>).</summary>
    public virtual string StrikeAxisX => "Strike / spot (K/S₀)";

    /// <summary>The smile's and the term structure's y-axis label (<c>data-axis-volatility</c>).</summary>
    public virtual string VolatilityAxisY => "Implied volatility";

    /// <summary>The term structure's x-axis label and the surface's y-axis label (<c>data-axis-maturity</c>).</summary>
    public virtual string MaturityAxis => "Maturity T (years)";

    /// <summary>The term structure's heading (Q badge; <c>data-term-heading</c>).</summary>
    public virtual string TermHeading => "At-the-money volatility by maturity";

    /// <summary>The surface's heading (Q badge; <c>data-surface-heading</c>).</summary>
    public virtual string SurfaceHeading => "Implied volatility surface";

    /// <summary>The label of the at-the-money line on the smile chart (<c>data-label-atm</c>).</summary>
    public virtual string AtmLabel => "at the money";

    /// <summary>A smile's end label, as the stage module fills it (<c>data-label-maturity</c>): "T = {0}".</summary>
    public virtual string MaturityLabelTemplate => "T = {0}";

    /// <summary>The end label of the smile at maturity <paramref name="maturity"/>, in the plain format.</summary>
    public virtual string MaturityLabel(double maturity) =>
        string.Format(CultureInfo.InvariantCulture, MaturityLabelTemplate, Plain(maturity));

    /// <summary>The label of the long-run line on the term structure (<c>data-label-root-theta</c>).</summary>
    public virtual string RootThetaLabel => "√θ long run";

    /// <summary>The label of the dot at maturity 0 on the term structure (<c>data-label-root-v0</c>).</summary>
    public virtual string RootV0Label => "√v₀";

    /// <summary>The surface's caption for two or more cells (<c>data-caption-undefined</c>): "{0} cells without implied volatility".</summary>
    public virtual string UndefinedCaptionTemplate => "{0} cells without implied volatility";

    /// <summary>The surface's caption for one cell (<c>data-caption-undefined-one</c>).</summary>
    public virtual string UndefinedCaptionOne => "1 cell without implied volatility";

    /// <summary>The surface's caption for <paramref name="count"/> cells without an implied volatility; none at 0.</summary>
    public virtual string? UndefinedCaption(long count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        return count switch
        {
            0 => null,
            1 => UndefinedCaptionOne,
            _ => string.Format(CultureInfo.InvariantCulture, UndefinedCaptionTemplate, NumberFormat.Prose.Integer(count)),
        };
    }

    // The held-panel tags (DEC-531 as amended): canvas only, never announced.

    /// <summary>The held surface's tag from 768 px (<c>data-tag-surface-held-wide</c>).</summary>
    public virtual string SurfaceHeldTagWide => "Surface updates on release";

    /// <summary>The held smile's tag from 768 px (<c>data-tag-smile-held-wide</c>).</summary>
    public virtual string SmileHeldTagWide => "Smile updates on release";

    /// <summary>The held term structure's tag from 768 px (<c>data-tag-term-held-wide</c>).</summary>
    public virtual string TermHeldTagWide => "Term structure updates on release";

    /// <summary>Each held panel's tag below 768 px (<c>data-tag-held-narrow</c>).</summary>
    public virtual string HeldTagNarrow => "Updates on release";

    // The text alternatives (the copy's *Island text*).

    /// <summary>The stage's accessible name.</summary>
    public virtual string StageChartLabel => "Implied volatility against strike for three maturities";

    /// <summary>The term structure's accessible name.</summary>
    public virtual string TermChartLabel => "At-the-money implied volatility against maturity";

    /// <summary>The surface's accessible name.</summary>
    public virtual string SurfaceChartLabel => "Heatmap of implied volatility over strike and maturity";

    /// <summary>The canvas's accessible name: it draws the three charts.</summary>
    public virtual string CanvasLabel => "Implied volatility smile, term structure and surface";

    /// <summary>
    /// The summary of the stage (<c>#lab15-summary</c>, A11Y-04), one sentence per panel, for
    /// <paramref name="parameters"/> with <paramref name="undefinedCells"/> of the 580 surface cells
    /// without an implied volatility: S₀, r in percent as its control shows it, v₀ and θ as stored,
    /// κ, ξ and ρ in the plain format, the three maturities as the "T = {value}" labels, √v₀ and √θ
    /// in percent with one decimal as <see cref="ApproximateVolatility"/>. Settled values only; no
    /// above-level variant (rule 2).
    /// </summary>
    public virtual string Summary(Lab15Parameters parameters, long undefinedCells)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(undefinedCells);
        var maturity = Plain(parameters.Maturity);
        return "Implied volatility against strike / spot from 0.7 to 1.4 under the Heston model (risk-neutral, Q) with "
            + $"S₀ = {Plain(parameters.Spot)}, r = {Percent(parameters.Rate)} %, v₀ = {Plain(parameters.InitialVariance)}, "
            + $"θ = {Plain(parameters.LongRunVariance)}, κ = {Plain(parameters.MeanReversion)}, "
            + $"ξ = {Plain(parameters.VolOfVol)} and ρ = {Plain(parameters.Correlation)}, at maturities T = {maturity}, "
            + $"{Plain(Fraction(parameters.Maturity, 2))} and {Plain(Fraction(parameters.Maturity, 4))}. Left, "
            + $"at-the-money volatility by maturity up to T = {maturity}, starting at "
            + $"√v₀ = {RootPercent(parameters.InitialVariance)} % and moving towards "
            + $"√θ = {RootPercent(parameters.LongRunVariance)} % in the long run. Right, the implied volatility surface "
            + $"over strike and maturity; {NumberFormat.Prose.Integer(undefinedCells)} of "
            + $"{NumberFormat.Prose.Integer(SurfaceCellCount)} cells have no implied volatility.";
    }

    /// <summary>
    /// The readouts' polite announcement (A11Y-06), from settled values only: "At T = {0},
    /// at-the-money implied volatility {1}, skew {2}. {3} {4} of 580 cells have no implied
    /// volatility.", {1} and {2} formatted by the caller with their units, a null one read as
    /// <see cref="NoImpliedVolatilityReason"/>; {3} the Feller line with a full stop. With no value
    /// defined at all the announcement is <see cref="NoData"/>.
    /// </summary>
    public virtual string Announcement(
        double maturity, string? atmVolatility, string? skew, bool fellerHolds, long undefinedCells)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(undefinedCells);
        return $"At T = {Plain(maturity)}, at-the-money implied volatility {atmVolatility ?? NoImpliedVolatilityReason}, "
            + $"skew {skew ?? NoImpliedVolatilityReason}. {FellerLine(fellerHolds)}. "
            + $"{NumberFormat.Prose.Integer(undefinedCells)} of {NumberFormat.Prose.Integer(SurfaceCellCount)} cells have "
            + "no implied volatility.";
    }

    // The legend: one group per chart.

    /// <summary>The legend group of the smile chart.</summary>
    public virtual string LegendSmileGroup => "Smile";

    /// <summary>The smile at T, solid: "T = {0} (solid)".</summary>
    public virtual string LegendSmileSolidTemplate => "T = {0} (solid)";

    /// <summary>The smile at T/2, dashed: "T = {0} (dashed)".</summary>
    public virtual string LegendSmileDashedTemplate => "T = {0} (dashed)";

    /// <summary>The smile at T/4, dotted: "T = {0} (dotted)".</summary>
    public virtual string LegendSmileDottedTemplate => "T = {0} (dotted)";

    /// <summary>The three smiles' legend entries for longest maturity <paramref name="maturity"/>: T solid, T/2 dashed, T/4 dotted.</summary>
    public virtual IReadOnlyList<string> LegendSmiles(double maturity) =>
    [
        string.Format(CultureInfo.InvariantCulture, LegendSmileSolidTemplate, Plain(maturity)),
        string.Format(CultureInfo.InvariantCulture, LegendSmileDashedTemplate, Plain(Fraction(maturity, 2))),
        string.Format(CultureInfo.InvariantCulture, LegendSmileDottedTemplate, Plain(Fraction(maturity, 4))),
    ];

    /// <summary>The at-the-money line.</summary>
    public virtual string LegendAtTheMoney => "At the money (dashed line)";

    /// <summary>The skew readout's two points on the T smile.</summary>
    public virtual string LegendSkewPoints => "Skew points at 0.9 and 1.1 (dots)";

    /// <summary>The legend group of the term structure.</summary>
    public virtual string LegendTermGroup => "Term structure";

    /// <summary>The at-the-money term structure line.</summary>
    public virtual string LegendTermLine => "At-the-money volatility (line)";

    /// <summary>The long-run line at √θ.</summary>
    public virtual string LegendRootTheta => "√θ long run (dashed line)";

    /// <summary>The dot at √v₀.</summary>
    public virtual string LegendRootV0 => "√v₀ (dot)";

    /// <summary>The legend group of the surface.</summary>
    public virtual string LegendSurfaceGroup => "Surface";

    /// <summary>The surface's colour bar.</summary>
    public virtual string LegendColourScale => "Colour scale";

    /// <summary>The hatched cells.</summary>
    public virtual string LegendNoImpliedVolatility => "No implied volatility (hatched)";

    // The tabs (the Q-070 copy's *Tabs*): Smile, then Paths.

    /// <summary>The label of the Smile tab.</summary>
    public virtual string SmileTab => "Smile";

    /// <summary>The label of the Paths tab.</summary>
    public virtual string PathsTab => "Paths";

    /// <summary>A tab's label.</summary>
    public virtual string TabLabel(Lab15Tab tab) => tab switch
    {
        Lab15Tab.Smile => SmileTab,
        Lab15Tab.Paths => PathsTab,
        _ => throw Unknown(nameof(tab), tab),
    };

    // The Paths tab's "What you see" (the Q-070 copy; DEC-586: the zero share depends on the steps).

    /// <summary>The Paths tab's "What you see" block, one item per chart, then the check.</summary>
    public virtual IReadOnlyList<string> PathsWhatYouSee { get; } =
    [
        "The top chart shows the first 50 simulated stock paths under the risk-neutral measure; a path drawn in the "
        + "highlight colour had its variance reach 0 somewhere.",
        "The middle chart shows the same paths' variance, pulled towards θ (dashed). Variance is never drawn below 0: "
        + "the simulation uses only its positive part. Even when the Feller condition holds a few paths can touch 0: "
        + "the exact process would not, but a time step can overshoot. The share of paths that reach 0 depends on the "
        + "steps per year and shrinks as they grow.",
        "The bottom chart compares the distribution of ln S_T over all paths with the normal curve Black–Scholes would "
        + "give at the at-the-money implied volatility. With ρ < 0 the left tail is heavier; with a large ξ both are.",
        "The check prices one call at K by simulation and by the semi-closed form. The simulation's error shrinks like "
        + "1/√paths; the semi-closed form does not depend on the seed.",
    ];

    // The Paths panel (the Q-070 copy's *Paths panel*): the labels are ParameterLabel's.

    /// <summary>
    /// The check strike K = K/S₀ × S₀ for <paramref name="parameters"/>, multiplied in decimal so a
    /// two-decimal multiple of a whole spot shows no float noise (1.37 × 100 is 137), as LAB12's K*.
    /// </summary>
    public double CheckStrike(Lab15Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return (double)((decimal)parameters.CheckMoneyness * (decimal)parameters.Spot);
    }

    /// <summary>The strike beside the K/S₀ field: "K = {0}".</summary>
    public virtual string CheckStrikeTemplate => "K = {0}";

    /// <summary>The strike beside the K/S₀ field, in the plain format: "K = 100".</summary>
    public virtual string CheckStrikePrice(double strike) =>
        string.Format(CultureInfo.InvariantCulture, CheckStrikeTemplate, Plain(strike));

    /// <summary>
    /// The rung name beside the steps per year (DEC-585): "12 · monthly", "52 · weekly", "126 · every
    /// 2 days", "252 · daily" and "504 · twice daily"; none for an off-rung value, shown as a bare
    /// number.
    /// </summary>
    public virtual string? StepsRungName(int stepsPerYear) => stepsPerYear switch
    {
        12 => "12 · monthly",
        52 => "52 · weekly",
        126 => "126 · every 2 days",
        252 => "252 · daily",
        504 => "504 · twice daily",
        _ => null,
    };

    /// <summary>
    /// The work-warning line under the paths (DEC-587; ENG-63, DEC-49) for <paramref name="paths"/>
    /// paths of <paramref name="stepCount"/> steps, the total step count
    /// <see cref="Lab15.StepCount"/>: "{paths} paths × {n} steps = {total} path-steps", every number
    /// as <see cref="NumberFormat.Prose.WorkTotal"/>: "1 000 paths × 252 steps = 252 000 path-steps".
    /// </summary>
    public virtual string PathsWorkWarning(long paths, long stepCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(paths);
        ArgumentOutOfRangeException.ThrowIfNegative(stepCount);
        return $"{NumberFormat.Prose.WorkTotal(paths)} paths × {NumberFormat.Prose.WorkTotal(stepCount)} steps = "
            + $"{NumberFormat.Prose.WorkTotal(paths * stepCount)} path-steps";
    }

    /// <summary>The playback bar's progress on Paths, one unit a path: "12 345 / 20 000 paths".</summary>
    public virtual string PathsProgress(long k, long n) => $"{NumberFormat.Progress(k, n)} paths";

    /// <summary>
    /// The preview tag at 768 px and up, a template the stage module fills ({0} the N paths
    /// re-simulated, {1} the paths): "Preview: first {0} of {1} paths" (DEC-583). Below 768 px the
    /// tag is <see cref="LabText.PreviewTagNarrow"/>.
    /// </summary>
    public virtual string PreviewTagWide => "Preview: first {0} of {1} paths";

    // The Paths readouts (the Q-070 copy's *Paths readouts*). Values are formatted by the caller.

    /// <summary>Readout "Monte Carlo price at K", shown ± SE.</summary>
    public virtual string MonteCarloPrice => "Monte Carlo price at K";

    /// <summary>The Monte Carlo price's error label: "± SE".</summary>
    public virtual string PlusMinusStandardError => "± SE";

    /// <summary>Readout "Semi-closed-form price at K", with no error bar (FIN-05).</summary>
    public virtual string SemiClosedPrice => "Semi-closed-form price at K";

    /// <summary>Readout "Error in standard errors".</summary>
    public virtual string ErrorInStandardErrors => "Error in standard errors";

    /// <summary>Readout "Paths whose variance reached 0", in percent.</summary>
    public virtual string ZeroShare => "Paths whose variance reached 0";

    /// <summary>The muted line under the semi-closed-form price (DEC-588): "Quadrature error at most {0}".</summary>
    public virtual string QuadratureBoundTemplate => "Quadrature error at most {0}";

    /// <summary>
    /// The muted line under the semi-closed-form price for <paramref name="bound"/>, formatted by the
    /// caller as the price readout is (DEC-588); shown only for a bound nonzero at that precision.
    /// </summary>
    public virtual string QuadratureBound(string bound)
    {
        ArgumentNullException.ThrowIfNull(bound);
        return string.Format(CultureInfo.InvariantCulture, QuadratureBoundTemplate, bound);
    }

    /// <summary>Tooltip of "Monte Carlo price at K".</summary>
    public virtual string MonteCarloPriceTooltip =>
        "Mean discounted payoff of a call at K over the paths so far, ± one standard error.";

    /// <summary>Tooltip of "Semi-closed-form price at K".</summary>
    public virtual string SemiClosedPriceTooltip =>
        "Heston's price of the same call, computed as one integral; it does not depend on the seed.";

    /// <summary>Tooltip of "Error in standard errors": the error is unsigned (<see cref="Lab15PathsSnapshot.CheckError"/>).</summary>
    public virtual string ErrorInStandardErrorsTooltip =>
        "|Monte Carlo − semi-closed form| divided by the standard error; usually below 2.";

    /// <summary>Tooltip of "Paths whose variance reached 0".</summary>
    public virtual string ZeroShareTooltip =>
        "Share of the paths so far whose simulated variance was at or below 0 at some time step.";

    // The Paths charts (the Q-070 copy's *Chart titles*, *Canvas and SVG words*). The y titles each
    // have a ChartTitleWidths entry.

    /// <summary>The spot and variance charts' x-axis label (<c>data-paths-axis-x</c>).</summary>
    public virtual string TimeAxisX => "Time t (years)";

    /// <summary>The spot chart's y-axis label (<c>data-paths-axis-y</c>).</summary>
    public virtual string SpotAxisY => "Spot S";

    /// <summary>The variance chart's heading (Q badge; <c>data-variance-heading</c>).</summary>
    public virtual string VarianceHeading => "Variance v under Q";

    /// <summary>The variance chart's y-axis label (<c>data-variance-axis-y</c>).</summary>
    public virtual string VarianceAxisY => "Variance v";

    /// <summary>The label of the long-run line on the variance chart (<c>data-label-theta</c>).</summary>
    public virtual string ThetaLabel => "θ long run";

    /// <summary>The terminal distribution's heading (Q badge; <c>data-terminal-heading</c>).</summary>
    public virtual string TerminalHeading => "ln S_T against Black–Scholes";

    /// <summary>The terminal distribution's x-axis label (<c>data-terminal-axis-x</c>).</summary>
    public virtual string TerminalAxisX => "ln S_T";

    /// <summary>The check strike's label on the terminal distribution (<c>data-label-strike</c>).</summary>
    public virtual string StrikeLabel => "K";

    /// <summary>The check strike's label pinned at the left edge (<c>data-label-strike-below</c>, DEC-584).</summary>
    public virtual string StrikeBelowLabel => "◂ K";

    /// <summary>The check strike's label pinned at the right edge (<c>data-label-strike-above</c>, DEC-584).</summary>
    public virtual string StrikeAboveLabel => "K ▸";

    /// <summary>The below counter template (<c>data-counter-below</c>): "◂ {0} below".</summary>
    public virtual string BelowTemplate => "◂ {0} below";

    /// <summary>The below counter: "◂ 3 below".</summary>
    public virtual string Below(long below) =>
        string.Format(CultureInfo.InvariantCulture, BelowTemplate, NumberFormat.Prose.Integer(below));

    /// <summary>The above counter template (<c>data-counter-above</c>): "above {0} ▸".</summary>
    public virtual string AboveTemplate => "above {0} ▸";

    /// <summary>The above counter: "above 3 ▸".</summary>
    public virtual string Above(long above) =>
        string.Format(CultureInfo.InvariantCulture, AboveTemplate, NumberFormat.Prose.Integer(above));

    // The Paths tab's text alternatives (the Q-070 copy's *Island texts (start gate)*).

    /// <summary>The spot chart's accessible name.</summary>
    public virtual string PathsChartLabel =>
        "Simulated stock paths over time, the first 50, with the paths whose variance reached 0 highlighted";

    /// <summary>The variance chart's accessible name.</summary>
    public virtual string VarianceChartLabel => "Variance of the same paths over time, with the long-run level θ";

    /// <summary>The terminal distribution's accessible name.</summary>
    public virtual string TerminalChartLabel =>
        "Distribution of ln S_T over all paths against the Black–Scholes normal curve at the at-the-money implied "
        + "volatility, with the check strike K";

    /// <summary>The canvas's accessible name on Paths: it draws the three charts (<see cref="CanvasLabel"/> is Smile's).</summary>
    public virtual string PathsCanvasLabel => "Heston stock paths, their variance and the distribution of ln S_T";

    /// <summary>
    /// The Paths charts' summary (<c>#lab15-summary</c>, A11Y-04) of <paramref name="snapshot"/>'s
    /// Paths values for <paramref name="parameters"/>, at its prefix k of N = <c>paths</c>, with
    /// <paramref name="drawnZeroCount"/> of the drawn paths highlighted (read from the run). With
    /// paths: the paths, the model, the zero share, the variance and terminal charts and the check;
    /// "; the first 50 drawn" only above 50 paths, the highlighted count only when positive, the
    /// range clause only with a path outside the histogram's range; the nouns singular at k = 1 and
    /// "1 path lies below" at one path below the range. With none: what is drawn. Settled values only
    /// (no preview frame, no provisional snapshot).
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="snapshot"/> has no Paths values.</exception>
    public virtual string PathsSummary(Lab15Parameters parameters, Lab15Snapshot snapshot, long drawnZeroCount)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentOutOfRangeException.ThrowIfNegative(drawnZeroCount);
        var paths = snapshot.Paths ?? throw new ArgumentException("The snapshot has no Paths values.", nameof(snapshot));
        var k = paths.Prefix;
        var model = ModelList(parameters);
        var theta = Plain(parameters.LongRunVariance);
        var strike = Plain(CheckStrike(parameters));
        var semiClosed = NumberFormat.Prose.Real(paths.CheckPrice);
        if (k < 1)
        {
            return $"No paths yet of {NumberFormat.Prose.Integer(parameters.Paths)}, under the Heston model (risk-neutral, Q) "
                + $"with {model}. Drawn: the long-run line θ = {theta}, the Black–Scholes normal curve and the check strike "
                + $"K = {strike}; the semi-closed-form price at K is {semiClosed}.";
        }

        var zero = (long)Math.Round(paths.ZeroVarianceShare.Value * k);
        var below = paths.LogTerminal.Below;
        var above = paths.LogTerminal.Above;
        var volatility = (paths.ReferenceVolatility.Value * 100).ToString("0.0", CultureInfo.InvariantCulture);
        return $"{NumberFormat.Prose.Progress(k, parameters.Paths)} simulated stock {(k == 1 ? "path" : "paths")} under the "
            + $"Heston model (risk-neutral, Q) with {model}"
            + (k > Lab15.DrawnPathCount ? $"; the first {Lab15.DrawnPathCount} drawn" : string.Empty)
            + ". "
            + (k == 1
                ? $"{NumberFormat.Prose.Integer(zero)} of 1 path had its variance reach 0"
                : $"{NumberFormat.Prose.Integer(zero)} of {NumberFormat.Prose.Integer(k)} paths had their variance reach 0")
            + (drawnZeroCount > 0 ? $", {NumberFormat.Prose.Integer(drawnZeroCount)} of the drawn ones highlighted" : string.Empty)
            + $". Below, the variance of the drawn paths against θ = {theta} in the long run, and the distribution of ln S_T "
            + $"over all paths against the Black–Scholes normal curve at the at-the-money implied volatility {volatility} %"
            + (below + above > 0
                ? $"; {NumberFormat.Prose.Integer(below)} {(below == 1 ? "path lies" : "paths lie")} below and "
                    + $"{NumberFormat.Prose.Integer(above)} above its range"
                : string.Empty)
            + $". At K = {strike} the Monte Carlo price is {NumberFormat.Estimate(paths.CheckEstimate)} with standard error "
            + $"{NumberFormat.Estimate(paths.CheckStandardError)}, against the semi-closed-form price {semiClosed}.";
    }

    /// <summary>
    /// The Paths charts' summary in the DEC-54 state (above the work-warning level, before the first
    /// complete live frame) for <paramref name="parameters"/> and their <paramref name="theory"/>:
    /// the paths and their total step count <see cref="Lab15.StepCount"/> computed in the browser,
    /// and what is drawn meanwhile.
    /// </summary>
    public virtual string PathsAboveLevelSummary(Lab15Parameters parameters, Lab15Theory theory)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(theory);
        var steps = Lab15.StepCount(parameters.Maturity, parameters.StepsPerYear);
        return $"Too many path-steps to compute in advance: {NumberFormat.Prose.Integer(parameters.Paths)} paths of "
            + $"{NumberFormat.Prose.Integer(steps)} steps are computed in your browser. Shown meanwhile: the long-run line "
            + $"θ = {Plain(parameters.LongRunVariance)}, the Black–Scholes normal curve at the at-the-money implied volatility, "
            + $"the check strike K = {Plain(CheckStrike(parameters))} and its semi-closed-form price "
            + $"{NumberFormat.Prose.Real(theory.CheckPrice)}.";
    }

    /// <summary>
    /// The Paths readouts' polite announcement (A11Y-06) of <paramref name="snapshot"/> for
    /// <paramref name="parameters"/>, from settled values only, with no tab prefix and no lead:
    /// "{k} / {N} paths. Monte Carlo price at K = {K} {mc}, standard error {se}. Semi-closed-form
    /// price {sc}. Error {zse} standard errors. Variance reached 0 on {share} % of paths. {Feller}.";
    /// the numbers spoken, an undefined one "—", ". Error {zse} standard errors" left out while it is
    /// undefined; the quadrature-bound line is not announced.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="snapshot"/> has no Paths values.</exception>
    public virtual string PathsAnnouncement(Lab15Snapshot snapshot, Lab15Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        var paths = snapshot.Paths ?? throw new ArgumentException("The snapshot has no Paths values.", nameof(snapshot));
        var share = paths.ZeroVarianceShare.IsDefined
            ? NumberFormat.RealSpoken(paths.ZeroVarianceShare.Value * 100, Powers)
            : NumberFormat.Undefined;
        var error = paths.CheckErrorInStandardErrors.IsDefined
            ? $" Error {NumberFormat.EstimateSpoken(paths.CheckErrorInStandardErrors, Powers)} standard errors."
            : string.Empty;
        return $"{NumberFormat.Prose.Progress(paths.Progress, parameters.Paths)} paths. Monte Carlo price at "
            + $"K = {Plain(CheckStrike(parameters))} {NumberFormat.EstimateSpoken(paths.CheckEstimate, Powers)}, standard error "
            + $"{NumberFormat.EstimateSpoken(paths.CheckStandardError, Powers)}. Semi-closed-form price "
            + $"{NumberFormat.RealSpoken(paths.CheckPrice, Powers)}.{error} Variance reached 0 on {share} % of paths. "
            + $"{FellerLine(snapshot.Theory.FellerHolds)}.";
    }

    // The Paths tab's legend: one group per chart, in chart order, no lead.

    /// <summary>The legend group of the spot chart, which has no heading.</summary>
    public virtual string LegendSpotGroup => "Spot paths";

    /// <summary>The 50 drawn paths.</summary>
    public virtual string LegendSimulatedPaths => "Simulated paths (first 50)";

    /// <summary>A drawn path whose variance reached 0, in the highlight colour.</summary>
    public virtual string LegendVarianceReachedZero => "Variance reached 0";

    /// <summary>The legend group of the variance chart: its heading.</summary>
    public virtual string LegendVarianceGroup => VarianceHeading;

    /// <summary>The drawn paths' variance.</summary>
    public virtual string LegendVariancePaths => "Variance of the drawn paths (lines)";

    /// <summary>The long-run line at θ.</summary>
    public virtual string LegendTheta => "θ long run (dashed line)";

    /// <summary>The legend group of the terminal distribution: its heading.</summary>
    public virtual string LegendTerminalGroup => TerminalHeading;

    /// <summary>The histogram of ln S_T.</summary>
    public virtual string LegendTerminalBars => "Paths at each ln S_T (filled bars)";

    /// <summary>The normal density at the reference volatility.</summary>
    public virtual string LegendBlackScholesDensity => "Black–Scholes at the ATM implied volatility (dashed)";

    /// <summary>The check strike's vertical.</summary>
    public virtual string LegendCheckStrike => "Check strike K (vertical line)";

    // The model in the Paths summaries: "S₀ = {s0}, r = {r} %, v₀ = {v0}, θ = {theta}, κ = {kappa},
    // ξ = {xi} and ρ = {rho}, over T = {T} years at {steps} steps per year".
    private static string ModelList(Lab15Parameters parameters) =>
        $"S₀ = {Plain(parameters.Spot)}, r = {Percent(parameters.Rate)} %, v₀ = {Plain(parameters.InitialVariance)}, "
        + $"θ = {Plain(parameters.LongRunVariance)}, κ = {Plain(parameters.MeanReversion)}, ξ = {Plain(parameters.VolOfVol)} "
        + $"and ρ = {Plain(parameters.Correlation)}, over T = {Plain(parameters.Maturity)} years at "
        + $"{NumberFormat.Prose.Integer(parameters.StepsPerYear)} steps per year";

    // √v · 100 with one decimal: the approximate volatility of a variance, in percent.
    private static string RootPercent(double variance) =>
        (Math.Sqrt(variance) * 100).ToString("0.0", CultureInfo.InvariantCulture);

    // A rate stored as a fraction, shown in percent as its control shows it.
    private static string Percent(double fraction) =>
        Plain(Lab15Controls.Spec(Lab15.RateId).ToDisplay(fraction));

    // T/2 and T/4 in decimal, so a two-decimal maturity shows no float noise (0.15 / 4 is 0.0375);
    // the smiles' end labels (Lab15StageSvg, smile.js rowMaturity) write them as the legend does.
    internal static double Fraction(double maturity, int divisor) => (double)((decimal)maturity / divisor);

    // An input in running text.
    private static string Plain(double value) => NumberFormat.Prose.Plain(value);

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
