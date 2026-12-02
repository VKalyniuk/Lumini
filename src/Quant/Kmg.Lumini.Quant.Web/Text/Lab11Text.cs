using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// LAB11's UI strings (spec Q-038, "Q-038 - LAB11 page copy"), verbatim: the page's title and
/// description, the header question, the paper header, the "What you see" block, the Theory and its
/// caveats, presets, Try this, the panel's labels and the surface selector, the readouts with their
/// undefined reasons, the phone strip, the announcement and the summary, the accessible names, the
/// legend, the heatmap's and the slice's headings, axes, scale titles, caption row, marker and
/// tooltip templates, and the no-arbitrage checks. Its formulas are in
/// <see cref="Formulas.Lab11Theory"/>; strings every lab shares are in <see cref="LabText"/>; the
/// Methodology paragraphs are in <see cref="MethodologyText"/>. Rule 7: the symbols of the true,
/// implied and recovered volatilities appear only in the MathML formulas; every string here names
/// them in words, and none has a " - " prose dash. A template's {0}, {1} are filled by the stage
/// module from <c>data-*</c> attributes, or here by the matching method.
/// </summary>
public class Lab11Text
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

    /// <summary>The number of quote cells, 50 maturities by 51 strikes.</summary>
    public const int CellCount = 2_550;

    /// <summary>The page's meta description.</summary>
    public virtual string Description =>
        "Turn a whole surface of option prices back into a volatility that depends on time and price, as Dupire showed "
        + "in 1994, and watch a little quote noise break the second derivative it needs.";

    // The paper section (DEC-238; spec Q-048).

    /// <summary>
    /// The paper section's essay (spec Q-048, DEC-419), one paragraph each. Declared above
    /// <see cref="Paper"/>, which reads it: static initializers run in textual order.
    /// </summary>
    public virtual IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Until October 1987 the volatilities implied by index option prices were roughly the same at every strike, as "
        + "Black–Scholes assumes. After the crash they were not: options that protect against a fall, at low strikes, "
        + "became dearer, and the implied volatility took the shape of a smile tilted towards low strikes. A trader "
        + "could still quote each option with a volatility of its own, but that is a different model for every "
        + "strike, and it says nothing consistent about options whose value depends on the whole path of the price.",
        "Douglas Breeden and Robert Litzenberger had shown in 1978 that call prices across strikes reveal the market's "
        + "distribution of the price at each maturity. In \"Pricing with a smile\", published in Risk in January "
        + "1994, Bruno Dupire went further: if calls are known for every strike and maturity, exactly one diffusion "
        + "whose volatility depends only on time and the price reproduces all of them, and a formula in the prices' "
        + "derivatives by maturity and strike recovers it. The same year Emanuel Derman and Iraj Kani, and separately "
        + "Mark Rubinstein, built tree versions of the idea.",
        "Local volatility became a standard way to price exotic equity options consistently with listed ones. Its "
        + "limits are known too: the smile it predicts for later dates moves the wrong way when the price moves, "
        + "which led to stochastic and mixed local-stochastic volatility models, and the formula divides by a second "
        + "derivative, so noise in the quotes is amplified. The lab samples prices from a known surface, adds noise "
        + "if asked, and marks the cells where the recovered volatility cannot be trusted.",
    ];

    /// <summary>
    /// LAB11's paper section: the year 1994, the essay and About's citation of Dupire's paper
    /// (<see cref="AboutText.References"/>, unchanged), as plain text (DEC-418). The paper is in English, so the section names no language.
    /// </summary>
    public LabPaperEntry Paper => new(1994, PaperParagraphs, AboutText.References[3]);

    // What you see.

    /// <summary>The "What you see" block.</summary>
    public virtual string WhatYouSee =>
        "A surface is drawn as a heatmap: strike K across, maturity T up, colour for the value. Start from the true "
        + "local volatility (the volatility when the price is at K at time T), solve for the call prices it implies, "
        + "sample them as quotes, add noise if you like, and recover the local volatility with Dupire's formula. Cells "
        + "where the formula cannot be trusted are hatched, never filled in. Below, one maturity T* as a slice: the true "
        + "local volatility, the recovered one and the implied volatility of the quotes.";

    // Theory (formulas from Formulas.Lab11Theory between the lead and the paragraphs).

    /// <summary>The lead of the Theory block.</summary>
    public virtual string TheoryLead =>
        "Dupire's formula reads the local volatility off the price surface. Its numerator, ∂C/∂T, is how fast a call "
        + "gains value with maturity; its denominator holds ∂²C/∂K², how curved the price is in strike, which with no "
        + "interest rate is exactly the risk-neutral density of the price at time T, at K. Where that density is almost "
        + "zero (in the wings, and away from the money at short maturities), the formula divides by almost nothing.";

    /// <summary>The Theory paragraph on the implied smile (LAB11-4).</summary>
    public virtual string TheoryImpliedFlatter =>
        "Implied volatility is roughly an average of local volatility along the paths that matter for one option, so "
        + "its smile is flatter than the local one: near the money and at short maturities, about half the slope. That "
        + "is why the two are drawn as different lines and never mixed up.";

    /// <summary>The Theory paragraph on the fragility of the second derivative.</summary>
    public virtual string TheoryFragility =>
        "The second derivative in strike amplifies noise: an error of ε in each price can become an error of up to "
        + "4ε/ΔK² in ∂²C/∂K², with quotes ΔK = 4.5 apart. Smoothing the quotes calms it, at the price of bias: it "
        + "flattens the true curvature too.";

    /// <summary>The Theory block's paragraphs after the lead and the formulas.</summary>
    public virtual IReadOnlyList<string> Theory => [TheoryImpliedFlatter, TheoryFragility];

    // Caveats.

    /// <summary>The Caveats block, one paragraph each.</summary>
    public virtual IReadOnlyList<string> Caveats { get; } =
    [
        "S₀ = 100, no interest rate and no dividends.",
        "Quotes sit on every fourth strike and every other maturity of the price grid; derivatives are central "
            + "differences on that coarser grid, so the recovered surface is only as fine as the quotes, and least "
            + "accurate at short maturities and far from the money.",
        "The implied volatility is found by inverting each price. At the shortest maturities and far from the money "
            + "a price holds almost no time value, so a tiny numerical error in it moves the implied volatility a lot: "
            + "there the implied surface can reach the top colour, and the slice can kink, where the model has neither.",
        "Hatched cells are not filled in; repricing replaces each with the nearest valid value and says how many.",
        "Without noise the surfaces do not depend on the seed.",
        "All prices are synthetic: they come from the model above, never from a market.",
    ];

    // Presets (DEC-338).

    /// <summary>A preset's label, by its Q-037 id.</summary>
    public virtual string PresetLabel(string id) => id switch
    {
        "flat" => "Flat volatility",
        "equity-skew" => "Equity skew",
        "smile" => "Smile",
        "rising-term" => "Rising term structure",
        _ => throw Unknown(nameof(id), id),
    };

    // Try this (DEC-339), in Q-037's order.

    /// <summary>The title of a Try-this experiment, by its Q-037 id.</summary>
    public virtual string TryThisTitle(string id) => id switch
    {
        "try-flat-control" => "The control case",
        "try-implied-flatter" => "The implied smile is flatter",
        "try-noise" => "Noise blooms in the wings",
        "try-smoothing" => "Smoothing heals, with bias",
        "try-term" => "Volatility that grows with time",
        _ => throw Unknown(nameof(id), id),
    };

    /// <summary>What to watch for in a Try-this experiment, by its Q-037 id.</summary>
    public virtual string TryThisText(string id) => id switch
    {
        "try-flat-control" =>
            "With s, c and τ at 0 the local volatility is flat at 20 %. Dupire's formula gives it back: away from the "
            + "edges and the shortest maturities the recovered surface is close to one colour, and what is left is the "
            + "error of the coarse quote grid.",
        "try-implied-flatter" =>
            "At T* = 0.5 compare the slice: near the money the implied line tilts less steeply than the true local one, "
            + "roughly half as much.",
        "try-noise" =>
            "Add a price noise of 0.01: hatched cells bloom in the wings and at short maturities, because the second "
            + "derivative amplifies the noise.",
        "try-smoothing" =>
            "The same noise, smoothed over 4 strike units: many hatched cells come back, and the error map shows the "
            + "bias the smoothing brings. The largest error can even grow: the wing cells that come back count again, "
            + "and some are far off.",
        "try-term" =>
            "τ = 0.4 multiplies the local volatility by 1 + 0.4·T, so by 1.8 at T = 2: watch the true local surface "
            + "climb the colour scale towards the top.",
        _ => throw Unknown(nameof(id), id),
    };

    // The panel and the surface selector (spec Q-038, *The panel and checks*, question 6).

    /// <summary>The surface selector's visible group label, also the label a rejected <c>surface</c> key names.</summary>
    public virtual string SurfaceGroupLabel => "Surface";

    /// <summary>The surface selector's option label of <paramref name="surface"/>.</summary>
    public virtual string SurfaceLabel(Lab11Surface surface) => surface switch
    {
        Lab11Surface.Local => "Local",
        Lab11Surface.Price => "Prices",
        Lab11Surface.Implied => "Implied",
        Lab11Surface.Recovered => "Recovered",
        Lab11Surface.Error => "Error",
        _ => throw Unknown(nameof(surface), surface),
    };

    /// <summary>
    /// A parameter's panel label, by its Q-037 id, with its unit where it has one; also the label a
    /// rejected link key names. The surface is the selector above the stage, labelled
    /// <see cref="SurfaceGroupLabel"/>.
    /// </summary>
    public virtual string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab11.BaseVolatilityId => "Base volatility σ₀",
        Lab11.SkewId => "Skew s",
        Lab11.CurvatureId => "Curvature c",
        Lab11.TermSlopeId => "Term slope τ (per year)",
        Lab11.NoiseId => "Quote noise ε (price units)",
        Lab11.SmoothingId => "Smoothing bandwidth h (strike units)",
        Lab11.SliceMaturityId => "Maturity slice T* (years)",
        Lab11.SurfaceId => SurfaceGroupLabel,
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// <see cref="ParameterLabel"/> split before its symbol - "Term slope τ (per year)" is ("Term
    /// slope", "τ (per year)") - so the markup can keep the symbol's and the unit's case under a label
    /// whose case a token changes (spec Q-008). A choice has no symbol.
    /// </summary>
    public (string Name, string? Symbol) ParameterLabelParts(string parameterId)
    {
        var label = ParameterLabel(parameterId);
        if (Lab11.Definition.Parameter(parameterId).Kind == ParameterKind.Choice)
        {
            return (label, null);
        }

        var at = label.IndexOf(" " + ParameterSymbol(parameterId), StringComparison.Ordinal);
        return (label[..at], label[(at + 1)..]);
    }

    /// <summary>A numeric parameter's symbol, by its Q-037 id, as an input message names it.</summary>
    public virtual string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab11.BaseVolatilityId => "σ₀",
        Lab11.SkewId => "s",
        Lab11.CurvatureId => "c",
        Lab11.TermSlopeId => "τ",
        Lab11.NoiseId => "ε",
        Lab11.SmoothingId => "h",
        Lab11.SliceMaturityId => "T*",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// The label of a rejected link key (ENG-42), as LAB10's: <c>s</c> "Seed", <c>t</c> "Progress",
    /// <c>v</c> "Engine version"; a parameter key names the panel label of <paramref name="parameterId"/>.
    /// </summary>
    public string RejectedKeyLabel(string key, string? parameterId) => key switch
    {
        _ when parameterId is not null => ParameterLabel(parameterId),
        _ => throw Unknown(nameof(key), key),
    };

    // Readouts: names, values and tooltips (the copy's *Readouts*). Values are formatted by the
    // caller; a count is in the mono number format.

    /// <summary>Readout "Invalid cells".</summary>
    public virtual string InvalidCells => "Invalid cells";

    /// <summary>The invalid cells' value: "{n} of 2 550".</summary>
    public virtual string InvalidCellsValue(long invalid) =>
        $"{NumberFormat.Integer(invalid)} of {NumberFormat.Integer(CellCount)}";

    /// <summary>The invalid cells' second line: "including {e} on the grid edge".</summary>
    public virtual string InvalidCellsOnEdge(long edge) => $"including {NumberFormat.Integer(edge)} on the grid edge";

    /// <summary>Tooltip of "Invalid cells".</summary>
    public virtual string InvalidCellsTooltip =>
        "Cells where the recovered local volatility cannot be trusted; they are hatched, never filled in.";

    /// <summary>Readout "Largest absolute error".</summary>
    public virtual string LargestError => "Largest absolute error";

    /// <summary>The largest error's value: "{e} %", the number formatted by the caller.</summary>
    public virtual string LargestErrorValue(string error) => $"{error} %";

    /// <summary>Tooltip of "Largest absolute error".</summary>
    public virtual string LargestErrorTooltip =>
        "The largest gap between recovered and true local volatility over valid cells with K from 60 to 160 and T from "
        + "0.1 to 2. Hatched cells do not count, so the number can grow when cells become valid again.";

    /// <summary>The at-the-money group's heading template: "At T* = {0}, K = 101.5".</summary>
    public virtual string AtTheMoneyGroupTemplate => "At T* = {0}, K = 101.5";

    /// <summary>The at-the-money group's heading at <paramref name="sliceMaturity"/>, to 2 decimals: "At T* = 0.50, K = 101.5".</summary>
    public virtual string AtTheMoneyGroup(double sliceMaturity) =>
        string.Format(CultureInfo.InvariantCulture, AtTheMoneyGroupTemplate, Maturity(sliceMaturity));

    /// <summary>The group's readout "True local".</summary>
    public virtual string TrueLocal => "True local";

    /// <summary>The group's readout "Implied" (Q badge).</summary>
    public virtual string Implied => "Implied";

    /// <summary>The group's readout "Recovered".</summary>
    public virtual string Recovered => "Recovered";

    /// <summary>Tooltip of the at-the-money group's readouts.</summary>
    public virtual string AtTheMoneyTooltip => "The three volatilities on the slice at the quote strike nearest S₀ = 100.";

    /// <summary>Readout "Repricing difference" (Q badge).</summary>
    public virtual string RepricingDifference => "Repricing difference";

    /// <summary>The repricing difference's second line: "{n} cells substituted", singular at 1.</summary>
    public virtual string CellsSubstituted(long substituted) =>
        $"{NumberFormat.Integer(substituted)} {(substituted == 1 ? "cell" : "cells")} substituted";

    /// <summary>Tooltip of "Repricing difference".</summary>
    public virtual string RepricingDifferenceTooltip =>
        "The largest gap between prices recomputed from the recovered surface and the original ones, over K from 60 to "
        + "160 and T from 0.1 to 2; invalid cells use the nearest valid value.";

    // Undefined readouts (the copy's *Undefined*).

    /// <summary>The reason the largest error and the repricing difference have no value.</summary>
    public virtual string NoValidCellReason => "No valid cell.";

    /// <summary>The reason an implied volatility has no value.</summary>
    public virtual string NoImpliedVolatilityReason => "No implied volatility at this price.";

    /// <summary>
    /// Why a LAB11 value has no value: <c>NoValidCell</c> "No valid cell.". The copy names no other
    /// engine reason; an undefined implied value is <see cref="NoImpliedVolatilityReason"/>.
    /// </summary>
    public virtual string ForUndefined(UndefinedReason reason) => reason switch
    {
        NoValidCell => NoValidCellReason,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <summary>The template of an invalid cell's line, in a readout and in the tooltip: "Invalid: {0}".</summary>
    public virtual string InvalidTemplate => "Invalid: {0}";

    /// <summary>An invalid recovered cell's line: "Invalid: too little convexity".</summary>
    public virtual string Invalid(Lab11CellStatus status) =>
        string.Format(CultureInfo.InvariantCulture, InvalidTemplate, InvalidReason(status));

    /// <summary>
    /// Why a recovered cell is invalid, by its status: "on the edge of the grid", "too little
    /// convexity", "price falls with maturity", "not a number", "negative variance". A valid cell
    /// has no reason.
    /// </summary>
    public virtual string InvalidReason(Lab11CellStatus status) => status switch
    {
        Lab11CellStatus.Edge => "on the edge of the grid",
        Lab11CellStatus.LowConvexity => "too little convexity",
        Lab11CellStatus.NegativeCalendar => "price falls with maturity",
        Lab11CellStatus.NotFinite => "not a number",
        Lab11CellStatus.Negative => "negative variance",
        _ => throw Unknown(nameof(status), status),
    };

    // The phone strip (under 768 px).

    /// <summary>The strip's invalid count: "Invalid".</summary>
    public virtual string StripInvalid => "Invalid";

    /// <summary>The strip's error: "Largest error".</summary>
    public virtual string StripLargestError => "Largest error";

    /// <summary>The strip's checks: "Checks", then pass or the violation count.</summary>
    public virtual string StripChecks => "Checks";

    // The heatmap (the copy's *Heatmap, slice and checks*). The y titles each have a
    // ChartTitleWidths entry.

    /// <summary>The heading of the heatmap of <paramref name="surface"/>; Prices and Implied carry the Q badge.</summary>
    public virtual string SurfaceHeading(Lab11Surface surface) => surface switch
    {
        Lab11Surface.Local => "True local volatility",
        Lab11Surface.Price => "Call prices",
        Lab11Surface.Implied => "Implied volatility",
        Lab11Surface.Recovered => "Recovered local volatility",
        Lab11Surface.Error => "Error of the recovered local volatility",
        _ => throw Unknown(nameof(surface), surface),
    };

    /// <summary>The heatmap's x-axis label.</summary>
    public virtual string HeatmapAxisX => "Strike K";

    /// <summary>The heatmap's y-axis label.</summary>
    public virtual string HeatmapAxisY => "Maturity T (years)";

    /// <summary>The colour scale's title on the true, implied and recovered surfaces.</summary>
    public virtual string VolatilityScaleTitle => "Volatility (%)";

    /// <summary>The colour scale's title on Prices.</summary>
    public virtual string PriceScaleTitle => "Call price";

    /// <summary>The colour scale's title on Error.</summary>
    public virtual string ErrorScaleTitle => "Absolute error (%)";

    /// <summary>The colour scale's title of <paramref name="surface"/>.</summary>
    public virtual string ScaleTitle(Lab11Surface surface) => surface switch
    {
        Lab11Surface.Local or Lab11Surface.Implied or Lab11Surface.Recovered => VolatilityScaleTitle,
        Lab11Surface.Price => PriceScaleTitle,
        Lab11Surface.Error => ErrorScaleTitle,
        _ => throw Unknown(nameof(surface), surface),
    };

    /// <summary>The low end tick when a drawn cell lies below the scale: "≤ {0}".</summary>
    public const string AtMostTemplate = "≤ {0}";

    /// <summary>The top end tick when a drawn cell lies above the scale: "≥ {0}".</summary>
    public const string AtLeastTemplate = "≥ {0}";

    /// <summary>The low end tick reading "at most" its value, formatted by the caller: "≤ 15".</summary>
    public virtual string AtMost(string value) => string.Format(CultureInfo.InvariantCulture, AtMostTemplate, value);

    /// <summary>The top end tick reading "at least" its value, formatted by the caller: "≥ 25".</summary>
    public virtual string AtLeast(string value) => string.Format(CultureInfo.InvariantCulture, AtLeastTemplate, value);

    /// <summary>The caption row on Recovered and Error: "{0} of 2 550 cells invalid (hatched)".</summary>
    public virtual string InvalidCaptionTemplate => "{0} of 2" + Nbsp + "550 cells invalid (hatched)";

    /// <summary>The caption row on Implied: "{0} of 2 550 cells undefined (hatched)".</summary>
    public virtual string UndefinedCaptionTemplate => "{0} of 2" + Nbsp + "550 cells undefined (hatched)";

    /// <summary>
    /// The caption row of <paramref name="surface"/> with <paramref name="count"/> hatched cells:
    /// Recovered and Error count the invalid cells, Implied the undefined ones; Local and Prices keep
    /// the reserved row empty (null).
    /// </summary>
    public virtual string? Caption(Lab11Surface surface, long count) => surface switch
    {
        Lab11Surface.Recovered or Lab11Surface.Error => Fill(InvalidCaptionTemplate, count),
        Lab11Surface.Implied => Fill(UndefinedCaptionTemplate, count),
        Lab11Surface.Local or Lab11Surface.Price => null,
        _ => throw Unknown(nameof(surface), surface),
    };

    /// <summary>The T* marker's label template, at its right: "T* = {0}".</summary>
    public const string MarkerTemplate = "T* = {0}";

    /// <summary>The T* marker's label at <paramref name="sliceMaturity"/>, to 2 decimals: "T* = 0.50".</summary>
    public virtual string Marker(double sliceMaturity) =>
        string.Format(CultureInfo.InvariantCulture, MarkerTemplate, Maturity(sliceMaturity));

    // The tooltip (WCAG 1.4.13): its first line, then the value line or the reason.

    /// <summary>The tooltip's first line: "T = {0} years · K = {1}", t to 2 decimals and k to 1.</summary>
    public virtual string TooltipPositionTemplate => "T = {0} years · K = {1}";

    /// <summary>
    /// The tooltip's value line template on <paramref name="surface"/>: the heading and the value,
    /// in percent to 2 decimals on the volatility surfaces ("Recovered local volatility {0} %"), in
    /// percentage points to 2 decimals on Error, and "Quote C {0}" to 4 decimals on Prices.
    /// </summary>
    public virtual string TooltipValueTemplate(Lab11Surface surface) => surface switch
    {
        Lab11Surface.Price => "Quote C {0}",
        Lab11Surface.Local or Lab11Surface.Implied or Lab11Surface.Recovered or Lab11Surface.Error =>
            SurfaceHeading(surface) + " {0} %",
        _ => throw Unknown(nameof(surface), surface),
    };

    /// <summary>The tooltip's line on an undefined implied cell.</summary>
    public virtual string TooltipUndefinedImplied => "Undefined: no implied volatility at this price";

    // The slice chart (the copy's *Heatmap, slice and checks*).

    /// <summary>The slice chart's heading template (Q badge): "Slice at T* = {0} years".</summary>
    public virtual string SliceHeadingTemplate => "Slice at T* = {0} years";

    /// <summary>The slice chart's heading at <paramref name="sliceMaturity"/>, to 2 decimals: "Slice at T* = 0.50 years".</summary>
    public virtual string SliceHeading(double sliceMaturity) =>
        string.Format(CultureInfo.InvariantCulture, SliceHeadingTemplate, Maturity(sliceMaturity));

    /// <summary>The slice chart's x-axis label.</summary>
    public virtual string SliceAxisX => "Strike K";

    /// <summary>The slice chart's y-axis label.</summary>
    public virtual string SliceAxisY => "Volatility (%)";

    /// <summary>The end label of the true local volatility's dashed curve.</summary>
    public virtual string SliceTrueLocalLabel => "true local";

    /// <summary>The end label of the recovered dots.</summary>
    public virtual string SliceRecoveredLabel => "recovered";

    /// <summary>The end label of the implied line.</summary>
    public virtual string SliceImpliedLabel => "implied";

    // The no-arbitrage checks (questions 9, 10; DEC-340).

    /// <summary>The checks' heading (Q badge).</summary>
    public virtual string ChecksHeading => "No-arbitrage checks on the quotes";

    /// <summary>Row "Within bounds".</summary>
    public virtual string WithinBounds => "Within bounds";

    /// <summary>The formula tooltip of "Within bounds".</summary>
    public const string WithinBoundsFormula = "max(S₀ − K, 0) ≤ C ≤ S₀";

    /// <summary>Row "Falls with strike".</summary>
    public virtual string FallsWithStrike => "Falls with strike";

    /// <summary>The formula tooltip of "Falls with strike".</summary>
    public const string FallsWithStrikeFormula = "−1 ≤ ∂C/∂K ≤ 0";

    /// <summary>Row "Convex in strike".</summary>
    public virtual string ConvexInStrike => "Convex in strike";

    /// <summary>The formula tooltip of "Convex in strike".</summary>
    public const string ConvexInStrikeFormula = "∂²C/∂K² ≥ 0";

    /// <summary>Row "Rises with maturity".</summary>
    public virtual string RisesWithMaturity => "Rises with maturity";

    /// <summary>The formula tooltip of "Rises with maturity".</summary>
    public const string RisesWithMaturityFormula = "∂C/∂T ≥ 0";

    /// <summary>A check's value when nothing fails.</summary>
    public virtual string Pass => "pass";

    /// <summary>A check's value with <paramref name="count"/> failures: "1 violation", "{n} violations"; 0 is <see cref="Pass"/>.</summary>
    public virtual string Violations(long count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        return count == 0 ? Pass : $"{NumberFormat.Integer(count)} {(count == 1 ? "violation" : "violations")}";
    }

    /// <summary>The line under the checks when h &gt; 0 (DEC-340); none at h = 0.</summary>
    public virtual string SmoothingCaption =>
        "Smoothing averages each quote with its neighbours across strikes, which bends quotes near the edges of the "
        + "strike range, so some failures here come from the smoothing itself.";

    /// <summary>The line under the checks for smoothing bandwidth <paramref name="smoothing"/>: <see cref="SmoothingCaption"/> when h &gt; 0, else null.</summary>
    public string? SmoothingCaptionFor(double smoothing) => smoothing > 0 ? SmoothingCaption : null;

    // The text alternatives (the copy's *Accessible names*, *Summary* and *Live announcement*).

    /// <summary>The stage's accessible name.</summary>
    public virtual string StageChartLabel => "Heatmap of the selected surface over strike and maturity";

    /// <summary>The slice chart's accessible name.</summary>
    public virtual string SliceChartLabel => "True local, recovered and implied volatility at one maturity";

    /// <summary>The canvas's accessible name: it draws the heatmap and the slice.</summary>
    public virtual string CanvasLabel => "Volatility surfaces and a slice";

    /// <summary>
    /// The summary sentence of the stage (<c>#lab11-summary</c>, A11Y-04) for
    /// <paramref name="parameters"/> with <paramref name="invalidCount"/> invalid cells: the surface
    /// by its lower-case heading, the model values (σ₀ in percent), ", quote noise {ε} and smoothing
    /// {h}" when either is non-zero, the invalid count and the slice's T* to 2 decimals.
    /// </summary>
    public virtual string Summary(Lab11Parameters parameters, long invalidCount)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var noise = parameters.Noise != 0 || parameters.Smoothing != 0
            ? $", quote noise {Plain(parameters.Noise)} and smoothing {Plain(parameters.Smoothing)}"
            : string.Empty;
        var sigma0 = Lab11Controls.Spec(Lab11.BaseVolatilityId).ToDisplay(parameters.BaseVolatility);
        return $"Heatmap of the {SurfaceHeading(parameters.Surface).ToLowerInvariant()} over strikes 25 to 250 and "
            + $"maturities to 2 years, with base volatility {Plain(sigma0)} %, skew {Plain(parameters.Skew)}, curvature "
            + $"{Plain(parameters.Curvature)} and term slope {Plain(parameters.TermSlope)}{noise}. "
            + $"{NumberFormat.Prose.Integer(invalidCount)} of {NumberFormat.Prose.Integer(CellCount)} cells are invalid. "
            + $"Below, the slice at T* = {Maturity(parameters.SliceMaturity)} years.";
    }

    /// <summary>
    /// The readouts' polite announcement (A11Y-06), from final values only: "{n} of 2 550 cells
    /// invalid. Largest error {e}. At T* = {t}, true local {l}, implied {i}, recovered {r}.
    /// {checks}", with the values formatted by the caller (an undefined one as its reason) and
    /// {checks} "No-arbitrage checks pass." or "{n} no-arbitrage violations." (singular at 1).
    /// </summary>
    public virtual string Announcement(
        long invalidCount, string largestError, double sliceMaturity, string trueLocal, string implied, string recovered,
        long violations)
    {
        ArgumentNullException.ThrowIfNull(largestError);
        ArgumentNullException.ThrowIfNull(trueLocal);
        ArgumentNullException.ThrowIfNull(implied);
        ArgumentNullException.ThrowIfNull(recovered);
        ArgumentOutOfRangeException.ThrowIfNegative(violations);
        var checks = violations == 0
            ? "No-arbitrage checks pass."
            : $"{NumberFormat.Prose.Integer(violations)} no-arbitrage {(violations == 1 ? "violation" : "violations")}.";
        return $"{NumberFormat.Prose.Integer(invalidCount)} of {NumberFormat.Prose.Integer(CellCount)} cells invalid. "
            + $"Largest error {largestError}. At T* = {Maturity(sliceMaturity)}, true local {trueLocal}, implied {implied}, "
            + $"recovered {recovered}. {checks}";
    }

    // The legend: one group per chart.

    /// <summary>The legend group of the heatmap.</summary>
    public virtual string LegendHeatmapGroup => "Heatmap";

    /// <summary>The colour scale.</summary>
    public virtual string LegendColourScale => "Colour scale";

    /// <summary>The hatched cells.</summary>
    public virtual string LegendInvalid => "Invalid (hatched)";

    /// <summary>The T* marker.</summary>
    public virtual string LegendMarker => "T* (line)";

    /// <summary>The legend group of the slice chart.</summary>
    public virtual string LegendSliceGroup => "Slice";

    /// <summary>The true local volatility's curve.</summary>
    public virtual string LegendTrueLocal => "True local volatility (dashed)";

    /// <summary>The recovered dots.</summary>
    public virtual string LegendRecovered => "Recovered local volatility (dots)";

    /// <summary>The implied line.</summary>
    public virtual string LegendImplied => "Implied volatility (line)";

    // A group separator inside a constant of running text (DEC-183): no-break space.
    private const string Nbsp = " ";

    // A maturity to 2 decimals, as the slice heading, the marker and the summary show it.
    private static string Maturity(double t) => t.ToString("0.00", CultureInfo.InvariantCulture);

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    // An input in running text.
    private static string Plain(double value) => NumberFormat.Prose.Plain(value);

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
