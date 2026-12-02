namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// Every word inside a formula's <c>&lt;mtext&gt;</c> that reads as prose (spec Q-060, R5; DEC-444):
/// a connective, a condition or an annotation. A word used as a symbol, function name or subscript
/// (SE, BS, loc, imp, old/new, payoff, vega) is notation and stays literal in <see cref="Formulas"/>.
/// Each word is plain text; <see cref="Formulas"/> escapes it where it inserts it. The class is
/// English; a translation is a subclass that overrides every virtual member (spec Q-059, R11).
/// </summary>
public class FormulaText
{
    /// <summary>The condition's lead in a density or mass: "for a ≤ x ≤ b".</summary>
    public virtual string For => "for";

    /// <summary>The last case of a piecewise formula: "0 otherwise".</summary>
    public virtual string Otherwise => "otherwise";

    /// <summary>The frequency y-axis' quantity: "frequency = count / k".</summary>
    public virtual string Frequency => "frequency";

    /// <summary>The density y-axis' quantity: "density = count / (k × bin width)".</summary>
    public virtual string Density => "density";

    /// <summary>The number of observations in a bar, in the y-axis formulas.</summary>
    public virtual string Count => "count";

    /// <summary>The width of one bar, in the density y-axis formula.</summary>
    public virtual string BinWidth => "bin width";

    /// <summary>The lead of LAB03's skewness formula: "skewness of Z = γ₁/√n".</summary>
    public virtual string SkewnessOf => "skewness of";

    /// <summary>The lead of LAB03's excess kurtosis formula: "excess kurtosis of Z = γ₂/n".</summary>
    public virtual string ExcessKurtosisOf => "excess kurtosis of";

    /// <summary>The label of LAB04's Student t quantile, with its colon: "Student t: q = t₁₋α/₂,ₙ₋₁".</summary>
    public virtual string StudentT => "Student t:";

    /// <summary>The label of LAB04's naive z quantile, with its colon: "Naive z: q = z₁₋α/₂".</summary>
    public virtual string NaiveZ => "Naive z:";

    /// <summary>The lead of a quantile's coverage: "coverage 1 − α".</summary>
    public virtual string Coverage => "coverage";

    /// <summary>The interval's width inside LAB04's E[width].</summary>
    public virtual string Width => "width";

    /// <summary>LAB05's decision and level: "reject H₀ when ...", "P(reject | H₀) = α".</summary>
    public virtual string Reject => "reject";

    /// <summary>The condition of LAB05's decision: "reject H₀ when |Z| &gt; z".</summary>
    public virtual string When => "when";

    /// <summary>LAB05's power function: "power(μ)".</summary>
    public virtual string Power => "power";

    /// <summary>The start of LAB05's family rate: "P(at least one of m tests rejects | H₀)".</summary>
    public virtual string AtLeastOneOf => "at least one of";

    /// <summary>The end of LAB05's family rate, after m: "tests rejects".</summary>
    public virtual string TestsRejects => "tests rejects";

    /// <summary>The condition of LAB06's step: "+1 with probability p".</summary>
    public virtual string WithProbability => "with probability";

    /// <summary>The hits in LAB07's hit-or-miss estimate: "π̂ = 4 · hits / k".</summary>
    public virtual string Hits => "hits";

    /// <summary>The annotation of LAB07's hit-or-miss formulas, shown in parentheses.</summary>
    public virtual string HitOrMiss => "hit or miss";

    /// <summary>The annotation of LAB07's mean-value formulas, shown in parentheses.</summary>
    public virtual string MeanValue => "mean value";

    /// <summary>The annotation of LAB08's geometric Brownian motion, shown in parentheses.</summary>
    public virtual string Gbm => "GBM";

    /// <summary>The annotation of LAB09's R² formula, which is the theory's, shown in parentheses.</summary>
    public virtual string Theory => "theory";

    /// <summary>LAB10's Monte Carlo estimate: "estimate = e^(−rT) · (1/n) Σ payoffᵢ".</summary>
    public virtual string Estimate => "estimate";

    /// <summary>LAB14's leverage of the extra point: "leverage = 1/n + (xₒ − x̄)²/∑ᵢ(xᵢ − x̄)²", never h.</summary>
    public virtual string Leverage => "leverage";
}
