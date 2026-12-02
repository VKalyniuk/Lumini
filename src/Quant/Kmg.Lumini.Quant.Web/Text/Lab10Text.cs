using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// LAB10's UI strings (spec Q-035, "Q-035 - LAB10 copy"; the Hedging tab spec Q-036, "Q-036 - LAB10
/// Hedging copy"), verbatim:
/// the page's title and description, the header question, the paper header, the tab labels, the
/// captions, the "What you see" blocks, presets, Try this, the Theory and its caveats, the panel's
/// labels, the readouts with their undefined reasons, the work warning, and the axes and headings of
/// the three charts. Its formulas are in <see cref="Formulas.Lab10Theory"/>; strings every lab shares
/// are in <see cref="LabText"/>; the Methodology paragraphs are in <see cref="MethodologyText"/>.
/// Rates and volatilities are fractions in the engine and the link and shown in percent (DEC-278),
/// through the percent controls' spec (<see cref="Lab10Controls"/>). The copy has no " - " prose
/// dash: colons and commas, and "—" only for an undefined readout. The Hedging tab's strings follow
/// each Price and Monte Carlo group; its formulas are in <see cref="Formulas.Lab10HedgeTheory"/>.
/// </summary>
public class Lab10Text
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
        "Price a European option with the Black–Scholes formula, check the price by Monte Carlo under the risk-neutral "
        + "measure, and see how closely a delta hedge copies the option when it can trade only at discrete dates.";

    // The paper section (DEC-238; spec Q-048).

    /// <summary>
    /// The paper section's essay (spec Q-048, DEC-419), one paragraph each. Declared above
    /// <see cref="Paper"/>, which reads it: static initializers run in textual order.
    /// </summary>
    public virtual IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Options are old, but before 1973 nobody could say what one should cost without guessing how fast the stock "
        + "was expected to grow and how much investors disliked risk. Earlier formulas, Paul Samuelson's for warrants "
        + "among them, needed both. Fischer Black and Myron Scholes worked on the problem from the late 1960s, and "
        + "journals at first turned their paper down; the Journal of Political Economy published it in 1973, the year "
        + "the Chicago Board Options Exchange opened as the first exchange for listed stock options.",
        "Their insight was that the option can be copied. Holding a certain number of shares, changed continuously as "
        + "the price moves, and borrowing or lending the rest makes a portfolio that pays exactly what the option "
        + "pays. If the copy and the option cost different amounts, buying one and selling the other would give a "
        + "riskless profit, so the option's price is the cost of the copy. That price depends on the stock's "
        + "volatility but not on its expected return. Robert Merton gave another derivation the same year and "
        + "extended it.",
        "Traders took the formula up quickly, and within a few years many carried calculators programmed with it. The "
        + "1987 crash showed its limit: one volatility no longer fitted options at every strike, the problem the "
        + "Dupire lab takes up. Merton and Scholes received the Nobel Memorial Prize in Economic Sciences in 1997; "
        + "Black had died in 1995. The lab prices a call by the formula and by Monte Carlo, and runs the copy itself, "
        + "so the hedge's error can be seen to shrink as it is rebalanced more often.",
    ];

    /// <summary>
    /// LAB10's paper section: the year 1973, the essay and About's citation of Black and Scholes's paper
    /// (<see cref="AboutText.References"/>, unchanged), as plain text (DEC-418). The paper is in English, so the section names no language.
    /// </summary>
    public LabPaperEntry Paper => new(1973, PaperParagraphs, AboutText.References[2]);

    /// <summary>
    /// The lead of the paper section's equations (spec Q-052, P2; DEC-425), before
    /// <see cref="Formulas.Lab10Paper"/>, after the essay and before the citation.
    /// </summary>
    public virtual string PaperEquations =>
        "The paper's model and its equation: under the real-world measure P the stock has drift μ and volatility σ, "
        + "and the value V(t, S) of any option on it solves the Black–Scholes equation, with the payoff as its value "
        + "at maturity. μ is not in the equation: the hedge that leads to it cancels the stock's move, drift included.";

    // The tab strip (DEC-271).

    /// <summary>The label of tab A.</summary>
    public virtual string PriceTab => "Price";

    /// <summary>The label of tab B.</summary>
    public virtual string MonteCarloTab => "Monte Carlo";

    /// <summary>The label of tab C.</summary>
    public virtual string HedgingTab => "Hedging";

    /// <summary>A tab's label.</summary>
    public virtual string TabLabel(Lab10Tab tab) => tab switch
    {
        Lab10Tab.Price => PriceTab,
        Lab10Tab.MonteCarlo => MonteCarloTab,
        Lab10Tab.Hedging => HedgingTab,
        _ => throw Unknown(nameof(tab), tab),
    };

    // Captions (the copy's *Captions*).

    /// <summary>The Price chart's caption at T = 0; it wins when σ = 0 too.</summary>
    public virtual string ExpiredCaption => "At expiry the value is the payoff.";

    /// <summary>The Price chart's caption at σ = 0 and T &gt; 0.</summary>
    public virtual string NoDiffusionCaption =>
        "With no volatility the price at maturity is certain: the value is its payoff, discounted at r.";

    /// <summary>
    /// The Price chart's caption: <see cref="ExpiredCaption"/> at T = 0 (also when σ = 0),
    /// <see cref="NoDiffusionCaption"/> at σ = 0 and T &gt; 0, else none.
    /// </summary>
    public string? PriceCaption(bool expired, bool noDiffusion) =>
        expired ? ExpiredCaption : noDiffusion ? NoDiffusionCaption : null;

    /// <summary>The distribution of S_T's caption at σ√T = 0.</summary>
    public virtual string TerminalNoDiffusionCaption => "With no volatility every path ends at S₀e^{bT}.";

    /// <summary>The Monte Carlo charts' caption under P.</summary>
    public virtual string UnderPCaption => "Discounted expected payoff under P: not the arbitrage-free price.";

    // What you see.

    /// <summary>The "What you see" block on the Price tab.</summary>
    public virtual string WhatYouSeePrice =>
        "The curve is the Black–Scholes value of the option for every spot price between a quarter of the strike and "
        + "twice the strike, with the other inputs as set. The dashed line is the payoff at maturity; as T falls to 0 "
        + "the curve sinks onto it. The marker is the value at today's spot S₀. The tick on the spot axis marks Ke⁻ʳᵀ, "
        + "the strike discounted to today.";

    /// <summary>The "What you see" block on the Monte Carlo tab.</summary>
    public virtual string WhatYouSeeMonteCarlo =>
        "Each path draws one price at maturity S_T from the model and pays the option on it. The top chart shows the "
        + "average discounted payoff as paths accumulate, on a log scale, inside the band where 95 % of such averages "
        + "fall, against the Black–Scholes price. The histogram shows where the paths ended, against the lognormal "
        + "density.";

    /// <summary>The "What you see" block on the Hedging tab.</summary>
    public virtual string WhatYouSeeHedging =>
        "The top rows follow path 1, one simulated price under the real-world measure P: the price; the value of the "
        + "hedge, the premium received for the option invested in Δ shares and cash and rebalanced at the chosen "
        + "frequency, against the option's model value; and the delta Δ held. Below, the hedge error over all M paths: "
        + "the hedge's value minus the option's. The small chart compares the spread of that error for the four "
        + "frequencies with an approximate rule.";

    /// <summary>The "What you see" block of <paramref name="tab"/>.</summary>
    public virtual string WhatYouSee(Lab10Tab tab) => tab switch
    {
        Lab10Tab.Price => WhatYouSeePrice,
        Lab10Tab.MonteCarlo => WhatYouSeeMonteCarlo,
        Lab10Tab.Hedging => WhatYouSeeHedging,
        _ => throw Unknown(nameof(tab), tab),
    };

    // Theory (formulas from Formulas.Lab10Theory between the lead and the paragraphs).

    /// <summary>The lead of the Theory block.</summary>
    public virtual string TheoryLead =>
        "Under the risk-neutral measure Q every asset grows on average at the riskless rate r, so the price of an "
        + "option is its expected payoff under Q, discounted at r. The expected return μ of the real-world measure P "
        + "never enters: the hedge removes the risk that μ would pay for.";

    /// <summary>The Theory paragraph on μ (LAB10-2).</summary>
    public virtual string TheoryMu =>
        "Change μ on the Price tab: nothing moves. Under P with μ ≠ r, the Monte Carlo average converges to a different "
        + "number, the discounted expected payoff under P. It is not a price: an option sold at it could be hedged for a "
        + "riskless profit.";

    /// <summary>The Theory block's paragraphs after the lead and the formulas.</summary>
    public virtual IReadOnlyList<string> Theory => [TheoryMu];

    /// <summary>
    /// The Hedging tab's Theory paragraph (LAB10-6): a discrete hedge leaves a residual error whose
    /// spread falls roughly like one over the square root of the rebalances, and only continuous
    /// trading removes it; costs and a wrong hedge volatility move its mean.
    /// </summary>
    public virtual string TheoryHedging =>
        "Black and Scholes priced the option by building it from shares and cash, rebalanced continuously. Real hedges "
        + "trade at discrete dates, so a residual error remains; its spread falls roughly like one over the square root "
        + "of the number of rebalances, and only continuous trading removes it. With transaction costs every trade pays, "
        + "so the mean error sinks below zero, and further the more often the hedge trades. Pricing and hedging with a "
        + "volatility σₕ other than the true σ moves the mean error away from zero: above it when σₕ is too high, below "
        + "it when too low.";

    /// <summary>The Hedging tab's Theory paragraphs, before its formulas (<see cref="Formulas.Lab10HedgeTheory"/>).</summary>
    public virtual IReadOnlyList<string> HedgingTheory => [TheoryHedging];

    /// <summary>The line under the Hedging formulas: what vega and n are in the reference.</summary>
    public virtual string HedgeReferenceNote => "With vega at the true σ and n the number of rebalances.";

    // Caveats (question 9).

    /// <summary>The Caveats block, one paragraph each.</summary>
    public virtual IReadOnlyList<string> Caveats { get; } =
    [
        "European options on one stock with no dividends; constant r and σ.",
        "The Monte Carlo band is where 95 % of averages of n paths fall; the trace leaves it about one time in twenty.",
        "Greeks: vega per percentage point of σ, theta per year (and per calendar day).",
    ];

    /// <summary>The Hedging tab's Caveats block, one paragraph each.</summary>
    public virtual IReadOnlyList<string> HedgingCaveats { get; } =
    [
        "The model value uses σₕ: the hedger marks the option to its own model.",
        "The error before maturity is the hedge's value minus the model value; at maturity it is against the payoff.",
        "The reference is Kamal and Derman's approximation for an option near the money, hedged at the true volatility "
            + "with no costs; elsewhere it is rougher.",
        "Costs are paid on every trade, the first purchase of Δ₀ shares included; the shares held at maturity are not "
            + "sold, so no cost is paid then.",
        "Only path 1 is drawn; the histogram and readouts count all M paths.",
    ];

    // Presets (DEC-273; ids and values Q-033).

    /// <summary>A preset's label, by its Q-033 id.</summary>
    public virtual string PresetLabel(string id) => id switch
    {
        "at-the-money" => "At the money (S₀ = K = 100)",
        "in-the-money" => "In the money (S₀ = 120)",
        "out-of-the-money" => "Out of the money (S₀ = 80)",
        "high-volatility" => "High volatility (σ = 60 %)",
        _ => throw Unknown(nameof(id), id),
    };

    // Try this (DEC-274), in Q-033's order: the Price and Monte Carlo items (spec Q-035), then the
    // Hedging items (spec Q-036).

    /// <summary>The title of a Try-this experiment, by its Q-033 id.</summary>
    public virtual string TryThisTitle(string id) => id switch
    {
        "try-mu-moves-nothing" => "Expected return does not matter",
        "try-near-expiry" => "Close to maturity",
        "try-parity" => "Calls and puts are tied",
        "try-monte-carlo-converges" => "Averages find the price",
        "try-wrong-measure" => "The wrong measure",
        "try-deep-out-of-the-money" => "Rare payoffs, noisy estimate",
        "try-hedge-weekly" => "A weekly hedge",
        "try-hedge-daily" => "Trade more, miss less",
        "try-wrong-hedge-volatility" => "Hedging with the wrong volatility",
        "try-costs" => "Costs push the other way",
        _ => throw Unknown(nameof(id), id),
    };

    /// <summary>What to watch for in a Try-this experiment, by its Q-033 id.</summary>
    public virtual string TryThisText(string id) => id switch
    {
        "try-mu-moves-nothing" =>
            "μ is set to 25 %. Drag it anywhere from −20 % to 30 %: the price, the Greeks and the curve do not move. "
            + "The option's price does not depend on the stock's expected return.",
        "try-near-expiry" =>
            "T = 0.05, about 18 days. The curve hugs the payoff except near the strike, where Gamma Γ is several times "
            + "larger than at T = 1. Drag T back up to 1 and watch the curve lift off the payoff.",
        "try-parity" =>
            "The same contract as a put. The parity readout compares C − P with S₀ − Ke⁻ʳᵀ: the difference stays at "
            + "rounding level whatever you drag.",
        "try-monte-carlo-converges" =>
            "20" + Nbsp + "000 paths under Q. The running average wanders at first, then settles inside the band around "
            + "the Black–Scholes price; the standard error falls like 1/√n.",
        "try-wrong-measure" =>
            "The same paths under P with μ = 20 %. The average still converges, but to the discounted expected payoff "
            + "under P, far above the Black–Scholes price. That number is not a price: an option sold at it could be "
            + "hedged for a riskless profit.",
        "try-deep-out-of-the-money" =>
            "A call struck at 160 with S₀ = 100. Only about one path in a hundred ends in the money, so the estimate "
            + "rests on a few hundred paths and its standard error is large next to the price.",
        "try-hedge-weekly" =>
            "100 sellers of the same option each hedge it weekly along their own price path under P. The errors centre "
            + "near 0, with a spread close to the approximate rule and small next to the premium.",
        "try-hedge-daily" =>
            "The same paths hedged daily: about five times as many trades, and the spread of the error falls by more "
            + "than half. Only continuous trading would remove it.",
        "try-wrong-hedge-volatility" =>
            "The hedger prices and hedges with σₕ = 30 % while the stock moves with σ = 20 %. The mean error moves away "
            + "from 0, here above it, because the option turned out cheaper than the hedger assumed. Set σₕ below σ to "
            + "see the opposite.",
        "try-costs" =>
            "Daily hedging with a cost of 0.5 % on every trade. The mean error sinks well below 0, because every trade "
            + "pays, and the spread widens too. Try weekly or monthly: fewer trades cost less, but each one misses more.",
        _ => throw Unknown(nameof(id), id),
    };

    // The panel (DEC-303; the copy's *Drafted at the start gate* for the rejected-key labels).

    /// <summary>The Monte Carlo tab section's heading under Q.</summary>
    public virtual string MonteCarloUnderQHeading => "Monte Carlo under Q";

    /// <summary>The Monte Carlo tab section's heading under P.</summary>
    public virtual string MonteCarloUnderPHeading => "Monte Carlo under P";

    /// <summary>The Hedging tab section's heading, under P whatever the measure (DEC-271).</summary>
    public virtual string HedgingHeading => "Delta hedging under P";

    /// <summary>The label of the hedge volatility's checkbox: checked is <c>hvol=same</c>.</summary>
    public virtual string SameAsSigma => "Same as σ";

    /// <summary>The rebalancing segment's label of <paramref name="rebalancing"/>: "Daily", "Weekly", "Monthly" or "Quarterly".</summary>
    public virtual string RebalancingLabel(Lab10Rebalancing rebalancing) => rebalancing switch
    {
        Lab10Rebalancing.Daily => "Daily",
        Lab10Rebalancing.Weekly => "Weekly",
        Lab10Rebalancing.Monthly => "Monthly",
        Lab10Rebalancing.Quarterly => "Quarterly",
        _ => throw Unknown(nameof(rebalancing), rebalancing),
    };

    /// <summary>The line under μ on the Price tab (LAB10-2).</summary>
    public virtual string MuMovesNothingOnPrice => "Moves nothing on this tab.";

    /// <summary>The line under μ on the Monte Carlo tab under Q (LAB10-2).</summary>
    public virtual string MuMovesNothingUnderQ => "Moves nothing under Q.";

    /// <summary>The option segment's label of <paramref name="type"/>: "Call" or "Put".</summary>
    public virtual string OptionLabel(OptionType type) => type switch
    {
        OptionType.Call => "Call",
        OptionType.Put => "Put",
        _ => throw Unknown(nameof(type), type),
    };

    /// <summary>The measure segment's label of <paramref name="measure"/>.</summary>
    public virtual string MeasureLabel(Lab10Measure measure) => measure switch
    {
        Lab10Measure.Q => "Q (risk-neutral)",
        Lab10Measure.P => "P (real world)",
        _ => throw Unknown(nameof(measure), measure),
    };

    /// <summary>
    /// A parameter's panel label, by its Q-033 id, with its unit where it has one; also the label a
    /// rejected link key names. The hedging parameters' labels are Q-036's panel's, which reuses
    /// these entries.
    /// </summary>
    public virtual string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab10.TabId => "Tab",
        Lab10.TypeId => "Option",
        Lab10.SpotId => "Spot S₀",
        Lab10.StrikeId => "Strike K",
        Lab10.MaturityId => "Maturity T (years)",
        Lab10.RateId => "Rate r (%)",
        Lab10.VolatilityId => "Volatility σ (%)",
        Lab10.DriftId => "Expected return μ (%)",
        Lab10.PathsId => "Paths N",
        Lab10.MeasureId => "Measure",
        Lab10.HedgePathsId => "Paths M",
        Lab10.RebalancingId => "Rebalancing",
        Lab10.HedgeVolatilityChoiceId => "Hedge volatility",
        Lab10.HedgeVolatilityId => "Hedge volatility σₕ (%)",
        Lab10.CostId => "Transaction cost κ (%)",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// <see cref="ParameterLabel"/> split before its symbol - "Rate r (%)" is ("Rate", "r (%)") - so
    /// the markup can keep the symbol's and the unit's case under a label whose case a token changes
    /// (spec Q-008). A choice has no symbol.
    /// </summary>
    public (string Name, string? Symbol) ParameterLabelParts(string parameterId)
    {
        var label = ParameterLabel(parameterId);
        if (Lab10.Definition.Parameter(parameterId).Kind == ParameterKind.Choice)
        {
            return (label, null);
        }

        var at = label.IndexOf(" " + ParameterSymbol(parameterId), StringComparison.Ordinal);
        return (label[..at], label[(at + 1)..]);
    }

    /// <summary>A numeric parameter's symbol, by its Q-033 id, as an input message names it.</summary>
    public virtual string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab10.SpotId => "S₀",
        Lab10.StrikeId => "K",
        Lab10.MaturityId => "T",
        Lab10.RateId => "r",
        Lab10.VolatilityId => "σ",
        Lab10.DriftId => "μ",
        Lab10.PathsId => "N",
        Lab10.HedgePathsId => "M",
        Lab10.HedgeVolatilityId => "σₕ",
        Lab10.CostId => "κ",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// The label of a rejected link key (ENG-42), as LAB09's: <c>s</c> "Seed", <c>t</c> "Progress",
    /// <c>v</c> "Engine version"; a parameter key names the panel label of <paramref name="parameterId"/>.
    /// </summary>
    public string RejectedKeyLabel(string key, string? parameterId) => key switch
    {
        _ when parameterId is not null => ParameterLabel(parameterId),
        _ => throw Unknown(nameof(key), key),
    };

    // The work warning (ENG-63, DEC-49), under Paths N.

    /// <summary>The work-warning line for <paramref name="paths"/> N: "N = 200 000 paths".</summary>
    public virtual string WorkWarning(long paths)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(paths);
        return $"N = {NumberFormat.Prose.WorkTotal(paths)} paths";
    }

    /// <summary>
    /// The work-warning line under Paths M for <paramref name="paths"/> M of <paramref name="steps"/>
    /// n steps, LAB08's format: "M × n = 25 200 path-steps".
    /// </summary>
    public virtual string HedgeWorkWarning(long paths, long steps)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(paths);
        ArgumentOutOfRangeException.ThrowIfNegative(steps);
        return $"M × n = {NumberFormat.Prose.WorkTotal(paths * steps)} path-steps";
    }

    /// <summary>The playback bar's progress on Monte Carlo: "12 345 / 20 000 paths", as LAB09's months.</summary>
    public virtual string PathsProgress(long k, long n) => $"{NumberFormat.Progress(k, n)} paths";

    // Undefined readouts (DEC-276; the copy's *Readouts*).

    /// <summary>The Greeks' reason at T = 0 or σ = 0.</summary>
    public virtual string NeedsTimeAndVolatility => "Needs T > 0 and σ > 0.";

    /// <summary>The estimate's reason at 0 paths.</summary>
    public virtual string NeedsOnePath => "Needs at least 1 path.";

    /// <summary>The standard error's and the error in standard errors' reason below 2 paths.</summary>
    public virtual string NeedsTwoPaths => "Needs at least 2 paths.";

    /// <summary>
    /// The Hedging tab's text when it is disabled (σ√T = 0 or σₕ√Δt = 0): in the charts' area in
    /// place of the charts, the summary and the live region, with no lead.
    /// </summary>
    public virtual string HedgingDisabled => "Hedging needs a maturity T > 0 and a volatility σ > 0.";

    /// <summary>The Hedging readouts' reason when the tab is disabled.</summary>
    public virtual string HedgingDisabledReason => NeedsTimeAndVolatility;

    /// <summary>The error in standard errors' reason when every discounted payoff is the same.</summary>
    public virtual string PayoffsNoSpread => "The discounted payoffs have no spread: every path pays the same.";

    /// <summary>
    /// Why a LAB10 value has no value: <c>NoTimeOrVolatility</c> "Needs T &gt; 0 and σ &gt; 0.",
    /// <c>NeedsAtLeastObservations(1)</c> "Needs at least 1 path.",
    /// <c>NeedsAtLeastObservations(2)</c> "Needs at least 2 paths." and <c>NoSpread</c>
    /// <see cref="PayoffsNoSpread"/>. The copy names no other reason.
    /// </summary>
    public virtual string ForUndefined(UndefinedReason reason) => reason switch
    {
        NoTimeOrVolatility => NeedsTimeAndVolatility,
        NeedsAtLeastObservations { Count: 1 } => NeedsOnePath,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoPaths,
        NoSpread => PayoffsNoSpread,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    // Readouts: names and tooltips (the copy's *Readouts*). The Price readouts carry the Q badge,
    // the Monte Carlo ones the badge of the measure.

    /// <summary>Readout "Price".</summary>
    public virtual string Price => "Price";

    /// <summary>Tooltip of "Price".</summary>
    public virtual string PriceTooltip => "Black–Scholes value at S₀.";

    /// <summary>Readout "Delta Δ".</summary>
    public virtual string Delta => "Delta Δ";

    /// <summary>Readout "Gamma Γ".</summary>
    public virtual string Gamma => "Gamma Γ";

    /// <summary>Readout "Vega (per 1 % of σ)".</summary>
    public virtual string Vega => "Vega (per 1 % of σ)";

    /// <summary>Readout "Theta Θ (per year)".</summary>
    public virtual string Theta => "Theta Θ (per year)";

    /// <summary>The theta's second line: "{θ/365} per calendar day", the value formatted by the caller.</summary>
    public virtual string ThetaPerCalendarDay(string thetaPerDay) => $"{thetaPerDay} per calendar day";

    /// <summary>Readout "Put–call parity".</summary>
    public virtual string Parity => "Put–call parity";

    /// <summary>The parity's left side, "C − P".</summary>
    public const string ParityLeft = "C − P";

    /// <summary>The parity's right side, "S₀ − Ke⁻ʳᵀ".</summary>
    public const string ParityRight = "S₀ − Ke⁻ʳᵀ";

    /// <summary>The parity's second line: "difference {d}", the value formatted by the caller.</summary>
    public virtual string ParityDifference(string difference) => $"difference {difference}";

    /// <summary>Readout "Paths", shown as n / N.</summary>
    public virtual string Paths => "Paths";

    /// <summary>Readout "Estimate".</summary>
    public virtual string Estimate => "Estimate";

    /// <summary>What follows the estimate: "± SE".</summary>
    public virtual string PlusMinusStandardError => "± SE";

    /// <summary>The estimate's target under P: "Expected under P"; also the P line's label on the convergence chart.</summary>
    public virtual string ExpectedUnderP => "Expected under P";

    /// <summary>Readout "Standard error".</summary>
    public virtual string StandardError => "Standard error";

    /// <summary>The standard error's theory: "Theory SE".</summary>
    public virtual string TheoryStandardError => "Theory SE";

    /// <summary>Readout "Error".</summary>
    public virtual string Error => "Error";

    /// <summary>What "Error" is: "|estimate − price|".</summary>
    public virtual string ErrorDefinition => "|estimate − price|";

    /// <summary>The error's second line: "{z} standard errors", the value formatted by the caller.</summary>
    public virtual string StandardErrors(string z) => $"{z} standard errors";

    // Hedging readouts (the Q-036 copy's *Readouts*): P badge unless noted.

    /// <summary>Readout "Time", shown as t / T with "step k of n".</summary>
    public virtual string Time => "Time";

    /// <summary>
    /// The preview tag at 768 px and up, a template the stage module fills ({0} the prefix, {1} the
    /// steps shown): "Preview: first {0} of {1} steps" (spec Q-060, R2).
    /// </summary>
    public virtual string PreviewTagWide => "Preview: first {0} of {1} steps";

    /// <summary>The playback bar's progress with its unit: "120 / 252 steps", "1 / 1 step".</summary>
    public virtual string StepsProgress(long k, long total) =>
        NumberFormat.Progress(k, total) + (total == 1 ? " step" : " steps");

    /// <summary>The Time readout: "0.500 / 1.000 years".</summary>
    public virtual string TimeProgress(double t, double maturity) => $"{Years(t)} / {Years(maturity)} years";

    // A time in years, three decimals: "0.500", as LAB08's Years (one format for t and T).
    private static string Years(double years) => years.ToString("0.000", CultureInfo.InvariantCulture);

    /// <summary>The Time readout's second line: "step 126 of 252".</summary>
    public virtual string StepOfSteps(long k, long steps) =>
        $"step {NumberFormat.Integer(k)} of {NumberFormat.Integer(steps)}";

    /// <summary>Readout "Rebalances", shown as so far / total.</summary>
    public virtual string Rebalances => "Rebalances";

    /// <summary>Readout "Premium V₀", under Q.</summary>
    public virtual string Premium => "Premium V₀";

    /// <summary>Tooltip of "Premium V₀".</summary>
    public virtual string PremiumTooltip => "The model price at σₕ received for the option.";

    /// <summary>Readout "Mean hedge error", shown ± SE against 0.</summary>
    public virtual string MeanHedgeError => "Mean hedge error";

    /// <summary>What the mean hedge error is compared with: "0".</summary>
    public const string MeanHedgeErrorTarget = "0";

    /// <summary>The note under the mean hedge error (LAB10-6 holds with discrete trading; C6).</summary>
    public virtual string MeanHedgeErrorNote => "Close to 0 when σₕ = σ and there are no costs.";

    /// <summary>Readout "Spread of hedge error".</summary>
    public virtual string HedgeErrorSpread => "Spread of hedge error";

    /// <summary>What the spread is compared with (approximate): "≈ reference at maturity".</summary>
    public virtual string HedgeErrorSpreadTarget => "≈ reference at maturity";

    // Axes and chart headings (question 9). The y titles each have a ChartTitleWidths entry.

    /// <summary>The Price chart's heading.</summary>
    public virtual string PriceHeading => "Option value";

    /// <summary>The Price chart's x-axis label.</summary>
    public virtual string PriceAxisX => "Spot S";

    /// <summary>The Price chart's y-axis label.</summary>
    public virtual string PriceAxisY => "Option value";

    /// <summary>The strike line's label on the Price chart and the distribution of S_T.</summary>
    public const string StrikeLabel = "K";

    /// <summary>The Price chart's tick label at the discounted strike.</summary>
    public const string DiscountedStrikeLabel = "Ke⁻ʳᵀ";

    /// <summary>The convergence chart's heading.</summary>
    public virtual string ConvergenceHeading => "Monte Carlo estimate";

    /// <summary>The convergence chart's x-axis label (a log axis).</summary>
    public virtual string ConvergenceAxisX => "Paths n";

    /// <summary>The convergence chart's y-axis label: the Price chart's.</summary>
    public virtual string ConvergenceAxisY => PriceAxisY;

    /// <summary>The convergence chart's price line label.</summary>
    public virtual string PriceLineLabel => "Black–Scholes price";

    /// <summary>The distribution chart's heading.</summary>
    public virtual string DistributionHeading => "Distribution of S_T";

    /// <summary>The distribution chart's x-axis label.</summary>
    public virtual string DistributionAxisX => "Price at maturity S_T";

    /// <summary>The distribution chart's y-axis label.</summary>
    public virtual string DistributionAxisY => "Density";

    /// <summary>The below counter template: "◂ {0} below".</summary>
    public virtual string BelowTemplate => "◂ {0} below";

    /// <summary>The below counter: "◂ 3 below".</summary>
    public virtual string Below(long below) => Fill(BelowTemplate, below);

    /// <summary>The above counter template: "above {0} ▸".</summary>
    public virtual string AboveTemplate => "above {0} ▸";

    /// <summary>The above counter: "above 3 ▸".</summary>
    public virtual string Above(long above) => Fill(AboveTemplate, above);

    // The Hedging charts' headings and axes (the Q-036 copy's *Hedging names, headings and axes*).
    // The y titles each have a ChartTitleWidths entry.

    /// <summary>The price row's heading.</summary>
    public virtual string HedgePriceHeading => "Price S";

    /// <summary>The time axis the three rows share.</summary>
    public virtual string HedgeTimeAxisX => "Time t (years)";

    /// <summary>The price row's y-axis label.</summary>
    public virtual string HedgePriceAxisY => "Price S";

    /// <summary>The value row's heading.</summary>
    public virtual string HedgeValueHeading => "Hedge and model value";

    /// <summary>The value row's y-axis label.</summary>
    public virtual string HedgeValueAxisY => "Value";

    /// <summary>The label of the gap at T on the value row: path 1's hedge error.</summary>
    public const string HedgeErrorGapLabel = "e";

    /// <summary>The delta row's heading.</summary>
    public virtual string HedgeDeltaHeading => "Delta Δ";

    /// <summary>The delta row's y-axis label.</summary>
    public virtual string HedgeDeltaAxisY => "Delta Δ";

    /// <summary>The hedge error histogram's heading.</summary>
    public virtual string HedgeErrorHeading => "Hedge error";

    /// <summary>The hedge error histogram's x-axis label.</summary>
    public virtual string HedgeErrorAxisX => "Hedge error e";

    /// <summary>The hedge error histogram's y-axis label (DEC-73).</summary>
    public virtual string HedgeErrorAxisY => "Density";

    /// <summary>The spread chart's heading.</summary>
    public virtual string SpreadHeading => "Spread against rebalances";

    /// <summary>The spread chart's x-axis label (a log axis).</summary>
    public virtual string SpreadAxisX => "Rebalances";

    /// <summary>The spread chart's y-axis label (a log axis).</summary>
    public virtual string SpreadAxisY => "Spread of e";

    /// <summary>The reference line's label on the spread chart.</summary>
    public virtual string SpreadReferenceLabel => "≈ Kamal–Derman";

    // The Hedging charts' captions (the Q-036 copy's *Charts*).

    /// <summary>The hedge error histogram's caption at maturity, k = n.</summary>
    public virtual string HedgeErrorCaptionAtMaturity => "At maturity: the hedge's value minus the payoff.";

    /// <summary>
    /// The hedge error histogram's caption before maturity, k &lt; n, as a template whose {0} is the
    /// time t in years (<see cref="TimeProgress"/>); the canvas carries it for the module to fill.
    /// </summary>
    public virtual string HedgeErrorCaptionBeforeTemplate => "At t = {0} years: the hedge's value minus the option's model value.";

    /// <summary>
    /// The hedge error histogram's caption (DEC-287): before maturity, at <paramref name="t"/>
    /// years, against the model value; at maturity, <see cref="HedgeErrorCaptionAtMaturity"/>.
    /// </summary>
    public virtual string HedgeErrorCaption(bool atMaturity, double t) =>
        atMaturity
            ? HedgeErrorCaptionAtMaturity
            : string.Format(CultureInfo.InvariantCulture, HedgeErrorCaptionBeforeTemplate, Years(t));

    /// <summary>The spread caption's first sentence at k = 0.</summary>
    public virtual string SpreadCaptionStart => "At t = 0 every path has the same error, so there is no spread yet.";

    /// <summary>The spread caption's first sentence at k = n.</summary>
    public virtual string SpreadCaptionAtMaturity => "At maturity: the spread of the hedge error against the number of rebalances.";

    /// <summary>
    /// The spread caption's first sentence for 0 &lt; k &lt; n, as a template whose {0} is the time t
    /// in years (<see cref="TimeProgress"/>); the canvas carries it for the module to fill.
    /// </summary>
    public virtual string SpreadCaptionSoFarTemplate => "At t = {0} years: the spread so far, against the rebalances so far.";

    /// <summary>The spread caption's sentence after the first, in every state.</summary>
    public virtual string SpreadCaptionReference =>
        "Dashed: Kamal and Derman's approximate rule for the spread at maturity, near the money.";

    /// <summary>
    /// The spread chart's caption at step <paramref name="k"/> of <paramref name="steps"/> with
    /// <paramref name="paths"/> M, at <paramref name="t"/> years: <see cref="NeedsTwoPaths"/> at
    /// M = 1, where the spread is undefined at every step; else <see cref="SpreadCaptionStart"/> at
    /// k = 0, the spread so far for 0 &lt; k &lt; n and <see cref="SpreadCaptionAtMaturity"/> at
    /// k = n; every state followed by <see cref="SpreadCaptionReference"/>.
    /// </summary>
    public virtual string SpreadCaption(int k, int steps, int paths, double t)
    {
        var first = paths < 2 ? NeedsTwoPaths
            : k <= 0 ? SpreadCaptionStart
            : k >= steps ? SpreadCaptionAtMaturity
            : string.Format(CultureInfo.InvariantCulture, SpreadCaptionSoFarTemplate, Years(t));
        return first + " " + SpreadCaptionReference;
    }

    // The charts' and readouts' text alternatives (the copy's post-wave-1 block; DEC-315): every
    // measure-dependent name, summary and readout caption begins with the measure's lead
    // (Lead, as LabMeasureBadge.Lead); the legend has none.

    /// <summary>The Price chart's accessible name, also the canvas's on Price: always under Q.</summary>
    public virtual string PriceChartLabel =>
        "Under Q (risk-neutral): Black–Scholes value of the option against the spot price, with its payoff at expiry and the strike K";

    /// <summary>The canvas's accessible name on Price: the Price chart's.</summary>
    public virtual string PriceCanvasLabel => PriceChartLabel;

    /// <summary>The Price readouts table's caption: always under Q.</summary>
    public virtual string PriceReadoutCaption => "Under Q (risk-neutral): Black–Scholes price, Greeks and put–call parity";

    /// <summary>
    /// The convergence chart's accessible name under <paramref name="measure"/>; under P it also
    /// names the expected discounted payoff under P.
    /// </summary>
    public virtual string ConvergenceChartLabel(Lab10Measure measure) =>
        Lead(measure) + "Monte Carlo estimate of the option's value after each number of paths, on a log scale, with the "
        + "band ± 1.96 standard errors and the Black–Scholes price"
        + (measure == Lab10Measure.P ? ", and the expected discounted payoff under P" : string.Empty);

    /// <summary>The distribution of S_T's accessible name under <paramref name="measure"/>.</summary>
    public virtual string DistributionChartLabel(Lab10Measure measure) =>
        Lead(measure) + "distribution of the price at maturity S_T over the paths so far, against the lognormal density, "
        + "with the strike K";

    /// <summary>The canvas's accessible name on Monte Carlo under <paramref name="measure"/>: it draws both charts.</summary>
    public virtual string MonteCarloCanvasLabel(Lab10Measure measure) =>
        Lead(measure) + "Monte Carlo estimate and the distribution of S_T";

    /// <summary>The Monte Carlo readouts table's caption under <paramref name="measure"/>.</summary>
    public virtual string MonteCarloReadoutCaption(Lab10Measure measure) =>
        Lead(measure) + "Monte Carlo paths, estimate, standard error and error";

    /// <summary>
    /// The Price chart's summary sentence (<c>#lab10-summary</c>, A11Y-04) for
    /// <paramref name="parameters"/> and its <paramref name="pricing"/>: under Q, the option, its
    /// inputs (r and σ in percent) and the spot range, then the price at S₀ and Ke⁻ʳᵀ; at T = 0 it
    /// ends with <see cref="ExpiredCaption"/> (also at σ = 0), at σ = 0 and T &gt; 0 with
    /// <see cref="NoDiffusionCaption"/>.
    /// </summary>
    public virtual string PriceSummary(Lab10Parameters parameters, Lab10Pricing pricing)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(pricing);
        var strike = parameters.Strike;
        var discountedStrike = strike * Math.Exp(-parameters.Rate * parameters.Maturity);
        var caption = PriceCaption(parameters.Maturity == 0, parameters.Volatility == 0);
        return UnderQLead
            + $"the value of a {TypeWord(parameters.Type)} with strike K = {Plain(strike)}, maturity T = "
            + $"{Plain(parameters.Maturity)} years, r = {Plain(Percent(Lab10.RateId, parameters.Rate))} % and σ = "
            + $"{Plain(Percent(Lab10.VolatilityId, parameters.Volatility))} %, for spot prices from {Plain(0.25 * strike)} to "
            + $"{Plain(2 * strike)}, against its payoff at expiry. At S₀ = {Plain(parameters.Spot)} the price is "
            + $"{NumberFormat.Prose.Real(pricing.Price)}; Ke⁻ʳᵀ = {NumberFormat.Prose.Real(discountedStrike)}."
            + (caption is null ? string.Empty : " " + caption);
    }

    /// <summary>
    /// The Monte Carlo charts' summary sentence (<c>#lab10-summary</c>, A11Y-04) of
    /// <paramref name="snapshot"/> for <paramref name="parameters"/>, at its prefix k: with paths,
    /// the estimate, its standard error, the price (and the expected payoff under P) and the paths
    /// in the money; with none, what is drawn. At σ√T = 0 it names no density and ends with
    /// <see cref="TerminalNoDiffusionCaption"/>; under P it ends with <see cref="UnderPCaption"/>.
    /// </summary>
    public virtual string MonteCarloSummary(Lab10Parameters parameters, Lab10MonteCarloSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        var measure = parameters.Measure;
        var theory = snapshot.Theory;
        var diffusion = HasDiffusion(parameters);
        var underP = measure == Lab10Measure.P;
        var k = snapshot.Prefix;
        var expected = underP
            ? $", and the expected discounted payoff under P {NumberFormat.Prose.Real(theory.Expected)}"
            : string.Empty;
        string text;
        if (k < 1)
        {
            text = $"no paths yet of {NumberFormat.Prose.Integer(parameters.Paths)}, for a {TypeWord(parameters.Type)} with "
                + $"strike K = {Plain(parameters.Strike)}. Drawn: the band and the Black–Scholes price "
                + $"{NumberFormat.Prose.Real(theory.Price)}{expected}.";
        }
        else
        {
            text = $"{NumberFormat.Prose.Progress(k, parameters.Paths)} paths of a {TypeWord(parameters.Type)} with strike K = "
                + $"{Plain(parameters.Strike)}: the estimate is {NumberFormat.Estimate(snapshot.Estimate)} with standard error "
                + $"{NumberFormat.Estimate(snapshot.StandardError)}, against the Black–Scholes price "
                + $"{NumberFormat.Prose.Real(theory.Price)}{expected}. {NumberFormat.Prose.Integer(snapshot.InTheMoney)} of "
                + $"{NumberFormat.Prose.Integer(k)} paths end in the money. The estimate's convergence on a log scale inside the "
                + "band ± 1.96 standard errors, and below, the distribution of S_T"
                + (diffusion ? " against the lognormal density." : ".");
        }

        return Lead(measure) + text + Endings(diffusion, underP);
    }

    /// <summary>
    /// The Monte Carlo charts' summary sentence in the DEC-54 state (above the work-warning level,
    /// before the first complete live frame): no path is drawn yet, so it names the paths computed
    /// in the browser and what is drawn meanwhile, with the same σ√T = 0 and P endings as
    /// <see cref="MonteCarloSummary"/>.
    /// </summary>
    public virtual string MonteCarloAboveLevelSummary(Lab10Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var diffusion = HasDiffusion(parameters);
        var underP = parameters.Measure == Lab10Measure.P;
        return Lead(parameters.Measure)
            + $"too many paths to compute in advance: {NumberFormat.Prose.Integer(parameters.Paths)} paths are computed in "
            + "your browser. Shown meanwhile: the band, the Black–Scholes price"
            + (underP ? ", the expected discounted payoff under P" : string.Empty)
            + (diffusion ? " and the lognormal density." : ".")
            + Endings(diffusion, underP);
    }

    /// <summary>
    /// The Price readouts' polite announcement (A11Y-06), from final values only, with the lead
    /// <see cref="LabText.UnderQ"/> when <paramref name="lead"/> (the measure changed since the
    /// previous announcement): "Price {p}. Delta {Δ}, Gamma {Γ}, Vega {v} per 1 % of σ, Theta {θ}
    /// per year. Put–call parity: C − P {cp}, S₀ − Ke⁻ʳᵀ {ref}, difference {d}." Vega is per
    /// percentage point of σ; an undefined Greek reads "—".
    /// </summary>
    public virtual string PriceAnnouncement(Lab10Pricing pricing, bool lead)
    {
        ArgumentNullException.ThrowIfNull(pricing);
        var vega = pricing.Vega.IsDefined ? LabEngine.Estimate.Of(pricing.Vega.Value / Lab10Controls.PercentScale) : pricing.Vega;
        return (lead ? UnderQLead : string.Empty)
            + $"Price {NumberFormat.RealSpoken(pricing.Price, Powers)}. Delta {NumberFormat.EstimateSpoken(pricing.Delta, Powers)}, Gamma "
            + $"{NumberFormat.EstimateSpoken(pricing.Gamma, Powers)}, Vega {NumberFormat.EstimateSpoken(vega, Powers)} per 1 % of σ, Theta "
            + $"{NumberFormat.EstimateSpoken(pricing.Theta, Powers)} per year. Put–call parity: C − P "
            + $"{NumberFormat.RealSpoken(pricing.ParityLeft, Powers)}, S₀ − Ke⁻ʳᵀ {NumberFormat.RealSpoken(pricing.ParityRight, Powers)}, "
            + $"difference {NumberFormat.RealSpoken(pricing.ParityDifference, Powers)}.";
    }

    /// <summary>
    /// The Monte Carlo readouts' polite announcement (A11Y-06) of <paramref name="snapshot"/> under
    /// <paramref name="measure"/> out of <paramref name="paths"/> N, from final values only, with
    /// the measure's lead when <paramref name="lead"/>: "{k} / {N} paths. Estimate {e}, price
    /// {p}(, expected under P {x}). Standard error {se}, theory {tse}. Error {err}, {z} standard
    /// errors."; ", {z} standard errors" is left out while z is undefined, and the theory standard
    /// error reads "—" at k = 0.
    /// </summary>
    public virtual string MonteCarloAnnouncement(Lab10MonteCarloSnapshot snapshot, Lab10Measure measure, int paths, bool lead)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var k = snapshot.Progress;
        var theorySe = k >= 1 ? NumberFormat.RealSpoken(theory.StandardErrorAt(k), Powers) : NumberFormat.Undefined;
        var expected = measure == Lab10Measure.P
            ? $", expected under P {NumberFormat.RealSpoken(theory.Expected, Powers)}"
            : string.Empty;
        var z = snapshot.ErrorInStandardErrors.IsDefined
            ? $", {NumberFormat.EstimateSpoken(snapshot.ErrorInStandardErrors, Powers)} standard errors"
            : string.Empty;
        return (lead ? Lead(measure) : string.Empty)
            + $"{NumberFormat.Prose.Progress(k, paths)} paths. Estimate {NumberFormat.EstimateSpoken(snapshot.Estimate, Powers)}, price "
            + $"{NumberFormat.RealSpoken(theory.Price, Powers)}{expected}. Standard error "
            + $"{NumberFormat.EstimateSpoken(snapshot.StandardError, Powers)}, theory {theorySe}. Error "
            + $"{NumberFormat.EstimateSpoken(snapshot.Error, Powers)}{z}.";
    }

    // The Hedging tab's text alternatives (the Q-036 copy's *Drafted at the start gate*): the tab is
    // under P whatever the measure, so every lead is "Under P (real world): "; the legend has none.

    /// <summary>The price row's accessible name.</summary>
    public virtual string HedgePriceChartLabel =>
        "Under P (real world): price of path 1 over time, with the strike K and the rebalancing dates";

    /// <summary>The value row's accessible name.</summary>
    public virtual string HedgeValueChartLabel =>
        "Under P (real world): value of path 1's hedge over time, against the option's model value under Q at σₕ";

    /// <summary>The delta row's accessible name.</summary>
    public virtual string HedgeDeltaChartLabel =>
        "Under P (real world): shares Δ held by path 1's hedge over time, changed on each rebalancing date";

    /// <summary>The hedge error histogram's accessible name.</summary>
    public virtual string HedgeErrorChartLabel =>
        "Under P (real world): distribution of the hedge error over all paths at the current time, with a line at 0";

    /// <summary>The spread chart's accessible name.</summary>
    public virtual string SpreadChartLabel =>
        "Under P (real world): spread of the hedge error against the number of rebalances for the four frequencies, on log "
        + "scales, with Kamal and Derman's approximate rule";

    /// <summary>The canvas's accessible name on Hedging.</summary>
    public virtual string HedgingCanvasLabel =>
        "Under P (real world): delta hedge of path 1 and the distribution and spread of the hedge error";

    /// <summary>The Hedging readouts table's caption.</summary>
    public virtual string HedgingReadoutCaption =>
        "Under P (real world): delta hedge: time, rebalances, premium under Q, mean and spread of the hedge error";

    /// <summary>
    /// The Hedging charts' summary sentence (<c>#lab10-summary</c>, A11Y-04) of
    /// <paramref name="snapshot"/> for <paramref name="parameters"/> at its prefix k, with path 1's
    /// <paramref name="price"/> S, hedge value <paramref name="portfolio"/> Π and
    /// <paramref name="modelValue"/> C at k (<see cref="ILab10Computation"/>): the setting, then at
    /// k = 0 the start of every hedge (Δ₀, B₀ = Π − Δ₀S₀ and e₀), else path 1 and the hedge error
    /// over all paths, against the payoff at k = n; at M = 1 the spread needs 2 paths. When the tab
    /// is disabled, <see cref="HedgingDisabled"/> with no lead.
    /// </summary>
    public virtual string HedgingSummary(
        Lab10Parameters parameters, Lab10HedgeSnapshot snapshot, double price, double portfolio, double modelValue)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.IsDisabled)
        {
            return HedgingDisabled;
        }

        var theory = snapshot.Theory;
        var one = parameters.HedgePaths == 1;
        var k = snapshot.Prefix;
        var setting = UnderPLead + HedgingSetting(parameters, theory);
        if (k < 1)
        {
            var delta = theory.InitialDelta;
            var cash = portfolio - (delta * parameters.Spot);
            return setting
                + $" No time has passed: {(one ? "the path is" : "every path is")} at S₀ = {Plain(parameters.Spot)}, each "
                + $"hedge holds Δ₀ = {NumberFormat.Prose.Real(delta)} shares and the cash B₀ = {NumberFormat.Prose.Real(cash)}, "
                + $"and every hedge error is {NumberFormat.Estimate(snapshot.MeanError)}"
                + (parameters.Cost > 0 ? ", the cost of the first purchase" : string.Empty)
                + ". Drawn: Kamal and Derman's approximate spread against the number of rebalances.";
        }

        var atMaturity = k >= theory.Steps;
        var when = atMaturity ? "At maturity" : $"At t = {Years(snapshot.Time)} years";
        var rebalances = NumberFormat.Prose.Progress(snapshot.RebalancesSoFar, theory.RebalancesOf(parameters.Rebalancing));
        var text = setting
            + $" {when}, after {rebalances} rebalances, path 1 has moved from S₀ = {Plain(parameters.Spot)} to "
            + $"{NumberFormat.Prose.Real(price)} and its hedge is worth {NumberFormat.Prose.Real(portfolio)} against the "
            + $"{(atMaturity ? "payoff" : "model value")} {NumberFormat.Prose.Real(modelValue)}.";
        if (one)
        {
            return text + $" Its hedge error is {NumberFormat.Estimate(snapshot.MeanError)}; the spread needs at least 2 "
                + "paths. Below, the distribution of the hedge error and Kamal and Derman's approximate spread against the "
                + "number of rebalances.";
        }

        return text
            + $" Over all paths the hedge error has mean {NumberFormat.Estimate(snapshot.MeanError)} with standard error "
            + $"{NumberFormat.Estimate(snapshot.ErrorStandardError)} and spread "
            + $"{NumberFormat.Estimate(snapshot.ErrorStandardDeviation)}, against Kamal and Derman's approximate spread at "
            + $"maturity {NumberFormat.Estimate(theory.ReferenceStandardDeviation(parameters.Rebalancing))}. Below, the "
            + "distribution of the hedge error and its spread against the number of rebalances for the four frequencies.";
    }

    /// <summary>
    /// The Hedging charts' summary sentence in the DEC-54 state (above the work-warning level,
    /// before the first complete live frame), at any step: the paths and steps computed in the
    /// browser and what is drawn meanwhile. When the tab is disabled, <see cref="HedgingDisabled"/>.
    /// </summary>
    public virtual string HedgingAboveLevelSummary(Lab10Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (Lab10HedgeTheory.For(parameters).IsDisabled)
        {
            return HedgingDisabled;
        }

        var one = parameters.HedgePaths == 1;
        var paths = one ? "1 path" : $"{NumberFormat.Prose.Integer(parameters.HedgePaths)} paths";
        var steps = NumberFormat.Prose.Integer(Lab10.HedgeSteps(parameters.Maturity));
        return UnderPLead
            + $"too many steps to compute in advance: {paths} of {steps} steps {(one ? "is" : "are")} computed in your "
            + "browser. Shown meanwhile: the strike, Kamal and Derman's approximate spread against the number of "
            + "rebalances and the empty distribution of the hedge error.";
    }

    /// <summary>
    /// The Hedging readouts' polite announcement (A11Y-06) of <paramref name="snapshot"/> for
    /// <paramref name="parameters"/>, from final values only, with <see cref="LabText.UnderP"/> when
    /// <paramref name="lead"/> (the previous announcement was under Q): "{t} / {T} years, {r} / {R}
    /// rebalances. Premium under Q {V0}. Mean hedge error {mean}, standard error {se}. Spread {sd},
    /// reference at maturity {ref}."; at M = 1 the standard error and the spread read "—". When the
    /// tab is disabled, <see cref="HedgingDisabled"/> with no lead.
    /// </summary>
    public virtual string HedgingAnnouncement(Lab10Parameters parameters, Lab10HedgeSnapshot snapshot, bool lead)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.IsDisabled)
        {
            return HedgingDisabled;
        }

        var theory = snapshot.Theory;
        var rebalances = NumberFormat.Prose.Progress(snapshot.RebalancesSoFar, theory.RebalancesOf(parameters.Rebalancing));
        return (lead ? UnderPLead : string.Empty)
            + $"{TimeProgress(snapshot.Time, parameters.Maturity)}, {rebalances} rebalances. Premium under Q "
            + $"{NumberFormat.RealSpoken(theory.InitialValue, Powers)}. Mean hedge error {NumberFormat.EstimateSpoken(snapshot.MeanError, Powers)}, "
            + $"standard error {NumberFormat.EstimateSpoken(snapshot.ErrorStandardError, Powers)}. Spread "
            + $"{NumberFormat.EstimateSpoken(snapshot.ErrorStandardDeviation, Powers)}, reference at maturity "
            + $"{NumberFormat.EstimateSpoken(theory.ReferenceStandardDeviation(parameters.Rebalancing), Powers)}.";
    }

    // The legend (no lead, DEC-315): one group per chart, in chart order.

    /// <summary>The legend group of the Price chart: its heading.</summary>
    public virtual string LegendPriceGroup => PriceHeading;

    /// <summary>The value curve.</summary>
    public virtual string LegendValueCurve => "Black–Scholes value (line)";

    /// <summary>The payoff at expiry.</summary>
    public virtual string LegendPayoff => "Payoff at expiry (dashed)";

    /// <summary>The strike line, on the Price chart and the distribution of S_T.</summary>
    public virtual string LegendStrike => "Strike K (vertical line)";

    /// <summary>The marker at (S₀, price).</summary>
    public virtual string LegendPriceMarker => "Price at S₀ (marker)";

    /// <summary>The tick at Ke⁻ʳᵀ.</summary>
    public virtual string LegendDiscountedStrike => "Ke⁻ʳᵀ, the strike discounted to today (tick)";

    /// <summary>The legend group of the convergence chart: its heading.</summary>
    public virtual string LegendConvergenceGroup => ConvergenceHeading;

    /// <summary>The running estimate.</summary>
    public virtual string LegendRunningEstimate => "Running estimate (line)";

    /// <summary>The band ± 1.96 standard errors.</summary>
    public virtual string LegendBand => "Band ± 1.96 standard errors (shaded)";

    /// <summary>The price line under Q.</summary>
    public virtual string LegendPriceLine => "Black–Scholes price (dashed)";

    /// <summary>The price line under P, which names its measure (DEC-315).</summary>
    public virtual string LegendPriceLineUnderP => "Black–Scholes price, under Q (dashed)";

    /// <summary>The price line's legend entry under <paramref name="measure"/>.</summary>
    public string LegendPriceLineOf(Lab10Measure measure) =>
        measure == Lab10Measure.P ? LegendPriceLineUnderP : LegendPriceLine;

    /// <summary>The expected discounted payoff's line, under P only.</summary>
    public virtual string LegendExpectedUnderP => "Expected under P (dashed)";

    /// <summary>The legend group of the distribution of S_T: its heading.</summary>
    public virtual string LegendDistributionGroup => DistributionHeading;

    /// <summary>The terminal price bars.</summary>
    public virtual string LegendTerminalBars => "Paths at each S_T (filled bars)";

    /// <summary>The lognormal density, not at σ√T = 0.</summary>
    public virtual string LegendDensity => "Lognormal density (dashed)";

    /// <summary>The in-the-money region, only when K is in the range.</summary>
    public virtual string LegendInTheMoney => "In the money (tinted)";

    // The Hedging legend (no lead): one group per chart heading, in chart order.

    /// <summary>The legend group of the price row: its heading.</summary>
    public virtual string LegendHedgePriceGroup => HedgePriceHeading;

    /// <summary>Path 1 on the price row.</summary>
    public virtual string LegendPathOne => "Path 1 (highlighted)";

    /// <summary>The strike line on the price row.</summary>
    public virtual string LegendHedgeStrike => "Strike K (horizontal line)";

    /// <summary>The rebalancing dates' ticks on the time axis.</summary>
    public virtual string LegendRebalancingDates => "Rebalancing dates (ticks)";

    /// <summary>The legend group of the value row: its heading.</summary>
    public virtual string LegendHedgeValueGroup => HedgeValueHeading;

    /// <summary>The hedge's value Π.</summary>
    public virtual string LegendHedgeValue => "Value of the hedge Π (line)";

    /// <summary>The model value at σₕ, which names its measure.</summary>
    public virtual string LegendModelValue => "Model value at σₕ, under Q (dashed)";

    /// <summary>The gap at T, path 1's hedge error.</summary>
    public virtual string LegendHedgeErrorGap => "Hedge error e at maturity (labelled gap)";

    /// <summary>The legend group of the delta row: its heading.</summary>
    public virtual string LegendHedgeDeltaGroup => HedgeDeltaHeading;

    /// <summary>The step line of the shares held.</summary>
    public virtual string LegendSharesHeld => "Shares held Δ (step line)";

    /// <summary>The legend group of the hedge error histogram: its heading.</summary>
    public virtual string LegendHedgeErrorGroup => HedgeErrorHeading;

    /// <summary>The hedge error bars.</summary>
    public virtual string LegendHedgeErrorBars => "Paths at each hedge error (filled bars)";

    /// <summary>The line at 0.</summary>
    public virtual string LegendZeroError => "Zero error (vertical line)";

    /// <summary>The legend group of the spread chart: its heading.</summary>
    public virtual string LegendSpreadGroup => SpreadHeading;

    /// <summary>The selected frequency's marker.</summary>
    public virtual string LegendSelectedFrequency => "Selected frequency (highlighted marker)";

    /// <summary>The other frequencies' markers.</summary>
    public virtual string LegendOtherFrequencies => "Other frequencies (markers)";

    /// <summary>The Kamal–Derman reference line.</summary>
    public virtual string LegendKamalDerman => "≈ Kamal–Derman, approximate rule (dashed)";

    // A group separator inside a constant of running text (DEC-183): no-break space.
    private const string Nbsp = " ";

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    // The measure's lead of a name, summary or caption (DEC-315), LAB10's own copy of LabText's
    // UnderP and UnderQ (spec Q-060, R2).
    private static string Lead(Lab10Measure measure) => measure == Lab10Measure.P ? UnderPLead : UnderQLead;

    // The summaries' closing sentences: no volatility, then under P.
    private string Endings(bool diffusion, bool underP) =>
        (diffusion ? string.Empty : " " + TerminalNoDiffusionCaption) + (underP ? " " + UnderPCaption : string.Empty);

    // The engine's diffusion predicate, sigma sqrt(T) > 0 as computed: false at σ√T = 0.
    private static bool HasDiffusion(Lab10Parameters parameters) =>
        parameters.Volatility * Math.Sqrt(parameters.Maturity) > 0.0;

    // The Hedging summary's first sentence, without its lead: the paths, the option and its premium,
    // the volatilities, the drift, the rate, the frequency and the cost when there is one.
    private static string HedgingSetting(Lab10Parameters parameters, Lab10HedgeTheory theory)
    {
        var paths = parameters.HedgePaths == 1 ? "1 path" : $"{NumberFormat.Prose.Integer(parameters.HedgePaths)} paths";
        var cost = parameters.Cost > 0
            ? $" at a cost of κ = {Plain(Percent(Lab10.CostId, parameters.Cost))} % per trade"
            : string.Empty;
        return $"{paths} over T = {Years(parameters.Maturity)} years: a {TypeWord(parameters.Type)} with strike K = "
            + $"{Plain(parameters.Strike)}, sold for the premium V₀ = {NumberFormat.Prose.Real(theory.InitialValue)} under Q, "
            + $"priced and hedged at σₕ = {Plain(Percent(Lab10.HedgeVolatilityId, parameters.HedgeVolatility))} % while the "
            + $"stock moves with σ = {Plain(Percent(Lab10.VolatilityId, parameters.Volatility))} % and μ = "
            + $"{Plain(Percent(Lab10.DriftId, parameters.Drift))} %, r = {Plain(Percent(Lab10.RateId, parameters.Rate))} %, "
            + $"rebalanced {FrequencyWord(parameters.Rebalancing)}{cost}.";
    }

    // "daily", "weekly", "monthly" or "quarterly" in running text.
    private static string FrequencyWord(Lab10Rebalancing rebalancing) => rebalancing switch
    {
        Lab10Rebalancing.Daily => "daily",
        Lab10Rebalancing.Weekly => "weekly",
        Lab10Rebalancing.Monthly => "monthly",
        Lab10Rebalancing.Quarterly => "quarterly",
        _ => throw Unknown(nameof(rebalancing), rebalancing),
    };

    // "call" or "put" in running text.
    private static string TypeWord(OptionType type) => type switch
    {
        OptionType.Call => "call",
        OptionType.Put => "put",
        _ => throw Unknown(nameof(type), type),
    };

    // An input in running text.
    private static string Plain(double value) => NumberFormat.Prose.Plain(value);

    // A stored fraction in the percent its control shows.
    private static double Percent(string parameterId, double stored) => Lab10Controls.Spec(parameterId).ToDisplay(stored);

    // The measure's lead of a summary or an announcement, as LabText's UnderP and UnderQ, which
    // stay for LabMeasureBadge; LAB10's sentences carry their own (spec Q-060, R2).
    private const string UnderPLead = "Under P (real world): ";

    private const string UnderQLead = "Under Q (risk-neutral): ";

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
