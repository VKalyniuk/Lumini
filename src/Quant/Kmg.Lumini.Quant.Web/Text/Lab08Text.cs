using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// LAB08's UI strings (spec Q-029, "LAB08 copy"; DEC-216, DEC-223, DEC-224), verbatim: the page's
/// title and description, the paper header, the explanation blocks, parameter labels and symbols,
/// presets, Try this, readouts with their tooltips, the phone strip, the announcement and the
/// summary, the accessible names, the legend, axes and chart headings, the canvas words, the
/// undefined reasons, the work warning, the texts above the work-warning level (DEC-54) and the
/// stage tag. Its formulas are in <see cref="Formulas.Lab08Theory"/>; strings every lab shares are
/// in <see cref="LabText"/>; the card's strings are in <see cref="CatalogueText"/>. LAB08 has no
/// product limit and no constraint, so it has no limit message.
/// </summary>
public class Lab08Text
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
        "Watch prices follow Brownian motion as Bachelier modelled them in 1900: see the spread grow like the square "
        + "root of time, prices fall below zero, and a geometric model part ways with the arithmetic one.";

    // The paper section (DEC-216; spec Q-048).

    /// <summary>
    /// The paper section's essay (spec Q-048, DEC-419), one paragraph each. Declared above
    /// <see cref="Paper"/>, which reads it: static initializers run in textual order.
    /// </summary>
    public virtual IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "At the end of the nineteenth century the Paris Bourse traded French government bonds, the rentes, together "
        + "with forward contracts and options on them, and their prices moved every day for no reason anyone could "
        + "predict. Louis Bachelier, who had studied mathematics at the Sorbonne, made this market the subject of his "
        + "doctoral thesis, Théorie de la spéculation, written under Henri Poincaré and defended in March 1900. "
        + "Poincaré's report observed that the subject lay a little apart from those candidates usually chose, and "
        + "the jury gave the thesis the grade honorable, short of the highest.",
        "Bachelier treated a price as the sum of many small, independent shocks. From that he derived the law of the "
        + "price at a later date: a normal distribution centred on today's price, whose spread grows with the square "
        + "root of the time ahead and which diffuses like heat in Fourier's equation, a comparison he drew himself. "
        + "He used the law to value the options traded on the Bourse and set his results against market data. The "
        + "mathematics is what is now called Brownian motion, five years before Einstein used it for particles in a "
        + "liquid. The model is arithmetic: prices move by amounts, not percentages, so they can fall below zero.",
        "Mathematicians took the work further - Kolmogorov cited it in 1931 when he laid the foundations of "
        + "continuous-time Markov processes - but economists overlooked it for half a century. In the 1950s Leonard "
        + "Savage came across the thesis and drew Paul Samuelson's attention to it; Samuelson later replaced the "
        + "arithmetic model with a geometric one, in which prices cannot turn negative, and that model became the "
        + "ground of Black–Scholes. The lab simulates Bachelier's arithmetic paths, so the spread growing with √t and "
        + "the paths that cross zero can be watched as they form.",
    ];

    /// <summary>
    /// LAB08's paper section: the year 1900, the essay and About's citation of Bachelier's thesis
    /// (<see cref="AboutText.References"/>, unchanged), as plain text (DEC-418), the citation in French (spec Q-060, R9).
    /// </summary>
    public LabPaperEntry Paper => new(1900, PaperParagraphs, AboutText.References[0], CitationLanguage: "fr");

    /// <summary>The paper's language after its citation: "{citation} (in French)".</summary>
    public virtual string PaperLanguage => "in French";

    // What you see.

    /// <summary>The "What you see" block.</summary>
    public virtual string WhatYouSee =>
        "Each path is one simulated price. It starts at S₀ and, over K equal time steps up to the horizon T, adds a "
        + "drift ν per year and a normal shock scaled by σ. The large chart draws up to 200 paths - the first 200 when "
        + "there are more - with path 1 highlighted, the dashed mean S₀ + νt and the shaded band of two standard "
        + "deviations, ±2σ√t. Below, the distribution of all M prices at the current time against the normal density. "
        + "With the GBM overlay on, each drawn path has a dashed geometric twin driven by the same shocks. With "
        + "increments shown, a third row compares the shocks with the standard normal, and the mean and variance of the "
        + "Brownian motion W with 0 and t.";

    // Theory (formulas from Formulas.Lab08Theory between the lead and the paragraphs).

    /// <summary>The lead of the Theory block.</summary>
    public virtual string TheoryLead =>
        "Brownian motion W starts at 0 and adds independent normal increments: over a time step Δt the change is normal "
        + "with mean 0 and variance Δt. So Wₜ has mean 0 and variance t, and its spread grows like √t. Bachelier's price "
        + "adds a drift and scales the shocks: Sₜ = S₀ + νt + σWₜ, a normal price with mean S₀ + νt and variance σ²t.";

    /// <summary>The Theory paragraph on negative prices (LAB08-1).</summary>
    public virtual string TheoryNegativePrices =>
        "The Bachelier model allows negative prices. Nothing stops a normal shock from carrying Sₜ below 0, and the "
        + "model never floors a path at zero: when S₀ is small against σ√T, a visible share of the paths ends below "
        + "zero, matching P(Sₜ < 0). Real share prices cannot go negative, which is one reason the geometric model "
        + "replaced Bachelier's for stocks; some prices, such as interest rates and a few commodities, have gone "
        + "negative, and the arithmetic model is still used for them.";

    /// <summary>The Theory paragraph on time and spread.</summary>
    public virtual string TheoryScaling =>
        "Time and spread are tied: four times the horizon gives twice the spread, since the standard deviation is "
        + "σ√t. Changing T rescales the same paths rather than drawing new ones, and changing the number of steps K "
        + "redraws the paths on a new time grid from the same shocks.";

    /// <summary>The Theory paragraph on the geometric twin.</summary>
    public virtual string TheoryGbm =>
        "The geometric twin uses the same shocks with the volatility σ/S₀ and drift ν/S₀, so both models start with "
        + "the same drift and spread. Over a short horizon with small σ the two paths stay close; over a long horizon "
        + "the geometric one stays above 0 and grows a long right tail, while the arithmetic one stays symmetric and "
        + "can go negative.";

    /// <summary>The Theory block's paragraphs after the lead and the formulas.</summary>
    public virtual IReadOnlyList<string> Theory => [TheoryNegativePrices, TheoryScaling, TheoryGbm];

    // Caveats.

    /// <summary>The Caveats block, one paragraph each.</summary>
    public virtual IReadOnlyList<string> Caveats { get; } =
    [
        "Readouts average over the M paths at one time. With M = 400 at the defaults the mean price wobbles around "
        + "S₀ + νt by about σ√t/√M - about 1 at t = 1.",
        "At most 200 paths are drawn, to keep the chart readable; the readouts and the histograms count every path.",
        "Changing S₀, σ, ν or T transforms the same random shocks; more paths add new ones at the end, and a new "
        + "number of steps lays the same shocks on a new time grid.",
        "The paths chart shows the band with a little room around it; the few paths that leave it are cut at the edge. "
        + "The distribution covers where 99.8 % of prices are expected over the whole horizon, and prices beyond it are "
        + "counted in ◂ below and above ▸, not dropped.",
        "The GBM overlay is drawn only for S₀ > 0: its volatility σ/S₀ is undefined at a zero price.",
    ];

    // Presets (labels DEC-223; ids and values DEC-211).

    /// <summary>A preset's label, by its Q-028 id.</summary>
    public virtual string PresetLabel(string id) => id switch
    {
        "standard" => "Standard (S₀ = 100, σ = 20)",
        "drift-up" => "Upward drift (ν = 20)",
        "drift-down" => "Downward drift (ν = −20)",
        "near-zero" => "Near zero (S₀ = 20)",
        _ => throw Unknown(nameof(id), id),
    };

    // Try this, in DEC-212's order.

    /// <summary>The title of a Try-this experiment, by its Q-028 id.</summary>
    public virtual string TryThisTitle(string id) => id switch
    {
        "try-one-path" => "One path is not a distribution",
        "try-scaling" => "Four times the time, twice the spread",
        "try-negative-prices" => "Prices can go negative",
        "try-gbm-agrees" => "Short and calm: the models agree",
        "try-gbm-diverges" => "Long and wild: the models part",
        "try-increments" => "The building blocks",
        _ => throw Unknown(nameof(id), id),
    };

    /// <summary>What to watch for in a Try-this experiment, by its Q-028 id.</summary>
    public virtual string TryThisText(string id) => id switch
    {
        "try-one-path" =>
            "A single price path over a year. Its variance readouts say 'Needs at least 2 paths.': one path shows a "
            + "history, not a spread. Now drag Paths M up to 400: the paths fan out inside the band, and the readouts "
            + "start to follow their theory.",
        "try-scaling" =>
            "400 paths over four years. The band ends at ±80 around S₀, twice the ±40 of one year. Drag T between 1 and "
            + "4: the same paths stretch and the band widens like √T.",
        "try-negative-prices" =>
            "S₀ = 20 with σ = 20 over five years. About a third of the paths end below 0, close to P(S_T < 0) ≈ 0.33. "
            + "Bachelier's model has no floor at zero.",
        "try-gbm-agrees" =>
            "With σ = 5 over three months each geometric twin almost covers its path: over a short horizon with small "
            + "volatility the two models are nearly the same.",
        "try-gbm-diverges" =>
            "S₀ = 40 with σ = 20 over five years. About one path in five ends below 0 under Bachelier, "
            + "P(S_T < 0) ≈ 0.19, while every geometric twin stays above 0 and the highest run off the top of the chart.",
        "try-increments" =>
            "The shocks Z behind every path, against the standard normal, and the mean and variance of W over time "
            + "against 0 and t: Brownian motion is built from independent normal steps whose variance adds up to t.",
        _ => throw Unknown(nameof(id), id),
    };

    // Parameters (DEC-221; units LAB08-3, FIN-02).

    /// <summary>
    /// A parameter's panel label, by its Q-028 id, with its unit where it has one; also the label a
    /// rejected link key names.
    /// </summary>
    public virtual string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab08.InitialPriceId => "Initial price S₀",
        Lab08.VolatilityId => "Volatility σ (price/√yr)",
        Lab08.DriftId => "Drift ν (price/yr)",
        Lab08.HorizonId => "Horizon T (years)",
        Lab08.StepsId => "Steps K",
        Lab08.PathsId => "Paths M",
        Lab08.GbmId => "GBM overlay",
        Lab08.IncrementsId => "Show increments",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// <see cref="ParameterLabel"/> split before its symbol - "Volatility σ (price/√yr)" is
    /// ("Volatility", "σ (price/√yr)") - so the markup can keep the symbol's and the unit's case
    /// under a label whose case a token changes (spec Q-008). The two checkboxes have no symbol.
    /// </summary>
    public (string Name, string? Symbol) ParameterLabelParts(string parameterId)
    {
        var label = ParameterLabel(parameterId);
        if (parameterId is Lab08.GbmId or Lab08.IncrementsId)
        {
            return (label, null);
        }

        var at = label.IndexOf(" " + ParameterSymbol(parameterId), StringComparison.Ordinal);
        return (label[..at], label[(at + 1)..]);
    }

    /// <summary>A numeric parameter's symbol, by its Q-028 id, as an input message names it.</summary>
    public virtual string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab08.InitialPriceId => "S₀",
        Lab08.VolatilityId => "σ",
        Lab08.DriftId => "ν",
        Lab08.HorizonId => "T",
        Lab08.StepsId => "K",
        Lab08.PathsId => "M",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// The label of a rejected link key (ENG-42), as LAB07's: <c>s</c> "Seed", <c>t</c> "Progress",
    /// <c>v</c> "Engine version"; a parameter key names the panel label of <paramref name="parameterId"/>.
    /// </summary>
    public string RejectedKeyLabel(string key, string? parameterId) => key switch
    {
        _ when parameterId is not null => ParameterLabel(parameterId),
        _ => throw Unknown(nameof(key), key),
    };

    // The work warning (ENG-63, DEC-49).

    /// <summary>
    /// The work-warning line for <paramref name="steps"/> (K) and <paramref name="paths"/> (M):
    /// "K × M = 250 000 steps", "K × M = 5.0 M steps", with "×" U+00D7.
    /// </summary>
    public virtual string WorkWarning(long steps, long paths)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(steps);
        ArgumentOutOfRangeException.ThrowIfNegative(paths);
        return $"K × M = {NumberFormat.Prose.WorkTotal(steps * paths)} steps";
    }

    // Undefined readouts (as Lab06Text's).

    /// <summary>The reason every empirical readout has no value at k = 0.</summary>
    public virtual string NeedsOneStep => "Needs at least 1 step.";

    /// <summary>The variances' reason at M = 1 (k = 0 takes precedence).</summary>
    public virtual string NeedsTwoPaths => "Needs at least 2 paths.";

    /// <summary>
    /// Why an empirical readout has no value: the engine's <c>NeedsAtLeastObservations(1)</c> (every
    /// estimate at k = 0) reads "Needs at least 1 step.", and <c>NeedsAtLeastObservations(2)</c> (the
    /// variances at M = 1) "Needs at least 2 paths.". The engine reports needing 1 at k = 0 for every
    /// estimate, so k = 0 wins without a page rule.
    /// </summary>
    public virtual string ForUndefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOneStep,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoPaths,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    // Readouts: names and tooltips (DEC-207, DEC-224). Every theory value and the time are at the
    // snapshot's progress, every empirical value at its prefix.

    /// <summary>Readout "Time".</summary>
    public virtual string Time => "Time";

    /// <summary>Tooltip of "Time".</summary>
    public virtual string TimeTooltip => "Time elapsed and the horizon T.";

    /// <summary>
    /// A time in years as the Time readout and the summaries write it: three decimals,
    /// "0.500", "1.000" (t and T in one number format).
    /// </summary>
    public static string Years(double years) => years.ToString("0.000", CultureInfo.InvariantCulture);

    /// <summary>The Time readout: "0.500 / 1.000 years".</summary>
    public virtual string TimeProgress(double t, double horizon) => $"{Years(t)} / {Years(horizon)} years";

    /// <summary>The Time readout's second line: "step 125 of 250".</summary>
    public virtual string StepOfSteps(long k, long steps) =>
        $"step {NumberFormat.Integer(k)} of {NumberFormat.Integer(steps)}";

    /// <summary>Readout "Mean price".</summary>
    public virtual string MeanPrice => "Mean price";

    /// <summary>Tooltip of "Mean price".</summary>
    public virtual string MeanPriceTooltip => "The average of Sₜ over all M paths.";

    /// <summary>The mean price's theory, "E[Sₜ]".</summary>
    public const string ExpectedPrice = "E[Sₜ]";

    /// <summary>Tooltip of "E[Sₜ]".</summary>
    public const string ExpectedPriceTooltip = "S₀ + νt.";

    /// <summary>Readout "Variance of prices".</summary>
    public virtual string VarianceOfPrices => "Variance of prices";

    /// <summary>The unit of "Variance of prices".</summary>
    public virtual string VarianceOfPricesUnit => "price²";

    /// <summary>Tooltip of "Variance of prices".</summary>
    public virtual string VarianceOfPricesTooltip => "The sample variance of Sₜ over all M paths, dividing by M − 1.";

    /// <summary>The price variance's theory, "Var(Sₜ)".</summary>
    public const string PriceVariance = "Var(Sₜ)";

    /// <summary>Tooltip of "Var(Sₜ)".</summary>
    public const string PriceVarianceTooltip = "σ²t.";

    /// <summary>Readout "Mean of W".</summary>
    public virtual string MeanOfW => "Mean of W";

    /// <summary>Tooltip of "Mean of W".</summary>
    public virtual string MeanOfWTooltip => "The average of the Brownian motion Wₜ over all M paths.";

    /// <summary>The mean of W's theory, "E[Wₜ]".</summary>
    public const string ExpectedW = "E[Wₜ]";

    /// <summary>Tooltip of "E[Wₜ]".</summary>
    public const string ExpectedWTooltip = "0.";

    /// <summary>Readout "Variance of W".</summary>
    public virtual string VarianceOfW => "Variance of W";

    /// <summary>The unit of "Variance of W".</summary>
    public virtual string VarianceOfWUnit => "years";

    /// <summary>Tooltip of "Variance of W".</summary>
    public virtual string VarianceOfWTooltip => "The sample variance of Wₜ over all M paths.";

    /// <summary>The variance of W's theory, "Var(Wₜ)".</summary>
    public const string WVariance = "Var(Wₜ)";

    /// <summary>Tooltip of "Var(Wₜ)".</summary>
    public const string WVarianceTooltip = "t.";

    /// <summary>Readout "Share below 0".</summary>
    public virtual string ShareBelowZero => "Share below 0";

    /// <summary>Tooltip of "Share below 0".</summary>
    public virtual string ShareBelowZeroTooltip => "Share of the M paths whose price is below 0 now.";

    /// <summary>The share's second line: "125 / 400 paths below 0", "1 / 1 path below 0".</summary>
    public virtual string PathsBelowZero(long count, long paths) =>
        PathsProgress(count, paths) + " below 0";

    // "125 / 400 paths", "0 / 1 path": the count of paths with its noun, singular at M = 1.
    private static string PathsProgress(long count, long paths) =>
        NumberFormat.Progress(count, paths) + (paths == 1 ? " path" : " paths");

    /// <summary>The share's theory, "P(Sₜ &lt; 0)".</summary>
    public const string NegativeProbability = "P(Sₜ < 0)";

    /// <summary>Tooltip of "P(Sₜ &lt; 0)".</summary>
    public virtual string NegativeProbabilityTooltip => "Φ(−(S₀ + νt)/(σ√t)), 0 at t = 0.";

    /// <summary>
    /// The readouts' polite announcement (A11Y-06), from final values only: "{t} / {T} years. Mean
    /// price {m}, E[Sₜ] {e}. Variance of prices {v}, Var(Sₜ) {vt}. Share below 0 {s}, {n} / {M}
    /// paths, P(Sₜ &lt; 0) {p}." The time and the theory are at the snapshot's progress, T from its
    /// theory; an undefined value reads "—" and leaves out its counts.
    /// </summary>
    public virtual string ReadoutAnnouncement(Lab08Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var k = snapshot.Progress;
        var counts = snapshot.NegativeShare.IsDefined
            ? $", {PathsProgress(snapshot.NegativeCount, snapshot.Paths)}"
            : string.Empty;

        return $"{Years(theory.TimeAt(k))} / {Years(theory.Horizon)} years. "
            + $"{MeanPrice} {NumberFormat.EstimateSpoken(snapshot.PriceMean, Powers)}, "
            + $"{ExpectedPrice} {NumberFormat.RealSpoken(theory.PriceMeanAt(k), Powers)}. "
            + $"{VarianceOfPrices} {NumberFormat.EstimateSpoken(snapshot.PriceVariance, Powers)}, "
            + $"{PriceVariance} {NumberFormat.RealSpoken(theory.PriceVarianceAt(k), Powers)}. "
            + $"{ShareBelowZero} {NumberFormat.EstimateSpoken(snapshot.NegativeShare, Powers)}{counts}, "
            + $"{NegativeProbability} {NumberFormat.RealSpoken(theory.NegativeShareAt(k), Powers)}.";
    }

    // The phone strip (under 768 px): Time t / T, then the mean pair, then the share pair.

    /// <summary>The strip's mean pair: "Mean | theory".</summary>
    public virtual string StripMean => "Mean | theory";

    /// <summary>The strip's share pair: "Below 0 | theory".</summary>
    public virtual string StripBelowZero => "Below 0 | theory";

    // The charts' text alternatives (A11Y-05; Accessible names and Summary).

    /// <summary>The stage's accessible name.</summary>
    public virtual string StageChartLabel =>
        "Simulated price paths over time, with the mean and a band of two standard deviations";

    /// <summary>The distribution chart's accessible name.</summary>
    public virtual string DistributionChartLabel =>
        "Distribution of the prices at the current time against the normal density";

    /// <summary>The increments chart's accessible name.</summary>
    public virtual string IncrementsChartLabel => "Histogram of the shocks against the standard normal";

    /// <summary>The moments chart's accessible name.</summary>
    public virtual string MomentsChartLabel => "Mean and variance of the Brownian motion over time against 0 and t";

    /// <summary>The canvas's accessible name: it draws every chart.</summary>
    public virtual string CanvasLabel => "Price paths, their distribution and their shocks";

    /// <summary>
    /// The summary sentence of the stage (<c>#lab08-summary</c>, A11Y-04) at step <paramref name="k"/>
    /// of <paramref name="parameters"/>, with <paramref name="mean"/> the paths' mean price and
    /// <paramref name="belowZero"/> of them below 0; times by <see cref="Years"/>, real values to 4
    /// significant digits. "the first 200 drawn, " only when M &gt; 200; ", each with its geometric
    /// twin" only when the overlay is on and defined (flag bit 2); ", and the shocks and the moments
    /// of W" only when the increments are shown; at k = 0 the "No time has passed" sentence. At M = 1
    /// the noun and the words tied to it are singular ("1 simulated price path", "its"). While the
    /// overlay is on and undefined, it ends with <see cref="GbmUndefinedCaption"/> (DEC-231).
    /// </summary>
    public virtual string ChartSummary(long k, Lab08Parameters parameters, double mean, long belowZero)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var theory = Lab08Theory.For(parameters);
        var m = NumberFormat.Prose.Integer(parameters.Paths);
        var s0 = NumberFormat.Prose.Plain(parameters.InitialPrice);
        var horizon = Years(parameters.Horizon);
        var one = parameters.Paths == 1;

        if (k < 1)
        {
            return $"No time has passed: {m} {(one ? "price path, at" : "price paths, all at")} S₀ = {s0}. "
                + $"The mean and the band are drawn over the horizon of {horizon} years.{GbmUndefinedSentence(parameters)}";
        }

        var t = Years(theory.TimeAt((int)k));
        var drawn = parameters.Paths > DrawnPaths ? $"the first {NumberFormat.Prose.Integer(DrawnPaths)} drawn, " : string.Empty;
        var gbm = parameters.ShowGbm && theory.GbmVolatility.IsDefined
            ? (one ? ", with its geometric twin" : ", each with its geometric twin")
            : string.Empty;
        var increments = parameters.ShowIncrements ? ", and the shocks and the moments of W" : string.Empty;
        return $"{m} simulated price {(one ? "path" : "paths")} from S₀ = {s0}, {t} of {horizon} years in, with "
            + $"volatility σ = {NumberFormat.Prose.Plain(parameters.Volatility)} and drift ν = "
            + $"{NumberFormat.Prose.Plain(parameters.Drift)}; {drawn}with the mean S₀ + νt and a band of two standard "
            + $"deviations{gbm}. At t = {t} {(one ? "its" : "their")} mean is {NumberFormat.Prose.Real(mean)} against "
            + $"{NumberFormat.Prose.Real(theory.PriceMeanAt((int)k))}, and {NumberFormat.Prose.Integer(belowZero)} of "
            + $"{m} {(one ? "is" : "are")} below 0. Below, the distribution of {(one ? "its price" : "their prices")} "
            + $"against the normal density{increments}.{GbmUndefinedSentence(parameters)}";
    }

    /// <summary>
    /// The summary sentence of the stage in the DEC-54 state (above the work-warning level, before
    /// the first complete live frame), at any step <paramref name="k"/>, 0 included; while the
    /// overlay is on and undefined, it ends with <see cref="GbmUndefinedCaption"/> (DEC-231).
    /// </summary>
    public virtual string AboveLevelSummary(long k, Lab08Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var one = parameters.Paths == 1;
        var t = Years(Lab08Theory.For(parameters).TimeAt((int)k));
        return $"Too many steps to compute in advance: {NumberFormat.Prose.Integer(parameters.Paths)} "
            + $"{(one ? "path" : "paths")} of {NumberFormat.Prose.Integer(parameters.Steps)} steps "
            + $"{(one ? "is" : "are")} computed in your browser. Shown meanwhile: the mean and the band, and the normal "
            + $"density at t = {t}.{GbmUndefinedSentence(parameters)}";
    }

    /// <summary>
    /// The reason under the GBM checkbox (<c>#lab08-gbm-reason</c>, DEC-231):
    /// <see cref="GbmUndefinedCaption"/> while the overlay is on and its volatility σ/S₀ undefined
    /// (S₀ = 0 or tiny); null otherwise. The checkbox stays enabled and checked either way.
    /// </summary>
    public string? GbmReason(Lab08Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return parameters.ShowGbm && !Lab08Theory.For(parameters).GbmVolatility.IsDefined ? GbmUndefinedCaption : null;
    }

    // The summary's closing sentence while the overlay is on and undefined, after a space; empty otherwise.
    private string GbmUndefinedSentence(Lab08Parameters parameters) =>
        GbmReason(parameters) is { } reason ? $" {reason}" : string.Empty;

    // Legend: one, after every chart, in three groups in chart order.

    /// <summary>The legend group of the paths chart.</summary>
    public virtual string LegendPathsGroup => "Paths";

    /// <summary>The paths chart: path 1.</summary>
    public virtual string LegendHighlight => "Path 1 (highlighted)";

    /// <summary>The paths chart: the other drawn paths.</summary>
    public virtual string LegendOtherPaths => "Other paths";

    /// <summary>The paths chart: the GBM twins, when the overlay is on.</summary>
    public virtual string LegendGbmTwins => "GBM twins (dashed)";

    /// <summary>The paths chart: the mean line.</summary>
    public virtual string LegendMeanLine => "Mean S₀ + νt (dashed)";

    /// <summary>The paths chart: the band.</summary>
    public virtual string LegendBand => "Band ± 2σ√t (shaded)";

    /// <summary>The legend group of the distribution chart.</summary>
    public virtual string LegendDistributionGroup => "Distribution";

    /// <summary>The distribution chart: the bars.</summary>
    public virtual string LegendPriceBars => "Paths at each price (filled bars)";

    /// <summary>The distribution chart: the normal density.</summary>
    public virtual string LegendNormalDensity => "Normal density (dashed)";

    /// <summary>The distribution chart: the tint below 0.</summary>
    public virtual string LegendBelowZero => "Below 0 (tinted)";

    /// <summary>The legend group of the increments row.</summary>
    public virtual string LegendIncrementsGroup => "Increments";

    /// <summary>The increments chart: the bars.</summary>
    public virtual string LegendShockBars => "Shocks (filled bars)";

    /// <summary>The increments chart: the standard normal density.</summary>
    public virtual string LegendStandardNormal => "N(0, 1) (dashed)";

    /// <summary>The moments chart: the empirical lines.</summary>
    public virtual string LegendMomentLines => "Var(Wₜ) and mean of Wₜ (lines)";

    /// <summary>The moments chart: the theory lines.</summary>
    public virtual string LegendMomentTheory => "t and 0 (dashed)";

    // Axes and chart headings (DEC-218..220). The y titles each have a ChartTitleWidths entry.

    /// <summary>The paths chart's x-axis label.</summary>
    public virtual string PathsAxisX => "Time t (years)";

    /// <summary>The paths chart's y-axis label.</summary>
    public virtual string PathsAxisY => "Price S";

    /// <summary>The distribution chart's heading.</summary>
    public virtual string DistributionHeading => "Distribution of Sₜ";

    /// <summary>The increments chart's heading (DEC-228).</summary>
    public virtual string IncrementsHeading => "Shocks Z";

    /// <summary>The moments chart's heading (DEC-228).</summary>
    public virtual string MomentsHeading => "Moments of Wₜ";

    /// <summary>The distribution chart's x-axis label: the paths chart's y axis.</summary>
    public virtual string DistributionAxisX => "Price S";

    /// <summary>The distribution chart's y-axis label.</summary>
    public virtual string DistributionAxisY => "Density";

    /// <summary>The increments chart's x-axis label.</summary>
    public virtual string IncrementsAxisX => "Shock Z";

    /// <summary>The increments chart's y-axis label.</summary>
    public virtual string IncrementsAxisY => "Density";

    /// <summary>The moments chart's x-axis label.</summary>
    public virtual string MomentsAxisX => "Time t (years)";

    /// <summary>The moments chart's y-axis label (DEC-220).</summary>
    public virtual string MomentsAxisY => "Mean (√yr) and variance (yr) of Wₜ";

    // The canvas words (as LAB06's): the module holds no copy of its own, so the stage passes these
    // as data attributes. A template's {0}, {1} and {2} are filled by the module; the C# helpers
    // fill them the same way for the SVG.

    /// <summary>The paths chart's caption template when M &gt; 200: "Showing 200 of {0} paths".</summary>
    public virtual string ShowingPathsTemplate => "Showing 200 of {0} paths";

    /// <summary>The paths chart's caption when M &gt; 200: "Showing 200 of 500 paths".</summary>
    public virtual string ShowingPaths(long paths) => Fill(ShowingPathsTemplate, paths);

    /// <summary>The paths chart's caption when the overlay is on and undefined (flag bit 3, DEC-209).</summary>
    public virtual string GbmUndefinedCaption => "The GBM overlay needs S₀ > 0.";

    /// <summary>What joins several captions of the paths chart: " · ".</summary>
    public const string CaptionSeparator = " · ";

    /// <summary>The paths chart's zero line label (drawn only when 0 is in the y range).</summary>
    public const string ZeroLineLabel = "0";

    /// <summary>The below counter template: "◂ {0} below".</summary>
    public virtual string BelowTemplate => "◂ {0} below";

    /// <summary>The below counter: "◂ 3 below".</summary>
    public virtual string Below(long below) => Fill(BelowTemplate, below);

    /// <summary>The above counter template: "above {0} ▸".</summary>
    public virtual string AboveTemplate => "above {0} ▸";

    /// <summary>The above counter: "above 3 ▸".</summary>
    public virtual string Above(long above) => Fill(AboveTemplate, above);

    /// <summary>
    /// The distribution chart's caption template: "At t = {0} years, step {1} of {2}", {0} in the
    /// <see cref="Years"/> format.
    /// </summary>
    public virtual string DistributionCaptionTemplate => "At t = {0} years, step {1} of {2}";

    /// <summary>
    /// The distribution chart's caption: "At t = 0.500 years, step 125 of 250", where
    /// <paramref name="k"/> is the step the bars are from (the snapshot's prefix) and
    /// <paramref name="t"/> its time.
    /// </summary>
    public virtual string DistributionCaption(double t, long k, long steps) =>
        string.Format(
            CultureInfo.InvariantCulture,
            DistributionCaptionTemplate,
            Years(t),
            NumberFormat.Prose.Plain(k),
            NumberFormat.Prose.Plain(steps));

    /// <summary>The standard normal curve's label on the increments chart.</summary>
    public const string StandardNormalLabel = "N(0, 1)";

    /// <summary>The increments chart's caption at k = 0.</summary>
    public virtual string NoStepsYet => "No steps yet.";

    /// <summary>The moments chart's label of the empirical variance line.</summary>
    public const string VarianceLineLabel = "Var(Wₜ)";

    /// <summary>The moments chart's label of the variance's theory line.</summary>
    public const string VarianceTheoryLabel = "t";

    /// <summary>The moments chart's label of the empirical mean line.</summary>
    public virtual string MeanLineLabel => "mean of Wₜ";

    /// <summary>The moments chart's label of the mean's theory line.</summary>
    public const string MeanTheoryLabel = "0";

    // The stage tag (DEC-44, DEC-46), with LAB08's unit, the step: as LAB06's.

    /// <summary>
    /// The preview tag at 768 px and up, a template the stage module fills ({0} the prefix, {1} the
    /// steps shown): "Preview: first {0} of {1} steps" (spec Q-060, R2).
    /// </summary>
    public virtual string PreviewTagWide => "Preview: first {0} of {1} steps";

    /// <summary>The progress readout with its unit: "120 / 500 steps", "1 / 1 step" (LAB06's format).</summary>
    public virtual string StepsProgress(long k, long total) =>
        NumberFormat.Progress(k, total) + (total == 1 ? " step" : " steps");

    // The number of paths the paths chart draws at most (DS-14), as the summary names it.
    private const int DrawnPaths = 200;

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
