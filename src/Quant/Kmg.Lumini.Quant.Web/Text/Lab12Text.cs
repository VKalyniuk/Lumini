using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// LAB12's UI strings (spec Q-040, "Q-040 - The LAB12 page: copy"), verbatim: the page's title and
/// description, the header question, the paper header, the "What you see" block, the Theory and its
/// caveats, presets, Try this, the panel's labels and work warnings, the readouts with their
/// undefined reasons, the grid facts, the phone strip, the announcement and the summary, the
/// accessible names, the legend, the shared-model line, and the three charts' headings, axes,
/// markers and caption templates; and the timing copy of spec Q-043 (its caveat, the timing readouts
/// with their note line and their two reasons). Its formulas are in <see cref="Formulas.Lab12Theory"/>; strings
/// every lab shares are in <see cref="LabText"/>; the Methodology paragraphs are in
/// <see cref="MethodologyText"/>. A template's {0} is filled by the stage module from
/// <c>data-*</c> attributes, or here by the matching method.
/// </summary>
public class Lab12Text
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

    /// <summary>The most grid strikes a chart draws (ENG-64, DEC-150).</summary>
    public const int DrawnNodeLimit = 241;

    /// <summary>The page's meta description.</summary>
    public virtual string Description =>
        "Price a whole strip of call options with one fast Fourier transform, compare it with the Black–Scholes formula "
        + "and Monte Carlo, and see how the grid, the damping and the quadrature decide its accuracy.";

    // The paper section (DEC-238; spec Q-048).

    /// <summary>
    /// The paper section's essay (spec Q-048, DEC-419), one paragraph each. Declared above
    /// <see cref="Paper"/>, which reads it: static initializers run in textual order.
    /// </summary>
    public virtual IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "By the 1990s many models had gone beyond Black–Scholes: Steven Heston's stochastic volatility of 1993, the "
        + "variance gamma process of Dilip Madan and his co-authors, models with jumps. Most had no closed-form "
        + "option price, but for each the characteristic function of the log price - the Fourier transform of its "
        + "distribution - was known exactly. Heston had priced options by numerical Fourier integrals, one for every "
        + "strike, which is slow when a model is fitted to hundreds of quotes.",
        "Peter Carr and Dilip Madan, in the Journal of Computational Finance in 1999, priced a whole strip of strikes "
        + "at once. A call price, written as a function of the log strike k, does not die away as the strike falls, "
        + "so they multiplied it by a damping factor e^{ak}; the damped price has a Fourier transform in closed form, "
        + "and one fast Fourier transform of length N - the algorithm of Cooley and Tukey from 1965 - turns it back "
        + "into prices at N strikes in about N log N steps.",
        "The method made Fourier pricing a routine tool for fitting such models to market prices, and later work "
        + "refined it, among it the COS method of Fang Fang and Cornelis Oosterlee in 2008. Its choices still matter: "
        + "the damping a must keep the transform finite, and the grid ties the spacing of strikes to the spacing of "
        + "the integral, so making one finer makes the other coarser. The lab runs the method under Black–Scholes, "
        + "where the exact price is known, so its error can be seen as N and the damping a change.",
    ];

    /// <summary>
    /// LAB12's paper section: the year 1999, the essay and the citation - About's reference itself, as
    /// LAB10's and LAB11's (DEC-376) - as plain text (DEC-418). The paper is in English, so the section
    /// names no language.
    /// </summary>
    public LabPaperEntry Paper => new(1999, PaperParagraphs, AboutText.References[4]);

    // What you see.

    /// <summary>The "What you see" block.</summary>
    public virtual string WhatYouSee =>
        "The large chart prices European calls over a range of strikes three ways under the same model: the "
        + "Black–Scholes formula (dashed), the FFT's grid of strikes (dots) and Monte Carlo at seven strikes (diamonds "
        + "with 95 % bars). Below it, each method's error against the formula on a log scale, and the function the FFT "
        + "integrates for one strike, with the point where the grid cuts it off.";

    // Theory (formulas from Formulas.Lab12Theory between the lead and the paragraphs).

    /// <summary>The lead of the Theory block.</summary>
    public virtual string TheoryLead =>
        "Under the risk-neutral measure Q the call price is a discounted expectation. Carr and Madan write it as an "
        + "integral over frequencies v of the characteristic function φ, damped by a > 0 so that the integral exists, "
        + "and evaluate that integral on an even grid of N frequencies v_j = jη. The FFT computes the sum for N log "
        + "strikes at once, spaced λ = 2π/(Nη) apart: a finer frequency step spreads the strikes further apart, while a "
        + "larger N both narrows their spacing and carries the integral further.";

    /// <summary>The Theory paragraph on the moment condition (LAB12-1).</summary>
    public virtual string TheoryMomentCondition =>
        "The damping needs a > 0 and E_Q[S_T^{a+1}] < ∞: the damped price must stay integrable. Under geometric Brownian "
        + "motion every moment is finite, so any a > 0 works; for models with heavy tails the condition caps a.";

    /// <summary>The Theory paragraph on what sets the error.</summary>
    public virtual string TheoryAccuracy =>
        "Four things set the error. The frequency step η: too coarse and the integrand is sampled too sparsely. The "
        + "truncation Nη: too small and the integral is cut off before it has decayed. The damping a: too small and the "
        + "integrand has a tall, narrow peak at v = 0 that the grid samples poorly; too large and the e^{−ak} factor "
        + "amplifies rounding. The quadrature rule: because the integrand is smooth and symmetric about v = 0, the plain "
        + "trapezoid rule is already very accurate here, and Simpson's rule is not better. Between grid strikes the "
        + "price is interpolated, which adds its own error.";

    /// <summary>The Theory paragraph saying the FFT is a method, not a model.</summary>
    public virtual string TheoryOneMethod =>
        "The FFT is a way to compute prices for a given model, not a different model: as its grid is refined its prices "
        + "converge to the Black–Scholes formula, and Monte Carlo's prices converge too, with an error that falls like "
        + "1/√paths.";

    /// <summary>The Theory block's paragraphs after the lead and the formulas.</summary>
    public virtual IReadOnlyList<string> Theory => [TheoryMomentCondition, TheoryAccuracy, TheoryOneMethod];

    // Caveats.

    /// <summary>The Caveats block, one paragraph each.</summary>
    public virtual IReadOnlyList<string> Caveats { get; } =
    [
        "Times are measured in this browser on this device; they vary from run to run and promise no speed advantage.",
        "At most 241 grid strikes are drawn; the error readouts use every grid strike in the window.",
        "Errors below 10⁻¹² are shown as < 10⁻¹² and drawn on the chart's floor: at that size they are rounding, not "
            + "method error.",
        "Monte Carlo is the only part that depends on the seed.",
    ];

    // Presets (Q-039 DEC-367 ids).

    /// <summary>A preset's label, by its Q-039 id.</summary>
    public virtual string PresetLabel(string id) => id switch
    {
        "standard" => "Standard (σ = 20 %, T = 1)",
        "short-dated" => "Short-dated (T = 0.05)",
        "long-dated" => "Long-dated (T = 3)",
        "high-volatility" => "High volatility (σ = 60 %)",
        _ => throw Unknown(nameof(id), id),
    };

    // Try this, in Q-039's order.

    /// <summary>The title of a Try-this experiment, by its Q-039 id.</summary>
    public virtual string TryThisTitle(string id) => id switch
    {
        "try-coarse-grid" => "Too few strikes",
        "try-coarse-frequency" => "Too coarse a frequency step",
        "try-weak-damping" => "Too little damping",
        "try-trapezoid" => "The simpler rule wins here",
        "try-linear" => "Linear interpolation",
        "try-few-paths" => "Few Monte Carlo paths",
        _ => throw Unknown(nameof(id), id),
    };

    /// <summary>What to watch for in a Try-this experiment, by its Q-039 id.</summary>
    public virtual string TryThisText(string id) => id switch
    {
        "try-coarse-grid" =>
            "With N = 64 the grid strikes lie about 50 apart near the money: node prices are still close, but "
            + "interpolated prices between them are off by about 1.",
        "try-coarse-frequency" =>
            "With η = 1 the integrand is sampled too sparsely: every node price is off by about 0.3. Watch the dots on "
            + "the integrand.",
        "try-weak-damping" =>
            "With a = 0.1 the damped integrand has a tall, narrow peak at v = 0 that the frequency grid cannot follow, "
            + "and node errors grow to about 1.",
        "try-trapezoid" =>
            "Switch to the trapezoid rule: node errors fall from about 2 × 10⁻⁷ to below 10⁻¹². Simpson's weights mix "
            + "in a sum over every second frequency, which samples the integrand twice as coarsely.",
        "try-linear" =>
            "Node prices do not change, but straight lines between them miss the curve by up to about 7 × 10⁻⁴.",
        "try-few-paths" =>
            "With 1" + Nbsp + "000 paths the Monte Carlo bars are about seven times wider than with 50" + Nbsp + "000.",
        _ => throw Unknown(nameof(id), id),
    };

    // The panel (spec Q-040, *The panel*).

    /// <summary>
    /// A parameter's panel label, by its Q-039 id, with its unit where it has one; also the label a
    /// rejected link key names.
    /// </summary>
    public virtual string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab12.SpotId => "Spot S₀",
        Lab12.RateId => "Rate r (%)",
        Lab12.VolatilityId => "Volatility σ (%)",
        Lab12.MaturityId => "Maturity T (years)",
        Lab12.GridExponentId => "Grid size N",
        Lab12.FrequencyStepId => "Frequency step η",
        Lab12.DampingId => "Damping a",
        Lab12.QuadratureId => "Quadrature",
        Lab12.InterpolationId => "Interpolation",
        Lab12.PathsId => "Monte Carlo paths",
        Lab12.IntegrandStrikeId => "Strike for the integrand K* (× S₀)",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// <see cref="ParameterLabel"/> split before its symbol - "Rate r (%)" is ("Rate", "r (%)") - so
    /// the markup can keep the symbol's and the unit's case under a label whose case a token changes
    /// (spec Q-008). A choice and the paths have no symbol.
    /// </summary>
    public (string Name, string? Symbol) ParameterLabelParts(string parameterId)
    {
        var label = ParameterLabel(parameterId);
        if (Lab12.Definition.Parameter(parameterId).Kind == ParameterKind.Choice
            || string.Equals(parameterId, Lab12.PathsId, StringComparison.Ordinal))
        {
            return (label, null);
        }

        var at = label.IndexOf(" " + ParameterSymbol(parameterId), StringComparison.Ordinal);
        return (label[..at], label[(at + 1)..]);
    }

    /// <summary>A numeric parameter's symbol, by its Q-039 id, as an input message names it.</summary>
    public virtual string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab12.SpotId => "S₀",
        Lab12.RateId => "r",
        Lab12.VolatilityId => "σ",
        Lab12.MaturityId => "T",
        Lab12.GridExponentId => "N",
        Lab12.FrequencyStepId => "η",
        Lab12.DampingId => "a",
        Lab12.IntegrandStrikeId => "K*",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>The quadrature control's option label of <paramref name="quadrature"/>.</summary>
    public virtual string QuadratureLabel(Lab12Quadrature quadrature) => quadrature switch
    {
        Lab12Quadrature.Simpson => "Simpson",
        Lab12Quadrature.Trapezoid => "Trapezoid",
        _ => throw Unknown(nameof(quadrature), quadrature),
    };

    /// <summary>The interpolation control's option label of <paramref name="interpolation"/>.</summary>
    public virtual string InterpolationLabel(Lab12Interpolation interpolation) => interpolation switch
    {
        Lab12Interpolation.Cubic => "Cubic",
        Lab12Interpolation.Linear => "Linear",
        _ => throw Unknown(nameof(interpolation), interpolation),
    };

    /// <summary>
    /// The integrand's strike K* = moneyness × S₀ for <paramref name="parameters"/>, multiplied in
    /// decimal so a two-decimal multiple of a whole spot shows no float noise (1.37 × 100 is 137).
    /// </summary>
    public double IntegrandStrike(Lab12Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return (double)((decimal)parameters.IntegrandMoneyness * (decimal)parameters.Spot);
    }

    /// <summary>The price beside the K* field: "= {K}", the strike in the plain format.</summary>
    public virtual string IntegrandStrikePrice(double strike) => "= " + Plain(strike);

    /// <summary>
    /// The label of a rejected link key (ENG-42), as LAB11's: <c>s</c> "Seed", <c>t</c> "Progress",
    /// <c>v</c> "Engine version"; a parameter key names the panel label of <paramref name="parameterId"/>.
    /// </summary>
    public string RejectedKeyLabel(string key, string? parameterId) => key switch
    {
        _ when parameterId is not null => ParameterLabel(parameterId),
        _ => throw Unknown(nameof(key), key),
    };

    // The work warnings (ENG-63, DEC-49), under Monte Carlo paths and under Grid size N.

    /// <summary>The work-warning line under Monte Carlo paths: "{paths} Monte Carlo paths".</summary>
    public virtual string WorkWarning(long paths)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(paths);
        return $"{NumberFormat.Prose.WorkTotal(paths)} Monte Carlo paths";
    }

    /// <summary>The warning line under Grid size N: "N = {N} grid points".</summary>
    public virtual string GridWarning(long gridSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(gridSize);
        return $"N = {NumberFormat.Prose.Integer(gridSize)} grid points";
    }

    /// <summary>
    /// The message refusing a typed grid size (DEC-376: the field shows and reads N, never n): "N
    /// must be a power of two between 64 and 65 536."
    /// </summary>
    public virtual string GridSizeMessage =>
        $"N must be a power of two between {Plain(Lab12Controls.GridSizeLadder[0])} and "
        + $"{Plain(Lab12Controls.GridSizeLadder[^1])}.";

    // Readouts (the copy's *Readouts*): names, second lines and tooltips. Values are formatted by
    // the caller.

    /// <summary>Readout "Max error at grid strikes".</summary>
    public virtual string MaxNodeError => "Max error at grid strikes";

    /// <summary>The node error's second line: "{n} strikes in 0.7–1.4 × S₀".</summary>
    public virtual string MaxNodeErrorStrikes(long strikes) =>
        $"{NumberFormat.Integer(strikes)} strikes in 0.7–1.4 × S₀";

    /// <summary>Tooltip of "Max error at grid strikes".</summary>
    public virtual string MaxNodeErrorTooltip => "Largest |FFT − formula| over the grid strikes in the accuracy window.";

    /// <summary>Readout "Max error after interpolation".</summary>
    public virtual string MaxInterpolatedError => "Max error after interpolation";

    /// <summary>Tooltip of "Max error after interpolation".</summary>
    public virtual string MaxInterpolatedErrorTooltip =>
        "Largest |interpolated FFT − formula| over 141 strikes in the window.";

    /// <summary>The K* group's heading template: "At K* = {0}".</summary>
    public virtual string AtKStarTemplate => "At K* = {0}";

    /// <summary>The K* group's heading at <paramref name="strike"/>, in the plain format: "At K* = 100".</summary>
    public virtual string AtKStar(double strike) =>
        string.Format(CultureInfo.InvariantCulture, AtKStarTemplate, Plain(strike));

    /// <summary>The K* group's readout "Formula".</summary>
    public virtual string Formula => "Formula";

    /// <summary>The K* group's readout "FFT (interpolated)".</summary>
    public virtual string FftInterpolated => "FFT (interpolated)";

    /// <summary>The K* group's readout "Difference".</summary>
    public virtual string Difference => "Difference";

    /// <summary>Readout "Monte Carlo at K = S₀".</summary>
    public virtual string MonteCarloAtMoney => "Monte Carlo at K = S₀";

    /// <summary>The Monte Carlo value: "{price} ± {1.96 SE}", both formatted by the caller.</summary>
    public virtual string MonteCarloValue(string price, string halfWidth)
    {
        ArgumentNullException.ThrowIfNull(price);
        ArgumentNullException.ThrowIfNull(halfWidth);
        return $"{price} ± {halfWidth}";
    }

    /// <summary>Tooltip of "Monte Carlo at K = S₀".</summary>
    public virtual string MonteCarloAtMoneyTooltip => "Mean discounted payoff over all paths, with a 95 % half width.";

    // The timing readouts (spec Q-043 copy, *Readouts*), after the others, with no Q badge.

    /// <summary>Timing readout "Formula, per strike".</summary>
    public virtual string FormulaPerStrike => "Formula, per strike";

    /// <summary>The whole-strip timing readout's template: "FFT, whole strip ({0} strikes)".</summary>
    public virtual string FftWholeStripTemplate => "FFT, whole strip ({0} strikes)";

    /// <summary>Timing readout "FFT, whole strip ({N} strikes)" for a grid of <paramref name="gridSize"/> strikes.</summary>
    public virtual string FftWholeStrip(long gridSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(gridSize);
        return string.Format(CultureInfo.InvariantCulture, FftWholeStripTemplate, NumberFormat.Integer(gridSize));
    }

    /// <summary>Timing readout "FFT, per strike".</summary>
    public virtual string FftPerStrike => "FFT, per strike";

    /// <summary>Timing readout "Monte Carlo, per strike".</summary>
    public virtual string MonteCarloPerStrike => "Monte Carlo, per strike";

    /// <summary>Tooltip of "Monte Carlo, per strike".</summary>
    public virtual string MonteCarloPerStrikeTooltip =>
        "Time to draw the paths and average the payoffs at seven strikes, divided by seven; measured on this device.";

    /// <summary>The note line, once, directly under the four timing readouts (doc 05).</summary>
    public virtual string TimingsNote => "Measured on this device; no speed advantage is guaranteed.";

    // A timing readout's value (the copy's *Value*, DEC-378): 3 significant digits in the largest
    // unit the rounded value is at least 1 of, a no-break space before the unit.

    /// <summary>The significant digits of a timing value.</summary>
    public const int TimingDigits = 3;

    /// <summary>The unit "ns".</summary>
    public virtual string Nanoseconds => "ns";

    /// <summary>The unit "µs" (U+00B5, the micro sign).</summary>
    public virtual string Microseconds => "\u00B5s";

    /// <summary>The unit "ms".</summary>
    public virtual string Milliseconds => "ms";

    /// <summary>The unit "s".</summary>
    public virtual string Seconds => "s";

    /// <summary>The unit "ns" as it is read: "nanoseconds".</summary>
    public virtual string NanosecondsSpoken => "nanoseconds";

    /// <summary>The unit "µs" as it is read: "microseconds".</summary>
    public virtual string MicrosecondsSpoken => "microseconds";

    /// <summary>The unit "ms" as it is read: "milliseconds".</summary>
    public virtual string MillisecondsSpoken => "milliseconds";

    /// <summary>The unit "s" as it is read: "seconds".</summary>
    public virtual string SecondsSpoken => "seconds";

    // The units from the largest down: nanoseconds per unit, the unit, the unit as it is read.
    private (double Scale, string Unit, string Spoken)[] TimingUnits() =>
    [
        (1e9, Seconds, SecondsSpoken),
        (1e6, Milliseconds, MillisecondsSpoken),
        (1e3, Microseconds, MicrosecondsSpoken),
        (1, Nanoseconds, NanosecondsSpoken),
    ];

    /// <summary>
    /// A timing of <paramref name="nanoseconds"/> as its readout writes it: 3 significant digits in
    /// the largest of s, ms, µs and ns in which the rounded value is at least 1 - the unit chosen
    /// after rounding, so 999.7 µs is "1.00 ms" - and ns below 1 ns; a no-break space before the
    /// unit: "123 ns", "1.23 µs", "457 µs", "12.4 ms", "1.50 s".
    /// </summary>
    public virtual string TimingValue(double nanoseconds)
    {
        var (number, unit, _) = ScaledTiming(nanoseconds);
        return number + "\u00A0" + unit;
    }

    /// <summary>
    /// <see cref="TimingValue"/> as assistive technology reads it: the number, a space and the
    /// unit's word, "1.23 microseconds".
    /// </summary>
    public virtual string TimingValueSpoken(double nanoseconds)
    {
        var (number, _, spoken) = ScaledTiming(nanoseconds);
        return number + " " + spoken;
    }

    // The number of a timing in its unit, the unit and its word: the first unit from the largest in
    // which the value, rounded to TimingDigits, is at least 1; else nanoseconds.
    private (string Number, string Unit, string Spoken) ScaledTiming(double nanoseconds)
    {
        foreach (var (scale, unit, spoken) in TimingUnits())
        {
            var value = nanoseconds / scale;
            var number = NumberFormat.Real(value, TimingDigits);
            if (value >= 1 || (NumberFormat.TryParse(number, out var rounded) && rounded >= 1))
            {
                return (number, unit, spoken);
            }
        }

        var (_, last, lastSpoken) = TimingUnits()[^1];
        return (NumberFormat.Real(nanoseconds, TimingDigits), last, lastSpoken);
    }

    /// <summary>
    /// An error value below the floor 1e-12 (node, interpolated, the K* difference), the chart
    /// floor's rule: "&lt; 10⁻¹²".
    /// </summary>
    public const string BelowFloor = "< 10⁻¹²";

    // Undefined readouts (the copy's *Undefined*).

    /// <summary>The Monte Carlo price's reason at 0 paths.</summary>
    public virtual string NeedsOnePath => "Needs at least 1 path.";

    /// <summary>The Monte Carlo standard error's reason below 2 paths.</summary>
    public virtual string NeedsTwoPaths => "Needs at least 2 paths.";

    /// <summary>The reason an FFT price or error has no value.</summary>
    public virtual string NonFiniteGridPriceReason => "A grid price around this strike is not finite.";

    /// <summary>A timing's reason in the browser, unsettled or before the first measurement.</summary>
    public virtual string TimingSettleReason => "Measured when the view settles.";

    /// <summary>A timing's reason in the prerender and without script (ENG-54).</summary>
    public virtual string TimingBrowserReason => "Measured in your browser.";

    /// <summary>
    /// Why a LAB12 value has no value: <c>NeedsAtLeastObservations(1)</c> "Needs at least 1 path.",
    /// <c>NeedsAtLeastObservations(2)</c> "Needs at least 2 paths." and <c>NonFiniteGridPrice</c>
    /// <see cref="NonFiniteGridPriceReason"/>. The copy names no other reason.
    /// </summary>
    public virtual string ForUndefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOnePath,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoPaths,
        NonFiniteGridPrice => NonFiniteGridPriceReason,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    // The grid facts (Lab12GridFacts, a definition list).

    /// <summary>Grid fact "Grid size N".</summary>
    public virtual string GridFactGridSize => "Grid size N";

    /// <summary>Grid fact "Frequency step η".</summary>
    public virtual string GridFactFrequencyStep => "Frequency step η";

    /// <summary>Grid fact "Strike spacing λ = Δk".</summary>
    public virtual string GridFactStrikeSpacing => "Strike spacing λ = Δk";

    /// <summary>The strike spacing's note: "in log strike".</summary>
    public virtual string GridFactStrikeSpacingNote => "in log strike";

    /// <summary>Grid fact "Strike gap at the money", S₀(e^λ − 1).</summary>
    public virtual string GridFactStrikeGap => "Strike gap at the money";

    /// <summary>Grid fact "Strike range".</summary>
    public virtual string GridFactStrikeRange => "Strike range";

    /// <summary>The strike range's value: "{low} to {high}", both formatted by the caller.</summary>
    public virtual string StrikeRange(string low, string high)
    {
        ArgumentNullException.ThrowIfNull(low);
        ArgumentNullException.ThrowIfNull(high);
        return $"{low} to {high}";
    }

    /// <summary>Grid fact "λη = 2π/N".</summary>
    public const string GridFactSpacingProduct = "λη = 2π/N";

    /// <summary>Grid fact "Truncation Nη".</summary>
    public virtual string GridFactTruncation => "Truncation Nη";

    /// <summary>Grid fact "Grid strikes in 0.5–2 × S₀".</summary>
    public virtual string GridFactWindowStrikes => "Grid strikes in 0.5–2 × S₀";

    /// <summary>Grid fact "Quadrature".</summary>
    public virtual string GridFactQuadrature => "Quadrature";

    /// <summary>Grid fact "Interpolation".</summary>
    public virtual string GridFactInterpolation => "Interpolation";

    // The phone strip (under 768 px).

    /// <summary>The strip's node error: "Max node error".</summary>
    public virtual string StripMaxNodeError => "Max node error";

    /// <summary>The strip's K* pair: "At K*: FFT | formula".</summary>
    public virtual string StripKStar => "At K*: FFT | formula";

    /// <summary>The strip's Monte Carlo pair: "MC at S₀ | formula".</summary>
    public virtual string StripMonteCarlo => "MC at S₀ | formula";

    // The shared-model line (FIN-05, question 8): above the stage, after the Q badge.

    /// <summary>
    /// The shared-model line for <paramref name="parameters"/>: "European call price · geometric
    /// Brownian motion, no dividends · S₀ = {s0} · r = {rate} % · σ = {sigma} % · T = {T} {years}",
    /// rate and σ in percent (FIN-02), "year" when T = 1, else "years".
    /// </summary>
    public virtual string SharedModelLine(Lab12Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return "European call price · geometric Brownian motion, no dividends · "
            + $"S₀ = {Plain(parameters.Spot)} · r = {Percent(Lab12.RateId, parameters.Rate)} % · "
            + $"σ = {Percent(Lab12.VolatilityId, parameters.Volatility)} % · "
            + $"T = {Plain(parameters.Maturity)} {(parameters.Maturity == 1 ? "year" : "years")}";
    }

    // The price chart (the stage). The y titles each have a ChartTitleWidths entry.

    /// <summary>The price chart's x-axis label, also the error chart's.</summary>
    public virtual string PriceAxisX => "Strike K";

    /// <summary>The price chart's y-axis label.</summary>
    public virtual string PriceAxisY => "Call price";

    /// <summary>The K* marker's label.</summary>
    public const string KStarMarker = "K*";

    /// <summary>
    /// The node subset's caption, as the stage module fills it: "Showing {0} of {1} grid nodes", {0}
    /// the drawn nodes (layout [2], at most 241) and {1} the grid nodes in the window (DEC-377).
    /// </summary>
    public virtual string NodeSubsetCaptionTemplate => "Showing {0} of {1} grid nodes";

    /// <summary>The node subset's caption for <paramref name="count"/> grid nodes in the window, <paramref name="drawn"/> of them drawn.</summary>
    public virtual string NodeSubsetCaption(long drawn, long count) => Fill(NodeSubsetCaptionTemplate, drawn, count);

    /// <summary>The off-chart caption for two or more nodes: "{0} nodes off the chart".</summary>
    public virtual string OffChartCaptionTemplate => "{0} nodes off the chart";

    /// <summary>The off-chart caption for one node (DEC-376): "1 node off the chart".</summary>
    public virtual string OffChartCaptionOne => "1 node off the chart";

    /// <summary>The off-chart caption for <paramref name="count"/> nodes, singular at 1.</summary>
    public virtual string OffChartCaption(long count) =>
        count == 1 ? OffChartCaptionOne : Fill(OffChartCaptionTemplate, count);

    /// <summary>What joins the captions of one caption row.</summary>
    public const string CaptionSeparator = " · ";

    // The error chart (question 11).

    /// <summary>The error chart's heading (Q badge).</summary>
    public virtual string ErrorHeading => "Error against the analytic price";

    /// <summary>The error chart's x-axis label.</summary>
    public virtual string ErrorAxisX => PriceAxisX;

    /// <summary>The error chart's y-axis label (log scale).</summary>
    public virtual string ErrorAxisY => "Absolute error";

    /// <summary>The accuracy window band's label.</summary>
    public virtual string AccuracyWindowLabel => "accuracy window";

    /// <summary>The floor caption, plural: "{0} grid errors below 10⁻¹² drawn at 10⁻¹²".</summary>
    public virtual string FloorCaptionTemplate => "{0} grid errors below 10⁻¹² drawn at 10⁻¹²";

    /// <summary>The floor caption, singular: "1 grid error below 10⁻¹² drawn at 10⁻¹²".</summary>
    public virtual string FloorCaptionOne => "1 grid error below 10⁻¹² drawn at 10⁻¹²";

    /// <summary>The floor caption for <paramref name="count"/> errors at or below the floor; none at 0.</summary>
    public virtual string? FloorCaption(long count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        return count switch
        {
            0 => null,
            1 => FloorCaptionOne,
            _ => Fill(FloorCaptionTemplate, count),
        };
    }

    // The integrand chart (question 12).

    /// <summary>The integrand chart's heading template (Q badge): "Integrand at K* = {0}".</summary>
    public virtual string IntegrandHeadingTemplate => "Integrand at K* = {0}";

    /// <summary>The integrand chart's heading at <paramref name="strike"/>, in the plain format.</summary>
    public virtual string IntegrandHeading(double strike) =>
        string.Format(CultureInfo.InvariantCulture, IntegrandHeadingTemplate, Plain(strike));

    /// <summary>The integrand chart's x-axis label.</summary>
    public virtual string IntegrandAxisX => "Frequency v";

    /// <summary>The integrand chart's y-axis label.</summary>
    public const string IntegrandAxisY = "Re[e^{−ivk} ψ(v)]";

    /// <summary>The truncation line's label.</summary>
    public const string TruncationLabel = "N·η";

    /// <summary>The end label when the truncation lies beyond the axis: "N·η = {0} →".</summary>
    public const string TruncationBeyondTemplate = "N·η = {0} →";

    /// <summary>The end label for a truncation point <paramref name="truncation"/> beyond the axis.</summary>
    public virtual string TruncationBeyond(double truncation) =>
        string.Format(CultureInfo.InvariantCulture, TruncationBeyondTemplate, Plain(truncation));

    // The text alternatives (the copy's *Accessible names*, *Summary* and *Live announcement*).

    /// <summary>The stage's accessible name.</summary>
    public virtual string StageChartLabel => "Call prices against strike: formula, FFT grid and Monte Carlo";

    /// <summary>The error chart's accessible name.</summary>
    public virtual string ErrorChartLabel => "Absolute errors against the formula on a log scale";

    /// <summary>The integrand chart's accessible name.</summary>
    public virtual string IntegrandChartLabel => "The integrand of the Fourier pricing formula at the chosen strike";

    /// <summary>The canvas's accessible name: it draws the three charts.</summary>
    public virtual string CanvasLabel => "Fourier pricing charts";

    /// <summary>
    /// The summary sentence of the stage (<c>#lab12-summary</c>, A11Y-04) for
    /// <paramref name="parameters"/> with <paramref name="gridStrikes"/> grid strikes in the strike
    /// window, <paramref name="drawnNodes"/> of them drawn, and the largest node error
    /// <paramref name="largestError"/>, formatted by the caller. {drawn} is ", {D} of them drawn"
    /// with D the drawn nodes when more than 241 grid strikes lie in the window - exactly when the
    /// chart model's NodesThinned is set (DEC-376, DEC-377) -, else empty.
    /// </summary>
    public virtual string Summary(Lab12Parameters parameters, long gridStrikes, long drawnNodes, string largestError)
    {
        ArgumentNullException.ThrowIfNull(largestError);
        return SummaryStart(parameters, gridStrikes, drawnNodes)
            + $"Monte Carlo with {NumberFormat.Prose.Integer(parameters.Paths)} paths at seven strikes. The largest FFT "
            + $"error at grid strikes in the accuracy window is {largestError}.";
    }

    /// <summary>
    /// The summary in the DEC-54 state (above the work-warning level, before the first complete live
    /// frame; DEC-376): as <see cref="Summary"/>, except that the Monte Carlo at seven strikes "is
    /// computed in your browser; shown meanwhile: the formula and the FFT." before the largest error.
    /// </summary>
    public virtual string AboveLevelSummary(Lab12Parameters parameters, long gridStrikes, long drawnNodes, string largestError)
    {
        ArgumentNullException.ThrowIfNull(largestError);
        return SummaryStart(parameters, gridStrikes, drawnNodes)
            + $"Monte Carlo with {NumberFormat.Prose.Integer(parameters.Paths)} paths at seven strikes is computed in your "
            + "browser; shown meanwhile: the formula and the FFT. The largest FFT error at grid strikes in the accuracy "
            + $"window is {largestError}.";
    }

    /// <summary>
    /// The readouts' polite announcement (A11Y-06), from final values only, no timings: "Max error
    /// at grid strikes {e}. At K* = {K}, FFT {f} against the formula {c}. Monte Carlo at S₀ {m} ±
    /// {h}.", the values formatted by the caller (an undefined one as its reason).
    /// </summary>
    public virtual string Announcement(
        string largestError, double strike, string fft, string formula, string monteCarlo, string halfWidth)
    {
        ArgumentNullException.ThrowIfNull(largestError);
        ArgumentNullException.ThrowIfNull(fft);
        ArgumentNullException.ThrowIfNull(formula);
        ArgumentNullException.ThrowIfNull(monteCarlo);
        ArgumentNullException.ThrowIfNull(halfWidth);
        return $"Max error at grid strikes {largestError}. At K* = {Plain(strike)}, FFT {fft} against the formula "
            + $"{formula}. Monte Carlo at S₀ {monteCarlo} ± {halfWidth}.";
    }

    // The legend: one group per chart.

    /// <summary>The legend group of the price chart.</summary>
    public virtual string LegendPricesGroup => "Prices";

    /// <summary>The analytic curve, the stage's label too (one string, C3).</summary>
    public virtual string LegendFormula => "Black–Scholes formula (dashed)";

    /// <summary>The FFT nodes.</summary>
    public virtual string LegendNodes => "FFT grid strikes (dots)";

    /// <summary>The Monte Carlo marks.</summary>
    public virtual string LegendMonteCarlo => "Monte Carlo ± 1.96 SE (diamonds)";

    /// <summary>The K* marker.</summary>
    public virtual string LegendKStar => "K* (dashed line)";

    /// <summary>The legend group of the error chart.</summary>
    public virtual string LegendErrorGroup => "Error";

    /// <summary>The node errors.</summary>
    public virtual string LegendNodeErrors => "FFT at grid strikes (dots)";

    /// <summary>The interpolated error.</summary>
    public virtual string LegendInterpolatedError => "FFT interpolated (line)";

    /// <summary>The Monte Carlo standard errors.</summary>
    public virtual string LegendMonteCarloStandardError => "Monte Carlo standard error (diamonds)";

    /// <summary>The accuracy window band.</summary>
    public virtual string LegendAccuracyWindow => "Accuracy window (shaded)";

    /// <summary>The legend group of the integrand chart.</summary>
    public virtual string LegendIntegrandGroup => "Integrand";

    /// <summary>The integrand line.</summary>
    public virtual string LegendIntegrand => "Re[e^{−ivk} ψ(v)] (dashed)";

    /// <summary>The quadrature nodes.</summary>
    public virtual string LegendGridFrequencies => "Grid frequencies (dots)";

    /// <summary>The truncation line.</summary>
    public virtual string LegendTruncation => "Truncation N·η (line)";

    // A group separator inside a constant of running text (DEC-183): no-break space.
    private const string Nbsp = "\u00A0";

    // The summary up to its Monte Carlo clause.
    private static string SummaryStart(Lab12Parameters parameters, long gridStrikes, long drawnNodes)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(gridStrikes);
        ArgumentOutOfRangeException.ThrowIfNegative(drawnNodes);
        var low = (double)((decimal)Lab12.WindowLow * (decimal)parameters.Spot);
        var high = (double)((decimal)Lab12.WindowHigh * (decimal)parameters.Spot);
        var drawn = gridStrikes > DrawnNodeLimit ? $", {NumberFormat.Prose.Integer(drawnNodes)} of them drawn" : string.Empty;
        return $"Call prices at strikes from {Plain(low)} to {Plain(high)} under geometric Brownian motion (risk-neutral, "
            + $"Q) with S₀ = {Plain(parameters.Spot)}, r = {Percent(Lab12.RateId, parameters.Rate)} %, "
            + $"σ = {Percent(Lab12.VolatilityId, parameters.Volatility)} % and T = {Plain(parameters.Maturity)}: the "
            + $"Black–Scholes formula, {NumberFormat.Prose.Integer(gridStrikes)} FFT grid strikes from a grid of "
            + $"N = {NumberFormat.Prose.Integer(parameters.GridSize)}{drawn}, and ";
    }

    // A rate or volatility stored as a fraction, shown in percent as its control shows it.
    private static string Percent(string parameterId, double fraction) =>
        Plain(Lab12Controls.Spec(parameterId).ToDisplay(fraction));

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    // An input in running text.
    private static string Plain(double value) => NumberFormat.Prose.Plain(value);

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
