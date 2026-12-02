using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// LAB05's UI strings (spec Q-020, "LAB05 copy"; DEC-120, DEC-121), verbatim: the page's title and
/// description, the explanation blocks, parameter labels and symbols, the α helper line, presets,
/// Try this, readouts with their tooltips, the phone strip, the announcement and the summary, the
/// accessible names, the legend, axes and chart headings, the canvas words, the undefined reasons,
/// the product-limit messages, the work warning, the texts above the work-warning level (DEC-54)
/// and the stage tag. Its formulas are in <see cref="Formulas.Lab05Theory"/>; strings every lab
/// shares are in <see cref="LabText"/>; the card's strings are in <see cref="CatalogueText"/>.
/// </summary>
public class Lab05Text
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
        "Test a hypothesis about a mean on sample after sample, count how often a true hypothesis is rejected anyway, "
        + "and see what the significance level, power and families of tests mean.";

    // The paper section (spec Q-049; DEC-420, DEC-421).

    /// <summary>The work's citation under the essay, plain text, no link (DEC-418).</summary>
    public const string PaperCitation =
        "J. Neyman, E. S. Pearson, \"On the problem of the most efficient tests of statistical hypotheses\", "
        + "Philosophical Transactions of the Royal Society of London A 231, 1933.";

    /// <summary>
    /// The paper section's essay (spec Q-049, E1; DEC-419, DEC-423), one paragraph each. Declared above
    /// <see cref="Paper"/>, which reads it: static initializers run in textual order.
    /// </summary>
    public virtual IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Tests of significance, as Ronald Fisher set them out in his 1925 book for research workers, asked one "
        + "question: would the data be surprising if a hypothesis were true? A small enough probability counted "
        + "against the hypothesis. But a test built only that way says nothing about what happens when the "
        + "hypothesis is false, and different tests of the same hypothesis could disagree, with no rule for "
        + "choosing among them, other than a statistician's sense of what was reasonable.",
        "Jerzy Neyman and Egon Pearson, the son of Karl Pearson, worked on an answer from the late 1920s, by "
        + "letter and in visits between Warsaw and London. In their 1933 paper a test can err in two ways: "
        + "rejecting a true hypothesis, whose rate the significance level fixes in advance, and keeping a false "
        + "one. The power of a test is its chance of rejecting when a stated alternative is true. Their lemma shows "
        + "which test has the greatest power at a given significance level, by comparing how likely the data are "
        + "under each hypothesis.",
        "Their framework became the basis for planning experiments, from choosing a sample large enough for the "
        + "power wanted to clinical trials that fix both error rates before they begin. Fisher rejected it, and the "
        + "dispute between the two views lasted for decades; textbooks today often blend them. The lab runs many "
        + "tests of the same hypothesis, so the share of false rejections can be seen matching the significance "
        + "level when there is no effect, and the power can be seen rising with more data.",
    ];

    /// <summary>
    /// LAB05's paper section: the year 1933, the essay and Neyman and Pearson's 1933 paper, cited as plain
    /// text (DEC-418, DEC-421).
    /// </summary>
    public LabPaperEntry Paper => new(1933, PaperParagraphs, PaperCitation);

    // What you see.

    /// <summary>The "What you see" block.</summary>
    public virtual string WhatYouSee =>
        "Each replicate draws n new observations from a normal population N(μ, σ²) and tests the hypothesis H₀: μ = μ₀, "
        + "with σ known. The large chart collects the test statistics Z of all tests so far as bars, against the dashed "
        + "curve N(0, 1) that Z follows when H₀ is true and the dotted curve N(Δ, 1) that it follows at the true μ. The "
        + "shaded tails beyond the critical values ±z₁₋α/₂ are the rejection regions: a test whose Z lands there rejects "
        + "H₀. The power curve below gives the probability of a rejection at every true mean, with the current μ marked "
        + "by its empirical rejection rate. The families chart groups consecutive tests into families of m and fills "
        + "each family that has at least one rejection. Next to the charts, each readout sits beside its theory.";

    // Theory (formulas from Formulas.Lab05Theory between the lead and the paragraphs).

    /// <summary>The lead of the Theory block.</summary>
    public virtual string TheoryLead =>
        "Draw n independent observations from a normal distribution with mean μ and known standard deviation σ, and "
        + "test the hypothesis H₀: μ = μ₀. The statistic Z = √n·(x̄ − μ₀)/σ follows the standard normal N(0, 1) when "
        + "H₀ is true, and N(Δ, 1) with Δ = √n·(μ − μ₀)/σ when it is not. The two-sided test at level α rejects H₀ when "
        + "|Z| > z₁₋α/₂, the critical value; for α = 0.05 that is about 1.96.";

    /// <summary>The Theory paragraph on power, with Cohen's benchmarks.</summary>
    public virtual string TheoryPower =>
        "Power is the probability of rejecting H₀ when it is false. With α fixed it depends on Δ = √n·(μ − μ₀)/σ alone: "
        + "a larger effect, more observations or a smaller σ move N(Δ, 1) further from H₀ and raise it. Cohen's "
        + "benchmarks call an effect d = (μ − μ₀)/σ of 0.2 small, 0.5 medium and 0.8 large; at n = 25 and α = 0.05 "
        + "their power is about 0.17, 0.71 and 0.98. At μ = μ₀ the power curve touches α: there every rejection is a "
        + "false one.";

    /// <summary>The Theory paragraph on one test against a family of tests (LAB05-3).</summary>
    public virtual string TheoryFamilies =>
        "One test and many tests. α is the level of one test: when H₀ is true, a single test rejects it with "
        + "probability α. Run m independent tests of true hypotheses and the probability that at least one of them "
        + "rejects is 1 − (1 − α)ᵐ - about 0.64 for 20 tests at α = 0.05. In a family of tests a false rejection is the "
        + "rule rather than the exception, which is why corrections exist: Bonferroni's, for example, tests each "
        + "hypothesis at α/m.";

    /// <summary>The Theory paragraph on the p-value.</summary>
    public virtual string TheoryPValue =>
        "The p-value of a test, 2·Φ(−|Z|), is the probability, if H₀ were true, of a statistic at least as far from 0 "
        + "as the one observed. The test rejects exactly when p < α. A p-value is not the probability that H₀ is true. "
        + "When H₀ is true, p is equally likely to fall anywhere between 0 and 1, so a p-value below 0.05 turns up in "
        + "about one test in twenty by chance alone.";

    /// <summary>The Theory paragraph on every replicate being a new sample (LAB05-2).</summary>
    public virtual string TheoryNewSample =>
        "Every replicate is a new test on a new sample: its n observations are its own and are never shared with "
        + "another replicate, so the rates count separate experiments. Testing one growing sample again and again until "
        + "it rejects - peeking - is a different procedure, and its false rejection rate is larger than α.";

    /// <summary>The Theory block's paragraphs after the lead and the formulas.</summary>
    public virtual IReadOnlyList<string> Theory => [TheoryPower, TheoryFamilies, TheoryPValue, TheoryNewSample];

    // Caveats.

    /// <summary>The Caveats block, one paragraph each.</summary>
    public virtual IReadOnlyList<string> Caveats { get; } =
    [
        "Rates are long-run shares. With r tests the rejection rate wobbles around its theory by about √(p(1 − p)/r): at "
        + "r = 1 000 and α = 0.05 that is about 0.007, so a run that ends at 0.043 or 0.058 is ordinary. With 50 "
        + "families of 20 the family share wobbles by about 0.07.",
        "Not rejecting H₀ does not show that it is true. The test controls how often a true H₀ is rejected; when its "
        + "power is low it also keeps a false H₀ most of the time.",
        "Changing n extends each replicate's own sample instead of drawing a new one, so the picture moves smoothly. At "
        + "any one n the R tests are independent of one another, but the tests you see at n = 25 and at n = 50 share "
        + "draws and are not independent repetitions of each other.",
        "The chart covers a stated range of Z. Tests beyond it are counted in ◂ below and above ▸ and in every readout, "
        + "not dropped; with a large effect the whole sample can lie beyond the axis, and then nearly every test "
        + "rejects. A bar that crosses a critical value is drawn in both colours, split at the line; the counts come "
        + "from each test's own decision.",
        "Only complete families count. With r tests and family size m there are ⌊r/m⌋ complete families; the tests "
        + "after the last of them form an incomplete family, shown dashed and left out of the family share.",
        "μ is known here only so the lab can tell a false rejection from a correct one. In practice you see the result "
        + "of one test and do not know which kind it is.",
    ];

    // Presets (labels only, DEC-102).

    /// <summary>A preset's label, by its Q-018 id.</summary>
    public virtual string PresetLabel(string id) => id switch
    {
        "no-effect" => "No effect",
        "small-effect" => "Small effect (d = 0.2)",
        "medium-effect" => "Medium effect (d = 0.5)",
        "large-effect" => "Large effect (d = 0.8)",
        _ => throw Unknown(nameof(id), id),
    };

    // Try this, in DEC-103's order.

    /// <summary>The title of a Try-this experiment, by its Q-018 id.</summary>
    public virtual string TryThisTitle(string id) => id switch
    {
        "try-false-rejections" => "No effect, some rejections",
        "try-family-of-20" => "A family of 20 tests",
        "try-small-effect" => "A small effect is easy to miss",
        "try-grow-n" => "More data, more power",
        "try-alpha-tradeoff" => "A stricter α costs power",
        _ => throw Unknown(nameof(id), id),
    };

    /// <summary>What to watch for in a Try-this experiment, by its Q-018 id.</summary>
    public virtual string TryThisText(string id) => id switch
    {
        "try-false-rejections" =>
            "Here μ = μ₀, so H₀ is true and every rejection is a false one. About 5 % of the 1 000 tests land beyond the "
            + "critical values ±1.96, and the false rejection rate settles near α = 0.05. That is what α promises: how "
            + "often a true H₀ is rejected - not the chance that a given rejection is wrong.",
        "try-family-of-20" =>
            "Still no effect, now 2 000 tests in 100 families of 20. Each test rejects with probability 0.05, but a "
            + "family has at least one false rejection with probability 1 − 0.95²⁰, about 0.64. Watch the family share "
            + "settle near 0.64 while the rate per test stays near 0.05. Then drag Family size m: at m = 1 the two "
            + "agree, and at m = 100 the theory is about 0.99.",
        "try-small-effect" =>
            "Now μ = 0.2, a small effect (d = 0.2), with 25 observations per test. The dotted curve sits only one unit "
            + "right of H₀, and the power is about 0.17: most tests miss an effect that is really there. A result that "
            + "is not significant is not evidence of no effect.",
        "try-grow-n" =>
            "The same small effect with 500 tests. Drag Observations per replicate n slowly from 25 up to 200. "
            + "Δ = √n·(μ − μ₀)/σ grows, the dotted curve moves away from H₀, the power curve narrows, and the power "
            + "climbs from about 0.17 to about 0.81. Under H₀ the false rejection rate would stay at α at every n.",
        "try-alpha-tradeoff" =>
            "A medium effect (μ = 0.5, d = 0.5) with n = 25 has power about 0.71 at α = 0.05. Drag Significance level α "
            + "down to 0.01: the critical values move out from ±1.96 to ±2.58 and the power falls to about 0.47. Then "
            + "set True mean μ to 0, equal to μ₀: every rejection is now false, and the rate follows α.",
        _ => throw Unknown(nameof(id), id),
    };

    // Parameters.

    /// <summary>A parameter's panel label, by its Q-018 id; also the label a rejected link key names.</summary>
    public virtual string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab05.Mu0Id => "Hypothesised mean μ₀",
        Lab05.MuId => "True mean μ",
        Lab05.SigmaId => "Known std. deviation σ",
        Lab05.ObservationsId => "Observations per replicate n",
        Lab05.AlphaId => "Significance level α",
        Lab05.ReplicatesId => "Replicates R",
        Lab05.FamilySizeId => "Family size m",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// <see cref="ParameterLabel"/> split before its trailing symbol - "Significance level α" is
    /// ("Significance level", "α") - so the markup can keep the symbol's case under a label whose
    /// case a token changes (spec Q-008). Every LAB05 label ends in its symbol.
    /// </summary>
    public (string Name, string Symbol) ParameterLabelParts(string parameterId)
    {
        var label = ParameterLabel(parameterId);
        var symbol = ParameterSymbol(parameterId);
        return (label[..^(symbol.Length + 1)], symbol);
    }

    /// <summary>A parameter's symbol, by its Q-018 id, as an input message names it.</summary>
    public virtual string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab05.Mu0Id => "μ₀",
        Lab05.MuId => "μ",
        Lab05.SigmaId => "σ",
        Lab05.ObservationsId => "n",
        Lab05.AlphaId => "α",
        Lab05.ReplicatesId => "R",
        Lab05.FamilySizeId => "m",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// The label of a rejected link key (ENG-42), as LAB03's: <c>s</c> "Seed", <c>t</c> "Progress",
    /// <c>v</c> "Engine version"; a parameter key names the panel label of <paramref name="parameterId"/>.
    /// </summary>
    public string RejectedKeyLabel(string key, string? parameterId) => key switch
    {
        _ when parameterId is not null => ParameterLabel(parameterId),
        _ => throw Unknown(nameof(key), key),
    };

    /// <summary>
    /// The muted helper line under Significance level α (rule 4, DEC-119): "Reject H₀ when
    /// |Z| &gt; 1.960", the critical value <paramref name="criticalValue"/> to 4 significant digits.
    /// </summary>
    public virtual string AlphaHelper(double criticalValue) => $"Reject H₀ when |Z| > {NumberFormat.Prose.Real(criticalValue)}";

    // The product limit (DEC-59, DEC-119): a typed n or R that breaks n × R <= Lab05.WorkLimit.

    /// <summary>
    /// The message for a typed n above the product limit at <paramref name="replicates"/> (R):
    /// "n × R must be at most 2 000 000: with R = 10 000, n can be at most 200."
    /// </summary>
    public virtual string ObservationsLimitMessage(long replicates, long max) =>
        $"n × R must be at most {NumberFormat.Prose.Integer(Lab05.WorkLimit)}: with R = {NumberFormat.Prose.Integer(replicates)}, "
        + $"n can be at most {NumberFormat.Prose.Integer(max)}.";

    /// <summary>
    /// The message for a typed R above the product limit at <paramref name="observations"/> (n):
    /// "n × R must be at most 2 000 000: with n = 500, R can be at most 4 000."
    /// </summary>
    public virtual string ReplicatesLimitMessage(long observations, long max) =>
        $"n × R must be at most {NumberFormat.Prose.Integer(Lab05.WorkLimit)}: with n = {NumberFormat.Prose.Integer(observations)}, "
        + $"R can be at most {NumberFormat.Prose.Integer(max)}.";

    /// <summary>
    /// The product-limit message for a typed <paramref name="parameterId"/> (<c>n</c> or
    /// <c>reps</c>), naming <paramref name="otherSize"/>, the other size's current value, and
    /// <paramref name="max"/>, the largest value the typed one may take.
    /// </summary>
    public virtual string ProductLimitMessage(string parameterId, long otherSize, long max) => parameterId switch
    {
        Lab05.ObservationsId => ObservationsLimitMessage(otherSize, max),
        Lab05.ReplicatesId => ReplicatesLimitMessage(otherSize, max),
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    // The work warning (ENG-63, DEC-49).

    /// <summary>
    /// The work-warning line for <paramref name="observations"/> (n) and <paramref name="replicates"/>
    /// (R): "n × R = 500 000 draws", "n × R = 2.0 M draws", with "×" U+00D7.
    /// </summary>
    public virtual string WorkWarning(long observations, long replicates)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(observations);
        ArgumentOutOfRangeException.ThrowIfNegative(replicates);
        return $"n × R = {NumberFormat.Prose.WorkTotal(observations * replicates)} draws";
    }

    // Undefined readouts (DEC-120).

    /// <summary>The reason an empirical readout has no value below 1 replicate.</summary>
    public virtual string NeedsOneReplicate => "Needs at least 1 replicate.";

    /// <summary>The family share's reason at m = 1 and no replicate.</summary>
    public virtual string NeedsOneReplicateForAFamily => "Needs at least 1 replicate for one family.";

    /// <summary>
    /// Why the rejection rate or the latest p-value has no value: "Needs at least 1 replicate." -
    /// the only reason they report.
    /// </summary>
    public virtual string Undefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOneReplicate,
        NeedsAtLeastObservations needs => $"Needs at least {NumberFormat.Prose.Integer(needs.Count)} replicates.",
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <summary>
    /// Why the family share has no value while no family is complete: "Needs at least 20
    /// replicates for one family.", and at m = 1 "Needs at least 1 replicate for one family.".
    /// </summary>
    public virtual string FamilyUndefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOneReplicateForAFamily,
        NeedsAtLeastObservations needs => $"Needs at least {NumberFormat.Prose.Integer(needs.Count)} replicates for one family.",
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    // Readouts: names and tooltips (DEC-104, DEC-120).

    /// <summary>Readout "Replicates".</summary>
    public virtual string Replicates => "Replicates";

    /// <summary>Tooltip of "Replicates".</summary>
    public virtual string ReplicatesTooltip =>
        "Tests computed so far, out of R. Each replicate draws n new observations and runs one test.";

    /// <summary>The progress readout with its unit: "120 / 1 000 replicates", "1 / 1 replicate".</summary>
    public virtual string ReplicatesProgress(long r, long total) =>
        NumberFormat.Progress(r, total) + (total == 1 ? " replicate" : " replicates");

    /// <summary>Readout "False rejection rate", when μ = μ₀.</summary>
    public virtual string FalseRejectionRate => "False rejection rate";

    /// <summary>Tooltip of "False rejection rate".</summary>
    public virtual string FalseRejectionRateTooltip =>
        "Share of the completed tests that reject H₀ although it is true.";

    /// <summary>Readout "Empirical power", when μ ≠ μ₀.</summary>
    public virtual string EmpiricalPower => "Empirical power";

    /// <summary>Tooltip of "Empirical power".</summary>
    public virtual string EmpiricalPowerTooltip =>
        "Share of the completed tests that reject H₀. Here H₀ is false, so every rejection is correct.";

    /// <summary>The rejection-rate readout's name: "False rejection rate" under H₀, else "Empirical power".</summary>
    public virtual string RejectionRateName(bool isNullTrue) => isNullTrue ? FalseRejectionRate : EmpiricalPower;

    /// <summary>The rejection-rate readout's tooltip, following <see cref="RejectionRateName"/>.</summary>
    public virtual string RejectionRateTooltip(bool isNullTrue) =>
        isNullTrue ? FalseRejectionRateTooltip : EmpiricalPowerTooltip;

    /// <summary>The rejection-rate readout's second line: "48 / 1 000 rejected".</summary>
    public virtual string RejectionCounts(long rejections, long completed) =>
        NumberFormat.Progress(rejections, completed) + " rejected";

    /// <summary>The theory of the false rejection rate, "α".</summary>
    public const string Alpha = "α";

    /// <summary>Tooltip of "α".</summary>
    public virtual string AlphaTooltip => "The significance level: the probability that one test rejects a true H₀.";

    /// <summary>The theory of the empirical power, "Power".</summary>
    public virtual string Power => "Power";

    /// <summary>Tooltip of "Power".</summary>
    public virtual string PowerTooltip =>
        "The probability that one test rejects H₀ at the true μ: Φ(−z₁₋α/₂ + Δ) + Φ(−z₁₋α/₂ − Δ).";

    /// <summary>The rejection rate's theory: "α" under H₀, else "Power".</summary>
    public virtual string RejectionTheoryName(bool isNullTrue) => isNullTrue ? Alpha : Power;

    /// <summary>The rejection rate's theory tooltip, following <see cref="RejectionTheoryName"/>.</summary>
    public virtual string RejectionTheoryTooltip(bool isNullTrue) => isNullTrue ? AlphaTooltip : PowerTooltip;

    /// <summary>Readout "Families with a false rejection", when μ = μ₀.</summary>
    public virtual string FamiliesWithFalseRejection => "Families with a false rejection";

    /// <summary>Tooltip of "Families with a false rejection".</summary>
    public virtual string FamiliesWithFalseRejectionTooltip =>
        "Share of the complete families of m consecutive tests in which at least one test rejects the true H₀. A "
        + "trailing family with fewer than m tests is not counted.";

    /// <summary>Readout "Families with at least one rejection", when μ ≠ μ₀.</summary>
    public virtual string FamiliesWithRejection => "Families with at least one rejection";

    /// <summary>Tooltip of "Families with at least one rejection".</summary>
    public virtual string FamiliesWithRejectionTooltip =>
        "Share of the complete families of m consecutive tests with at least one rejection. A trailing family with "
        + "fewer than m tests is not counted.";

    /// <summary>The family-share readout's name, following <see cref="RejectionRateName"/>.</summary>
    public virtual string FamilyRateName(bool isNullTrue) => isNullTrue ? FamiliesWithFalseRejection : FamiliesWithRejection;

    /// <summary>The family-share readout's tooltip, following <see cref="FamilyRateName"/>.</summary>
    public virtual string FamilyRateTooltip(bool isNullTrue) =>
        isNullTrue ? FamiliesWithFalseRejectionTooltip : FamiliesWithRejectionTooltip;

    /// <summary>The family-share readout's second line: "31 / 50 families".</summary>
    public virtual string FamilyCounts(long familyRejections, long completeBlocks) =>
        NumberFormat.Progress(familyRejections, completeBlocks) + " families";

    /// <summary>The theory of the family share under H₀, "1 − (1 − α)ᵐ".</summary>
    public const string ExpectedFamilyRateNull = "1 − (1 − α)ᵐ";

    /// <summary>Tooltip of "1 − (1 − α)ᵐ".</summary>
    public virtual string ExpectedFamilyRateNullTooltip =>
        "The probability that at least one of m independent tests rejects, each with probability α.";

    /// <summary>The theory of the family share off H₀, "1 − (1 − power)ᵐ".</summary>
    public virtual string ExpectedFamilyRatePower => "1 − (1 − power)ᵐ";

    /// <summary>Tooltip of "1 − (1 − power)ᵐ".</summary>
    public virtual string ExpectedFamilyRatePowerTooltip =>
        "The probability that at least one of m independent tests rejects, each with probability equal to the power.";

    /// <summary>The family share's theory, following <see cref="FamilyRateName"/>.</summary>
    public virtual string FamilyTheoryName(bool isNullTrue) => isNullTrue ? ExpectedFamilyRateNull : ExpectedFamilyRatePower;

    /// <summary>The family share's theory tooltip, following <see cref="FamilyTheoryName"/>.</summary>
    public virtual string FamilyTheoryTooltip(bool isNullTrue) =>
        isNullTrue ? ExpectedFamilyRateNullTooltip : ExpectedFamilyRatePowerTooltip;

    /// <summary>Readout "Latest p-value".</summary>
    public virtual string LatestPValue => "Latest p-value";

    /// <summary>Tooltip of "Latest p-value".</summary>
    public virtual string LatestPValueTooltip =>
        "The p-value of the latest test, 2·Φ(−|Z|). The test rejects H₀ when |Z| > z₁₋α/₂, that is when p < α. Values "
        + "below 10⁻⁹⁹ show as < 1e−99.";

    /// <summary>The latest p-value's second line when the latest test rejects.</summary>
    public virtual string Rejected => "Rejected";

    /// <summary>The latest p-value's second line when the latest test does not reject.</summary>
    public virtual string NotRejected => "Not rejected";

    /// <summary>The latest p-value's second line from the latest test's Rejected flag (R3), never from p &lt; α.</summary>
    public virtual string Decision(bool rejected) => rejected ? Rejected : NotRejected;

    /// <summary>The smallest p-value a readout shows as a number (DEC-120).</summary>
    public const double PValueFloor = 1e-99;

    /// <summary>What a p-value below <see cref="PValueFloor"/> shows: "&lt; 1e−99".</summary>
    public const string BelowPValueFloor = "< 1e−99";

    /// <summary>
    /// A p-value as the readout shows it: 4 significant digits, or "&lt; 1e−99" below
    /// <see cref="PValueFloor"/>.
    /// </summary>
    public virtual string PValue(double p) => p < PValueFloor ? BelowPValueFloor : NumberFormat.Real(p);

    /// <summary>
    /// <see cref="PValue"/> as assistive technology reads it: the spoken real, or "less than 1 times
    /// 10 to the power minus 99" below <see cref="PValueFloor"/> (DEC-57: never an "e").
    /// </summary>
    public virtual string PValueSpoken(double p) =>
        p < PValueFloor ? "less than " + NumberFormat.RealSpoken(PValueFloor, Powers, 1) : NumberFormat.RealSpoken(p, Powers);

    /// <summary>
    /// The readouts' polite announcement (A11Y-06), from final values only: "1 000 / 1 000
    /// replicates. False rejection rate 0.04800, 48 / 1 000 rejected, α 0.05000. Families with a
    /// false rejection 0.6200, 31 / 50 families, 1 − (1 − α)ᵐ 0.6415. Latest p-value 0.3711, not
    /// rejected." Off H₀ it names "Empirical power … Power …" and "Families with at least one
    /// rejection … 1 − (1 − power)ᵐ …". An undefined value reads "—" and leaves out its counts
    /// and, for the p-value, its decision; <paramref name="latestRejected"/> is the latest test's
    /// Rejected flag, null when there is none.
    /// </summary>
    public virtual string ReadoutAnnouncement(Lab05Snapshot snapshot, long replicates, bool? latestRejected)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var isNullTrue = theory.IsNullTrue;

        var rateCounts = snapshot.RejectionRate.IsDefined
            ? $", {RejectionCounts(snapshot.Rejections, snapshot.Completed)}"
            : string.Empty;
        var familyCounts = snapshot.FamilyRate.IsDefined
            ? $", {FamilyCounts(snapshot.FamilyRejections, snapshot.CompleteBlocks)}"
            : string.Empty;
        var p = snapshot.LatestPValue.IsDefined ? PValueSpoken(snapshot.LatestPValue.Value) : NumberFormat.Undefined;
        var decision = snapshot.LatestPValue.IsDefined && latestRejected is { } rejected
            ? ", " + Decision(rejected).ToLowerInvariant()
            : string.Empty;

        return $"{ReplicatesProgress(snapshot.Progress, replicates)}. "
            + $"{RejectionRateName(isNullTrue)} {NumberFormat.EstimateSpoken(snapshot.RejectionRate, Powers)}{rateCounts}, "
            + $"{RejectionTheoryName(isNullTrue)} {NumberFormat.RealSpoken(theory.ExpectedRejectionRate, Powers)}. "
            + $"{FamilyRateName(isNullTrue)} {NumberFormat.EstimateSpoken(snapshot.FamilyRate, Powers)}{familyCounts}, "
            + $"{FamilyTheoryName(isNullTrue)} {NumberFormat.RealSpoken(theory.ExpectedFamilyRate, Powers)}. "
            + $"{LatestPValue} {p}{decision}.";
    }

    // The phone strip (under 768 px): Replicates r / R, then the rate pair, then the families pair;
    // the p-value and the count lines stay in the full card.

    /// <summary>The strip's rate pair under H₀: "False rejections | α".</summary>
    public virtual string StripFalseRejections => "False rejections | α";

    /// <summary>The strip's rate pair off H₀: "Power | theory".</summary>
    public virtual string StripPower => "Power | theory";

    /// <summary>The strip's rate pair, following <see cref="RejectionRateName"/>.</summary>
    public virtual string StripRate(bool isNullTrue) => isNullTrue ? StripFalseRejections : StripPower;

    /// <summary>The strip's families pair: "Families | theory" ("—" while no family is complete).</summary>
    public virtual string StripFamilies => "Families | theory";

    // The charts' text alternatives (A11Y-05; Accessible names and Summary).

    /// <summary>The stage's accessible name.</summary>
    public virtual string StageChartLabel =>
        "Histogram of the test statistics Z with the null and true distributions and the rejection regions";

    /// <summary>The power curve's accessible name.</summary>
    public virtual string PowerChartLabel =>
        "Power curve: the probability of a rejection at each true mean μ, with the empirical rate at the current μ";

    /// <summary>The families chart's accessible name.</summary>
    public virtual string FamiliesChartLabel => "Families of m consecutive tests, filled when at least one test rejects";

    /// <summary>The canvas's accessible name: it draws all three charts.</summary>
    public virtual string CanvasLabel => "Test statistics, the power curve and families of tests";

    /// <summary>
    /// The summary sentence of the stage (<c>#lab05-summary</c>, A11Y-04) at <paramref name="r"/>
    /// completed tests of <paramref name="parameters"/>, with <paramref name="rejections"/> of them
    /// rejecting H₀, <paramref name="blocks"/> complete families and <paramref name="familyRejections"/>
    /// of those with at least one rejection; {r} / {R} by <see cref="NumberFormat.Prose.Progress"/>, real
    /// values to 4 significant digits. Under H₀ the dotted curve is not named; with no complete
    /// family the last clause says so; at r = 0 the "No tests yet" sentence. When the chart's
    /// <see cref="Labs.Lab05ChartModel.TrueLabelBeyond"/> (<paramref name="trueLabelBeyond"/>) is not 0,
    /// the curves add "the true distribution lies beyond the axis at Δ = {Δ}" (spec Q-045, L5a(b)).
    /// </summary>
    public virtual string ChartSummary(
        long r, Lab05Parameters parameters, Lab05Theory theory, long rejections, long blocks, long familyRejections,
        int trueLabelBeyond = 0)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(theory);
        var progress = NumberFormat.Prose.Progress(r, parameters.Replicates);
        var mu0 = NumberFormat.Prose.Real(parameters.Mu0);
        var alpha = NumberFormat.Prose.Real(parameters.Alpha);
        var n = NumberFormat.Prose.Integer(parameters.Observations);
        var sigma = NumberFormat.Prose.Real(parameters.Sigma);
        var mu = NumberFormat.Prose.Real(parameters.Mu);
        var delta = NumberFormat.Prose.Real(theory.Delta);
        var c = NumberFormat.Prose.Real(theory.CriticalValue);
        var m = NumberFormat.Prose.Integer(parameters.FamilySize);
        var beyond = trueLabelBeyond != 0 ? $" (the true distribution lies beyond the axis at Δ = {delta})" : string.Empty;

        if (r < 1)
        {
            return $"No tests yet: {progress} tests of H₀: μ = {mu0} at level α = {alpha}, each on {n} draws with σ = "
                + $"{sigma} known, while the true mean is {mu}. The curves N(0, 1) and N(Δ, 1) with Δ = {delta}{beyond}, and the "
                + $"rejection regions beyond ±{c}; below, the power curve and families of {m} tests.";
        }

        var trueCurve = theory.IsNullTrue
            ? "which Z follows here, since H₀ is true"
            : $"and the dotted curve N(Δ, 1) with Δ = {delta}{beyond}";
        var families = blocks < 1
            ? $"and no complete family of {m} tests yet"
            : $"and {NumberFormat.Prose.Integer(blocks)} complete families of {m} tests, {NumberFormat.Prose.Integer(familyRejections)} "
                + "of them with at least one rejection";
        return $"{progress} tests of H₀: μ = {mu0} at level α = {alpha}, each on {n} new draws with σ = {sigma} known, "
            + $"while the true mean is {mu}. Their statistics Z as bars, against the dashed curve N(0, 1) {trueCurve}, "
            + $"and the rejection regions beyond ±{c} shaded; {NumberFormat.Prose.Integer(rejections)} of {NumberFormat.Prose.Integer(r)} "
            + $"reject H₀. Below, the power curve with the empirical rate at μ, {families}.";
    }

    /// <summary>
    /// The summary sentence of the stage in the DEC-54 state (above the work-warning level, before
    /// the first complete live frame), at any <paramref name="r"/>, 0 included: {r} / {R} as the
    /// Replicates readout shows it, α and the critical value to 4 significant digits.
    /// </summary>
    public virtual string AboveLevelSummary(long r, Lab05Parameters parameters, Lab05Theory theory)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(theory);
        return $"Too many draws to compute in advance: {NumberFormat.Prose.Progress(r, parameters.Replicates)} tests, each on "
            + $"{NumberFormat.Prose.Integer(parameters.Observations)} draws at level α = {NumberFormat.Prose.Real(parameters.Alpha)}, "
            + "are computed in your browser. Shown meanwhile: the curves N(0, 1) and N(Δ, 1) with the rejection regions "
            + $"beyond ±{NumberFormat.Prose.Real(theory.CriticalValue)}, and the power curve.";
    }

    // Legend (DEC-115): one, after all three charts, in three groups in chart order.

    /// <summary>The legend group of the test-statistic chart.</summary>
    public virtual string LegendTestStatisticGroup => "Test statistic";

    /// <summary>The test-statistic chart: the bars.</summary>
    public virtual string LegendBars => "Tests by their Z (filled bars)";

    /// <summary>The test-statistic chart: the part of a bar beyond a critical value.</summary>
    public virtual string LegendRejectedPart => "Part of a bar beyond a critical value (rose)";

    /// <summary>The test-statistic chart: the H₀ curve.</summary>
    public virtual string LegendNullCurve => "Z under H₀, N(0, 1) (dashed)";

    /// <summary>The test-statistic chart: the true curve.</summary>
    public virtual string LegendTrueCurve => "Z at the true μ, N(Δ, 1) (dotted)";

    /// <summary>The test-statistic chart: the rejection regions.</summary>
    public virtual string LegendRegion => "Rejection region, area α under H₀ (shaded)";

    /// <summary>The test-statistic chart: the critical values.</summary>
    public virtual string LegendCriticalValues => "Critical values ±z₁₋α/₂ (thin lines)";

    /// <summary>The test-statistic chart: the latest test.</summary>
    public virtual string LegendLatest => "Latest test (triangle)";

    /// <summary>The legend group of the power curve.</summary>
    public virtual string LegendPowerGroup => "Power curve";

    /// <summary>The power curve: the curve.</summary>
    public virtual string LegendPowerCurve => "Power at each true μ (dashed)";

    /// <summary>The power curve: the ring.</summary>
    public virtual string LegendPowerRing => "Power at the current μ (ring)";

    /// <summary>The power curve: the dot.</summary>
    public virtual string LegendEmpiricalDot => "Empirical rejection rate at the current μ (filled dot)";

    /// <summary>The power curve: the α line.</summary>
    public virtual string LegendAlphaLine => "α (thin line)";

    /// <summary>The power curve: a chevron.</summary>
    public virtual string LegendChevron => "μ beyond the chart (arrow)";

    /// <summary>The legend group of the families chart.</summary>
    public virtual string LegendFamiliesGroup => "Families";

    /// <summary>The families chart: a filled tile.</summary>
    public virtual string LegendFamilyRejected => "Family with at least one rejection (filled)";

    /// <summary>The families chart: an outlined tile.</summary>
    public virtual string LegendFamilyNotRejected => "Family with no rejection (outline)";

    /// <summary>The families chart: the dashed tile.</summary>
    public virtual string LegendFamilyIncomplete => "Incomplete family, not counted (dashed outline)";

    /// <summary>The families chart: the share bar.</summary>
    public virtual string LegendShareBar => "Share of families (bar)";

    /// <summary>The families chart: the theory tick.</summary>
    public virtual string LegendShareTheory => "Theory 1 − (1 − p)ᵐ (dashed tick)";

    /// <summary>The families chart: the per-test rate tick.</summary>
    public virtual string LegendShareRate => "Rate of one test, α or power (thin tick)";

    // Axes and chart headings.

    /// <summary>The stage's x-axis label.</summary>
    public virtual string StageAxisX => "Test statistic Z";

    /// <summary>The stage's y-axis label.</summary>
    public virtual string StageAxisY => "Density";

    /// <summary>The power curve's x-axis label.</summary>
    public virtual string PowerAxisX => "True mean μ";

    /// <summary>The power curve's y-axis label.</summary>
    public virtual string PowerAxisY => "P(reject)";

    /// <summary>The share bar's label.</summary>
    public virtual string ShareBarLabel => "Share of families";

    /// <summary>The power curve's heading.</summary>
    public virtual string PowerHeading => "Power curve";

    /// <summary>The families chart's heading.</summary>
    public virtual string FamiliesHeading => "Families of tests";

    // The canvas words (as LAB04's): the module holds no copy of its own, so the stage passes these
    // as data attributes; the axis titles, headings, caption and tags are above. A template's {0}
    // and {1} are filled by the module; the C# helpers fill them the same way for the SVG.

    /// <summary>The H₀ curve's label.</summary>
    public const string NullLabel = "H₀";

    /// <summary>The H₀ curve's label when H₀ is true (the only curve then).</summary>
    public virtual string NullTrueLabel => "H₀ (true)";

    /// <summary>The true curve's label.</summary>
    public virtual string TrueMuLabel => "true μ";

    /// <summary>
    /// The true curve's label template when Delta is beyond the axis (spec Q-045, L5a(b)): "true: Δ = {0}",
    /// {0} filled with Delta as <see cref="NumberFormat.Prose.Real"/> writes it (the module's proseReal).
    /// </summary>
    public virtual string TrueBeyondTemplate => "true: Δ = {0}";

    /// <summary>The true curve's label when Delta is beyond the axis: "true: Δ = 13.00".</summary>
    public virtual string TrueBeyondLabel(double delta) =>
        TrueBeyondTemplate.Replace("{0}", NumberFormat.Prose.Real(delta), StringComparison.Ordinal);

    /// <summary>The label above each rejection region.</summary>
    public virtual string RejectLabel => "Reject H₀";

    /// <summary>The label of the α line and of the per-test rate tick under H₀.</summary>
    public const string AlphaLabel = "α";

    /// <summary>The label of the per-test rate tick off H₀.</summary>
    public virtual string PowerLabel => "power";

    /// <summary>The share bar's per-test rate tick label: "α" under H₀, else "power".</summary>
    public virtual string RateTickLabel(bool isNullTrue) => isNullTrue ? AlphaLabel : PowerLabel;

    /// <summary>The beyond-axis caption template: "{0} tests beyond the axis".</summary>
    public virtual string BeyondTemplate => "{0} tests beyond the axis";

    /// <summary>The beyond-axis caption for one test.</summary>
    public virtual string BeyondOne => "1 test beyond the axis";

    /// <summary>The beyond-axis caption for <paramref name="beyond"/> tests: "12 tests beyond the axis", "1 test beyond the axis".</summary>
    public virtual string Beyond(long beyond) => beyond == 1 ? BeyondOne : Fill(BeyondTemplate, beyond);

    /// <summary>The below counter template: "◂ {0} below".</summary>
    public virtual string BelowTemplate => "◂ {0} below";

    /// <summary>The below counter: "◂ 3 below".</summary>
    public virtual string Below(long below) => Fill(BelowTemplate, below);

    /// <summary>The above counter template: "above {0} ▸".</summary>
    public virtual string AboveTemplate => "above {0} ▸";

    /// <summary>The above counter: "above 3 ▸".</summary>
    public virtual string Above(long above) => Fill(AboveTemplate, above);

    /// <summary>The families caption template when not every complete family is shown: "Last {0} of {1} families".</summary>
    public virtual string LastFamiliesTemplate => "Last {0} of {1} families";

    /// <summary>The families caption when not every complete family is shown: "Last 100 of 250 families".</summary>
    public virtual string LastFamilies(long shown, long completeBlocks) => Fill(LastFamiliesTemplate, shown, completeBlocks);

    /// <summary>The families caption template when every complete family is shown: "{0} families".</summary>
    public virtual string AllFamiliesTemplate => "{0} families";

    /// <summary>The families caption when every complete family is shown: "50 families".</summary>
    public virtual string AllFamilies(long completeBlocks) => Fill(AllFamiliesTemplate, completeBlocks);

    /// <summary>The no-family caption template when R &lt; m: {0} is R and {1} is m.</summary>
    public virtual string NoFamilyPossibleTemplate =>
        "No complete family: R = {0} replicates are fewer than the family size m = {1}.";

    /// <summary>The no-family caption when R &lt; m (it wins at any r).</summary>
    public virtual string NoFamilyPossible(long replicates, long familySize) =>
        Fill(NoFamilyPossibleTemplate, replicates, familySize);

    /// <summary>The no-family caption template when m &lt;= R and r &lt; m: {0} is m.</summary>
    public virtual string NoFamilyYetTemplate => "No complete family yet: the first completes at replicate {0}.";

    /// <summary>The no-family caption when m &lt;= R and r &lt; m.</summary>
    public virtual string NoFamilyYet(long familySize) => Fill(NoFamilyYetTemplate, familySize);

    // The stage tag (DEC-44, DEC-46), with LAB05's unit: the module fills {0} with the prefix and
    // {1} with the progress, the replicates shown.

    /// <summary>The preview tag at 768 px and up: "Preview: first {0} of {1} replicates".</summary>
    public virtual string PreviewTagWide => "Preview: first {0} of {1} replicates";

    // A canvas template filled as the module fills it, each number by plainProse() (DEC-183).
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
