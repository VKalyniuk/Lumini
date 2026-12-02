using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Microsoft.AspNetCore.Components;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// Every formula the UI shows, each one complete <c>&lt;math&gt;</c> element in MathML Core
/// (spec Q-006), rendered with <see cref="MarkupString"/>. A formula is never written as Razor
/// element markup inside the island: the .NET 10 interactive renderer creates MathML elements in
/// the HTML namespace (aspnetcore PR 64632; re-check on .NET 11). Only these elements are used:
/// math, mrow, mi, mn, mo, msup, msub, msubsup, mfrac, msqrt, mroot, mtext, mspace, munder, mover,
/// munderover, mtable, mtr, mtd. A density or mass is a block formula; a mean or a variance is
/// inline. The prose words inside an mtext come from a <see cref="FormulaText"/> (spec Q-060, R5),
/// so each language's bundle builds its own instance once (<c>QuantText.Formulas</c>).
/// </summary>
public sealed class Formulas
{
    private const string Open = "<math xmlns=\"http://www.w3.org/1998/Math/MathML\" display=\"";

    // Building blocks, as MathML fragments.
    private const string Expectation = "<mi mathvariant=\"normal\">E</mi><mo stretchy=\"false\">[</mo><mi>X</mi><mo stretchy=\"false\">]</mo>";
    private const string Variance = "<mi>Var</mi><mo stretchy=\"false\">[</mo><mi>X</mi><mo stretchy=\"false\">]</mo>";
    private const string FOfX = "<mi>f</mi><mo>(</mo><mi>x</mi><mo>)</mo>";
    private const string PXEqualsX = "<mi>P</mi><mo>(</mo><mi>X</mi><mo>=</mo><mi>x</mi><mo>)</mo>";
    private const string EqualsSign = "<mo>=</mo>";
    private const string Gap = "<mspace width=\"1em\"></mspace>";
    private const string Minus = "<mo>−</mo>";
    private const string TwoToThe52 = "<msup><mn>2</mn><mn>52</mn></msup>";
    private const string XBar = "<mover accent=\"true\"><mi>x</mi><mo>¯</mo></mover>";
    private const string XSubI = "<msub><mi>x</mi><mi>i</mi></msub>";
    private const string SumOverK = "<munderover><mo>∑</mo><mrow><mi>i</mi><mo>=</mo><mn>1</mn></mrow><mi>k</mi></munderover>";
    private const string XBarK = "<msub><mover accent=\"true\"><mi>x</mi><mo>¯</mo></mover><mi>k</mi></msub>";
    private const string Sigma = "<mi>σ</mi>";
    private const string GammaOne = "<msub><mi>γ</mi><mn>1</mn></msub>";
    private const string GammaTwo = "<msub><mi>γ</mi><mn>2</mn></msub>";
    private const string SigmaOverRootK = "<mfrac><mi>σ</mi><msqrt><mi>k</mi></msqrt></mfrac>";
    private const string SumOverN = "<munderover><mo>∑</mo><mrow><mi>i</mi><mo>=</mo><mn>1</mn></mrow><mi>n</mi></munderover>";
    private const string SquaredDeviation =
        "<msup><mrow><mo>(</mo>" + XSubI + "<mo>−</mo>" + XBar + "<mo>)</mo></mrow><mn>2</mn></msup>";
    private const string UnbiasedVariance =
        "<msubsup><mi>s</mi><mrow><mi>n</mi><mo>−</mo><mn>1</mn></mrow><mn>2</mn></msubsup>";
    private const string BiasedVariance = "<msubsup><mi>s</mi><mi>n</mi><mn>2</mn></msubsup>";
    private const string OneMinusHalfAlpha = "<mn>1</mn><mo>−</mo><mi>α</mi><mo>/</mo><mn>2</mn>";
    private const string TQuantile =
        "<msub><mi>t</mi><mrow>" + OneMinusHalfAlpha + "<mo separator=\"true\">,</mo><mi>n</mi><mo>−</mo><mn>1</mn></mrow></msub>";
    private const string ZQuantile = "<msub><mi>z</mi><mrow>" + OneMinusHalfAlpha + "</mrow></msub>";
    private const string C4OfN = "<msub><mi>c</mi><mn>4</mn></msub><mo>(</mo><mi>n</mi><mo>)</mo>";
    private const string Mu0 = "<msub><mi>μ</mi><mn>0</mn></msub>";
    private const string H0 = "<msub><mi mathvariant=\"normal\">H</mi><mn>0</mn></msub>";
    private const string AbsZ = "<mo>|</mo><mi>Z</mi><mo>|</mo>";
    private const string Phi = "<mi mathvariant=\"normal\">Φ</mi>";
    private const string Delta = "<mi mathvariant=\"normal\">Δ</mi>";
    private const string SSubK = "<msub><mi>S</mi><mi>k</mi></msub>";
    private const string ExpectationOfSK = "<mi mathvariant=\"normal\">E</mi><mo stretchy=\"false\">[</mo>" + SSubK + "<mo stretchy=\"false\">]</mo>";
    private const string KTimesDrift = "<mi>k</mi><mo>(</mo><mn>2</mn><mi>p</mi>" + Minus + "<mn>1</mn><mo>)</mo>";
    private const string FourKpq =
        "<mn>4</mn><mi>k</mi><mi>p</mi><mo>(</mo><mn>1</mn>" + Minus + "<mi>p</mi><mo>)</mo>";
    private const string PiHat = "<mover accent=\"true\"><mi>π</mi><mo>^</mo></mover>";
    private const string USubOneSquared = "<msubsup><mi>U</mi><mn>1</mn><mn>2</mn></msubsup>";
    private const string PiOverFour = "<mfrac><mi>π</mi><mn>4</mn></mfrac>";
    private const string S0 = "<msub><mi>S</mi><mn>0</mn></msub>";
    private const string SSubT = "<msub><mi>S</mi><mi>t</mi></msub>";
    private const string WSubT = "<msub><mi>W</mi><mi>t</mi></msub>";
    private const string TSubK = "<msub><mi>t</mi><mi>k</mi></msub>";
    private const string S0PlusNuT = S0 + "<mo>+</mo><mi>ν</mi><mi>t</mi>";
    private const string ExpectationOfST = "<mi mathvariant=\"normal\">E</mi><mo stretchy=\"false\">[</mo>" + SSubT + "<mo stretchy=\"false\">]</mo>";
    private const string BetaHat = "<mover accent=\"true\"><mi>β</mi><mo>^</mo></mover>";
    private const string AlphaHat = "<mover accent=\"true\"><mi>α</mi><mo>^</mo></mover>";
    private const string ResidualSd = "<msub><mi>s</mi><mi>e</mi></msub>";
    private const string ResidualVariance = "<msubsup><mi>s</mi><mi>e</mi><mn>2</mn></msubsup>";
    private const string RiskFree = "<msub><mi>R</mi><mi>f</mi></msub>";
    private const string SumOfSquaredXDeviations =
        "<mo>∑</mo><msup><mrow><mo>(</mo><mi>x</mi>" + Minus + XBar + "<mo>)</mo></mrow><mn>2</mn></msup>";
    private const string SystematicVariance =
        "<msup><mi>β</mi><mn>2</mn></msup><msubsup><mi>s</mi><mi>x</mi><mn>2</mn></msubsup>";
    private const string D1 = "<msub><mi>d</mi><mn>1</mn></msub>";
    private const string D2 = "<msub><mi>d</mi><mn>2</mn></msub>";
    private const string SigmaRootT = Sigma + "<msqrt><mi>T</mi></msqrt>";
    private const string Discount = "<msup><mi>e</mi><mrow>" + Minus + "<mi>r</mi><mi>T</mi></mrow></msup>";
    private const string DiscountedStrike = "<mi>K</mi>" + Discount;
    private const string DeltaNew = "<msub>" + Delta + "<mtext>new</mtext></msub>";
    private const string DeltaOld = "<msub>" + Delta + "<mtext>old</mtext></msub>";
    private const string Sigma0 = "<msub><mi>σ</mi><mn>0</mn></msub>";
    private const string SigmaLoc = "<msub>" + Sigma + "<mtext>loc</mtext></msub>";
    private const string SigmaLocSquared = "<msubsup>" + Sigma + "<mtext>loc</mtext><mn>2</mn></msubsup>";
    private const string TK = "<mo>(</mo><mi>T</mi><mo separator=\"true\">,</mo><mi>K</mi><mo>)</mo>";
    private const string DCdT = "<mfrac><mrow><mi>∂</mi><mi>C</mi></mrow><mrow><mi>∂</mi><mi>T</mi></mrow></mfrac>";
    private const string D2CdK2 =
        "<mfrac><mrow><msup><mi>∂</mi><mn>2</mn></msup><mi>C</mi></mrow>"
        + "<mrow><mi>∂</mi><msup><mi>K</mi><mn>2</mn></msup></mrow></mfrac>";
    private const string DVdt = "<mfrac><mrow><mi>∂</mi><mi>V</mi></mrow><mrow><mi>∂</mi><mi>t</mi></mrow></mfrac>";
    private const string DVdS = "<mfrac><mrow><mi>∂</mi><mi>V</mi></mrow><mrow><mi>∂</mi><mi>S</mi></mrow></mfrac>";
    private const string D2VdS2 =
        "<mfrac><mrow><msup><mi>∂</mi><mn>2</mn></msup><mi>V</mi></mrow>"
        + "<mrow><mi>∂</mi><msup><mi>S</mi><mn>2</mn></msup></mrow></mfrac>";
    private const string MuX = "<msub><mi>μ</mi><mi>x</mi></msub>";
    private const string MuY = "<msub><mi>μ</mi><mi>y</mi></msub>";
    private const string SigmaX = "<msub><mi>σ</mi><mi>x</mi></msub>";
    private const string SigmaY = "<msub><mi>σ</mi><mi>y</mi></msub>";
    private const string RhoSigmaXSigmaY = "<mi>ρ</mi>" + SigmaX + SigmaY;
    private const string YSubI = "<msub><mi>y</mi><mi>i</mi></msub>";
    private const string YBar = "<mover accent=\"true\"><mi>y</mi><mo>¯</mo></mover>";
    private const string Transpose = "<mi mathvariant=\"normal\">T</mi>";
    // A sum over i as msub, not munder: app.css floors an msub script at 0.75rem (spec Q-025, F07).
    private const string SumOverI = "<msub><mo>∑</mo><mi>i</mi></msub>";
    private const string SumOfSquaredXDeviationsOverI =
        SumOverI + "<msup><mrow><mo>(</mo>" + XSubI + "<mo>−</mo>" + XBar + "<mo>)</mo></mrow><mn>2</mn></msup>";
    private const string B0 = "<msub><mi>b</mi><mn>0</mn></msub>";
    private const string B1 = "<msub><mi>b</mi><mn>1</mn></msub>";
    private const string BHat0 = "<msub><mover accent=\"true\"><mi>b</mi><mo>^</mo></mover><mn>0</mn></msub>";
    private const string BHat1 = "<msub><mover accent=\"true\"><mi>b</mi><mo>^</mo></mover><mn>1</mn></msub>";
    private const string C0 = "<msub><mi>c</mi><mn>0</mn></msub>";
    private const string C1 = "<msub><mi>c</mi><mn>1</mn></msub>";

    // LAB15's √v and its two Brownian motions W^S and W^v.
    private const string RootV = "<msqrt><mi>v</mi></msqrt>";
    private const string WSuperS = "<msup><mi>W</mi><mi>S</mi></msup>";
    private const string WSuperV = "<msup><mi>W</mi><mi>v</mi></msup>";

    private readonly FormulaText words;

    // power(μ), LAB05's power function, with its prose word.
    private string PowerOfMu { get; }

    /// <summary>
    /// The formulas with <paramref name="words"/> as their prose words (spec Q-060, R5), each assigned
    /// once, after the building blocks and formulas it is made of.
    /// </summary>
    public Formulas(FormulaText words)
    {
        ArgumentNullException.ThrowIfNull(words);
        this.words = words;

        PowerOfMu = Word(words.Power) + "<mo>(</mo><mi>μ</mi><mo>)</mo>";
        NormalDensity = Block(
            FOfX + EqualsSign
            + "<mfrac><mn>1</mn><mrow><mi>σ</mi><msqrt><mrow><mn>2</mn><mi>π</mi></mrow></msqrt></mrow></mfrac>"
            + "<mo>·</mo><mi>exp</mi><mo>(</mo>" + Minus
            + "<mfrac><msup><mrow><mo>(</mo><mi>x</mi>" + Minus + "<mi>μ</mi><mo>)</mo></mrow><mn>2</mn></msup>"
            + "<mrow><mn>2</mn><msup><mi>σ</mi><mn>2</mn></msup></mrow></mfrac>"
            + "<mo>)</mo>");
        NormalMean = Inline(Expectation + EqualsSign + "<mi>μ</mi>");
        NormalVariance = Inline(Variance + EqualsSign + "<msup><mi>σ</mi><mn>2</mn></msup>");
        UniformDensity = Block(
            FOfX + EqualsSign
            + "<mrow><mo>{</mo><mtable class=\"quant-formula-cases\" displaystyle=\"true\">"
            + "<mtr><mtd><mfrac><mn>1</mn><mrow><mi>b</mi>" + Minus + "<mi>a</mi></mrow></mfrac></mtd>"
            + "<mtd>" + Word(words.For) + "<mspace width=\"0.5em\"></mspace><mi>a</mi><mo>≤</mo><mi>x</mi><mo>≤</mo><mi>b</mi></mtd></mtr>"
            + "<mtr><mtd><mn>0</mn></mtd><mtd>" + Word(words.Otherwise) + "</mtd></mtr>"
            + "</mtable></mrow>");
        UniformMean = Inline(
            Expectation + EqualsSign + "<mfrac><mrow><mi>a</mi><mo>+</mo><mi>b</mi></mrow><mn>2</mn></mfrac>");
        UniformVariance = Inline(
            Variance + EqualsSign
            + "<mfrac><msup><mrow><mo>(</mo><mi>b</mi>" + Minus + "<mi>a</mi><mo>)</mo></mrow><mn>2</mn></msup><mn>12</mn></mfrac>");
        ExponentialDensity = Block(
            FOfX + EqualsSign
            + "<mi>λ</mi><msup><mi>e</mi><mrow>" + Minus + "<mi>λ</mi><mi>x</mi></mrow></msup>"
            + Gap + Word(words.For) + "<mspace width=\"0.5em\"></mspace><mi>x</mi><mo>≥</mo><mn>0</mn>");
        ExponentialMean = Inline(
            Expectation + EqualsSign + "<mfrac><mn>1</mn><mi>λ</mi></mfrac>");
        ExponentialVariance = Inline(
            Variance + EqualsSign + "<mfrac><mn>1</mn><msup><mi>λ</mi><mn>2</mn></msup></mfrac>");
        BinomialMass = Block(
            PXEqualsX + EqualsSign
            + "<mi>C</mi><mo>(</mo><mi>m</mi><mo separator=\"true\">,</mo><mi>x</mi><mo>)</mo>"
            + "<msup><mi>p</mi><mi>x</mi></msup>"
            + "<msup><mrow><mo>(</mo><mn>1</mn>" + Minus + "<mi>p</mi><mo>)</mo></mrow><mrow><mi>m</mi>" + Minus + "<mi>x</mi></mrow></msup>"
            + Gap + Word(words.For) + "<mspace width=\"0.5em\"></mspace>"
            + "<mi>x</mi><mo>=</mo><mn>0</mn><mo separator=\"true\">,</mo><mn>1</mn><mo separator=\"true\">,</mo><mo>…</mo><mo separator=\"true\">,</mo><mi>m</mi>");
        BinomialMean = Inline(Expectation + EqualsSign + "<mi>m</mi><mi>p</mi>");
        BinomialVariance = Inline(
            Variance + EqualsSign + "<mi>m</mi><mi>p</mi><mo>(</mo><mn>1</mn>" + Minus + "<mi>p</mi><mo>)</mo>");
        PoissonMass = Block(
            PXEqualsX + EqualsSign
            + "<mfrac><mrow><msup><mi>e</mi><mrow>" + Minus + "<mi>λ</mi></mrow></msup><msup><mi>λ</mi><mi>x</mi></msup></mrow>"
            + "<mrow><mi>x</mi><mo>!</mo></mrow></mfrac>"
            + Gap + Word(words.For) + "<mspace width=\"0.5em\"></mspace>"
            + "<mi>x</mi><mo>=</mo><mn>0</mn><mo separator=\"true\">,</mo><mn>1</mn><mo separator=\"true\">,</mo><mn>2</mn><mo separator=\"true\">,</mo><mo>…</mo>");
        PoissonMeanAndVariance = Inline(
            Expectation + EqualsSign + Variance + EqualsSign + "<mi>λ</mi>");
        UniformFromBits = Block(
            "<mi>U</mi>" + EqualsSign
            + "<mfrac><mrow><mi>k</mi><mo>+</mo><mfrac><mn>1</mn><mn>2</mn></mfrac></mrow>" + TwoToThe52 + "</mfrac>"
            + "<mo separator=\"true\">,</mo>" + Gap
            + "<mn>0</mn><mo>≤</mo><mi>k</mi><mo>&lt;</mo>" + TwoToThe52);
        NormalTransform = Block(
            "<mi>X</mi>" + EqualsSign + "<mi>μ</mi><mo>+</mo><mi>σ</mi>"
            + "<msup><mi mathvariant=\"normal\">Φ</mi><mrow>" + Minus + "<mn>1</mn></mrow></msup>"
            + "<mo>(</mo><mi>U</mi><mo>)</mo>");
        UniformTransform = Block(
            "<mi>X</mi>" + EqualsSign + "<mi>a</mi><mo>+</mo><mo>(</mo><mi>b</mi>" + Minus + "<mi>a</mi><mo>)</mo><mi>U</mi>");
        ExponentialTransform = Block(
            "<mi>X</mi>" + EqualsSign
            + "<mfrac><mrow>" + Minus + "<mi>ln</mi><mo>(</mo><mn>1</mn>" + Minus + "<mi>U</mi><mo>)</mo></mrow><mi>λ</mi></mfrac>");
        DiscreteInverse = Block(
            "<mi>X</mi>" + EqualsSign
            + "<mi>min</mi><mo>{</mo><mi>x</mi><mo>:</mo><mi>F</mi><mo>(</mo><mi>x</mi><mo>)</mo><mo>≥</mo><mi>U</mi><mo>}</mo>");
        SampleMean = Block(
            XBar + EqualsSign + "<mfrac><mn>1</mn><mi>k</mi></mfrac>" + SumOverK + XSubI);
        SampleVariance = Block(
            "<msup><mi>s</mi><mn>2</mn></msup>" + EqualsSign
            + "<mfrac><mn>1</mn><mrow><mi>k</mi>" + Minus + "<mn>1</mn></mrow></mfrac>" + SumOverK
            + "<msup><mrow><mo>(</mo>" + XSubI + Minus + XBar + "<mo>)</mo></mrow><mn>2</mn></msup>");
        FrequencyAxis = Block(
            Word(words.Frequency) + EqualsSign + "<mfrac>" + Word(words.Count) + "<mi>k</mi></mfrac>");
        DensityAxis = Block(
            Word(words.Density) + EqualsSign
            + "<mfrac>" + Word(words.Count) + "<mrow><mi>k</mi><mo>×</mo>" + Word(words.BinWidth) + "</mrow></mfrac>");
        RunningMean = Block(
            XBarK + EqualsSign
            + "<mfrac><mrow><msub><mi>X</mi><mn>1</mn></msub><mo>+</mo><mo>…</mo><mo>+</mo><msub><mi>X</mi><mi>k</mi></msub></mrow>"
            + "<mi>k</mi></mfrac>");
        Band = Block(
            Expectation + "<mo>±</mo><mn>1.96</mn><mo>·</mo>" + SigmaOverRootK);
        Lab02NormalStandardDeviation = Inline(
            "<msqrt><mrow>" + Variance + "</mrow></msqrt>" + EqualsSign + "<mi>σ</mi>");
        Lab02UniformStandardDeviation = Inline(
            Sigma + EqualsSign
            + "<mfrac><mrow><mi>b</mi>" + Minus + "<mi>a</mi></mrow><msqrt><mn>12</mn></msqrt></mfrac>");
        Lab02ExponentialStandardDeviation = Inline(
            Sigma + EqualsSign + "<mfrac><mn>1</mn><mi>λ</mi></mfrac>");
        Lab02BinomialStandardDeviation = Inline(
            Sigma + EqualsSign
            + "<msqrt><mrow><mi>m</mi><mi>p</mi><mo>(</mo><mn>1</mn>" + Minus + "<mi>p</mi><mo>)</mo></mrow></msqrt>");
        Lab02PoissonMean = Inline(Expectation + EqualsSign + "<mi>λ</mi>");
        Lab02PoissonStandardDeviation = Inline(
            Sigma + EqualsSign + "<msqrt><mi>λ</mi></msqrt>");
        StandardisedMean = Block(
            "<mi>Z</mi>" + EqualsSign
            + "<mfrac><mrow><msqrt><mi>n</mi></msqrt><mo>·</mo><mo>(</mo>" + XBar + Minus + "<mi>μ</mi><mo>)</mo></mrow>"
            + Sigma + "</mfrac>");
        StandardisedSkewness = Block(
            Word(words.SkewnessOf) + "<mspace width=\"0.25em\"></mspace><mi>Z</mi>" + EqualsSign
            + "<mfrac>" + GammaOne + "<msqrt><mi>n</mi></msqrt></mfrac>");
        StandardisedExcessKurtosis = Block(
            Word(words.ExcessKurtosisOf) + "<mspace width=\"0.25em\"></mspace><mi>Z</mi>" + EqualsSign
            + "<mfrac>" + GammaTwo + "<mi>n</mi></mfrac>");
        SkewnessZero = Inline(GammaOne + EqualsSign + "<mn>0</mn>");
        NormalExcessKurtosis = Inline(GammaTwo + EqualsSign + "<mn>0</mn>");
        UniformExcessKurtosis = Inline(
            GammaTwo + EqualsSign + Minus + "<mfrac><mn>6</mn><mn>5</mn></mfrac>");
        ExponentialSkewness = Inline(GammaOne + EqualsSign + "<mn>2</mn>");
        ExponentialExcessKurtosis = Inline(GammaTwo + EqualsSign + "<mn>6</mn>");
        BinomialSkewness = Inline(
            GammaOne + EqualsSign
            + "<mfrac><mrow><mn>1</mn>" + Minus + "<mn>2</mn><mi>p</mi></mrow>"
            + "<msqrt><mrow><mi>m</mi><mi>p</mi><mo>(</mo><mn>1</mn>" + Minus + "<mi>p</mi><mo>)</mo></mrow></msqrt></mfrac>");
        BinomialExcessKurtosis = Inline(
            GammaTwo + EqualsSign
            + "<mfrac><mrow><mn>1</mn>" + Minus + "<mn>6</mn><mi>p</mi><mo>(</mo><mn>1</mn>" + Minus + "<mi>p</mi><mo>)</mo></mrow>"
            + "<mrow><mi>m</mi><mi>p</mi><mo>(</mo><mn>1</mn>" + Minus + "<mi>p</mi><mo>)</mo></mrow></mfrac>");
        PoissonSkewness = Inline(
            GammaOne + EqualsSign + "<mfrac><mn>1</mn><msqrt><mi>λ</mi></msqrt></mfrac>");
        PoissonExcessKurtosis = Inline(
            GammaTwo + EqualsSign + "<mfrac><mn>1</mn><mi>λ</mi></mfrac>");
        Lab04SampleMean = Block(
            XBar + EqualsSign + "<mfrac><mn>1</mn><mi>n</mi></mfrac>" + SumOverN + XSubI);
        UnbiasedSampleVariance = Block(
            UnbiasedVariance + EqualsSign
            + "<mfrac><mrow>" + SumOverN + SquaredDeviation + "</mrow><mrow><mi>n</mi>" + Minus + "<mn>1</mn></mrow></mfrac>");
        BiasedSampleVariance = Block(
            BiasedVariance + EqualsSign + "<mfrac><mrow>" + SumOverN + SquaredDeviation + "</mrow><mi>n</mi></mfrac>");
        ConfidenceInterval = Block(
            XBar + "<mo>±</mo><mi>q</mi><mo>·</mo><mfrac><mi>s</mi><msqrt><mi>n</mi></msqrt></mfrac>");
        StudentTQuantile = BlockTwoLines(
            Word(words.StudentT) + "<mspace width=\"0.5em\"></mspace><mi>q</mi>" + EqualsSign + TQuantile
            + "<mo separator=\"true\">,</mo>",
            Word(words.Coverage) + "<mspace width=\"0.5em\"></mspace><mn>1</mn>" + Minus + "<mi>α</mi>");
        NaiveZQuantile = BlockTwoLines(
            Word(words.NaiveZ) + "<mspace width=\"0.5em\"></mspace><mi>q</mi>" + EqualsSign + ZQuantile
            + "<mo separator=\"true\">,</mo>",
            Word(words.Coverage) + "<mspace width=\"0.5em\"></mspace>"
            + "<mn>2</mn><mo>·</mo><msub><mi>F</mi><mrow><mi>t</mi><mo separator=\"true\">,</mo><mi>n</mi>" + Minus
            + "<mn>1</mn></mrow></msub><mo>(</mo>" + ZQuantile + "<mo>)</mo>" + Minus + "<mn>1</mn>");
        ExpectedWidth = Block(
            "<mi mathvariant=\"normal\">E</mi><mo stretchy=\"false\">[</mo>" + Word(words.Width) + "<mo stretchy=\"false\">]</mo>" + EqualsSign
            + "<mfrac><mrow><mn>2</mn><mo>·</mo><mi>q</mi><mo>·</mo><mi>σ</mi><mo>·</mo>" + C4OfN + "</mrow>"
            + "<msqrt><mi>n</mi></msqrt></mfrac>");
        C4 = Block(
            C4OfN + EqualsSign
            + "<msqrt><mfrac><mn>2</mn><mrow><mi>n</mi>" + Minus + "<mn>1</mn></mrow></mfrac></msqrt><mo>·</mo>"
            + "<mfrac><mrow><mi mathvariant=\"normal\">Γ</mi><mo>(</mo><mi>n</mi><mo>/</mo><mn>2</mn><mo>)</mo></mrow>"
            + "<mrow><mi mathvariant=\"normal\">Γ</mi><mo>(</mo><mo>(</mo><mi>n</mi>" + Minus + "<mn>1</mn><mo>)</mo>"
            + "<mo>/</mo><mn>2</mn><mo>)</mo></mrow></mfrac>");
        ExpectedUnbiasedVariance = Inline(
            "<mi mathvariant=\"normal\">E</mi><mo stretchy=\"false\">[</mo>" + UnbiasedVariance + "<mo stretchy=\"false\">]</mo>" + EqualsSign
            + "<msup><mi>σ</mi><mn>2</mn></msup>");
        ExpectedBiasedVariance = Inline(
            "<mi mathvariant=\"normal\">E</mi><mo stretchy=\"false\">[</mo>" + BiasedVariance + "<mo stretchy=\"false\">]</mo>" + EqualsSign
            + "<mfrac><mrow><mo>(</mo><mi>n</mi>" + Minus + "<mn>1</mn><mo>)</mo><msup><mi>σ</mi><mn>2</mn></msup></mrow>"
            + "<mi>n</mi></mfrac>");
        Lab04Theory =
        [
            Lab04SampleMean, UnbiasedSampleVariance, BiasedSampleVariance, ConfidenceInterval,
            StudentTQuantile, NaiveZQuantile, ExpectedWidth, C4, ExpectedUnbiasedVariance, ExpectedBiasedVariance,
        ];
        Lab05TestStatistic = Block(
            "<mi>Z</mi>" + EqualsSign
            + "<mfrac><mrow><msqrt><mi>n</mi></msqrt><mo>·</mo><mo>(</mo>" + XBar + Minus + Mu0 + "<mo>)</mo></mrow>"
            + Sigma + "</mfrac>");
        Lab05Rejection = Block(
            Word(words.Reject) + "<mspace width=\"0.25em\"></mspace>" + H0
            + "<mspace width=\"0.25em\"></mspace>" + Word(words.When) + "<mspace width=\"0.25em\"></mspace>"
            + AbsZ + "<mo>&gt;</mo>" + ZQuantile);
        Lab05PValue = Block(
            "<mi>p</mi>" + EqualsSign + "<mn>2</mn><mo>·</mo>" + Phi + "<mo>(</mo>" + Minus + AbsZ + "<mo>)</mo>");
        Lab05Delta = Block(
            Delta + EqualsSign
            + "<mfrac><mrow><msqrt><mi>n</mi></msqrt><mo>·</mo><mo>(</mo><mi>μ</mi>" + Minus + Mu0 + "<mo>)</mo></mrow>"
            + Sigma + "</mfrac>");
        Lab05Power = BlockTwoLines(
            PowerOfMu,
            EqualsSign
            + Phi + "<mo>(</mo>" + Minus + ZQuantile + "<mo>+</mo>" + Delta + "<mo>)</mo><mo>+</mo>"
            + Phi + "<mo>(</mo>" + Minus + ZQuantile + Minus + Delta + "<mo>)</mo>");
        Lab05Level = Block(
            "<mi>P</mi><mo>(</mo>" + Word(words.Reject) + "<mo>|</mo>" + H0 + "<mo>)</mo>" + EqualsSign + "<mi>α</mi>");
        Lab05FamilyRateNull = FamilyRate(H0, "<mi>α</mi>");
        Lab05FamilyRateAtMu = FamilyRate("<mi>μ</mi>", PowerOfMu);
        Lab05Theory =
        [
            Lab05TestStatistic, Lab05Rejection, Lab05PValue, Lab05Delta, Lab05Power, Lab05Level,
            Lab05FamilyRateNull, Lab05FamilyRateAtMu,
        ];
        Lab06Walk = Block(
            "<msub><mi>S</mi><mn>0</mn></msub>" + EqualsSign + "<mn>0</mn><mo separator=\"true\">,</mo>" + Gap
            + SSubK + EqualsSign
            + "<msub><mi>ε</mi><mn>1</mn></msub><mo>+</mo><mo>…</mo><mo>+</mo><msub><mi>ε</mi><mi>k</mi></msub>");
        Lab06Step = Block(
            "<msub><mi>ε</mi><mi>i</mi></msub>" + EqualsSign
            + "<mrow><mo>{</mo><mtable class=\"quant-formula-cases\" displaystyle=\"true\">"
            + "<mtr><mtd><mo>+</mo><mn>1</mn></mtd>"
            + "<mtd>" + Word(words.WithProbability) + "<mspace width=\"0.5em\"></mspace><mi>p</mi></mtd></mtr>"
            + "<mtr><mtd>" + Minus + "<mn>1</mn></mtd><mtd>" + Word(words.Otherwise) + "</mtd></mtr>"
            + "</mtable></mrow>");
        Lab06Mean = Block(ExpectationOfSK + EqualsSign + KTimesDrift);
        Lab06Variance = Block(
            "<mi>Var</mi><mo>(</mo>" + SSubK + "<mo>)</mo>" + EqualsSign + FourKpq);
        Lab06PositionMass = Block(
            "<mi>P</mi><mo>(</mo>" + SSubK + EqualsSign + "<mn>2</mn><mi>j</mi>" + Minus + "<mi>k</mi><mo>)</mo>"
            + EqualsSign
            + "<mi>C</mi><mo>(</mo><mi>k</mi><mo separator=\"true\">,</mo><mi>j</mi><mo>)</mo><mo>·</mo>"
            + "<msup><mi>p</mi><mi>j</mi></msup><mo>·</mo>"
            + "<msup><mrow><mo>(</mo><mn>1</mn>" + Minus + "<mi>p</mi><mo>)</mo></mrow><mrow><mi>k</mi>" + Minus
            + "<mi>j</mi></mrow></msup>");
        Lab06Band = Block(
            ExpectationOfSK + "<mo>±</mo><mn>2</mn><mo>·</mo><msqrt><mrow>" + FourKpq + "</mrow></msqrt>");
        Lab06Arcsine = Block(
            FOfX + EqualsSign
            + "<mfrac><mn>1</mn><mrow><mi>π</mi><msqrt><mrow><mi>x</mi><mo>(</mo><mn>1</mn>" + Minus
            + "<mi>x</mi><mo>)</mo></mrow></msqrt></mrow></mfrac>");
        Lab06Theory =
        [
            Lab06Walk, Lab06Step, Lab06Mean, Lab06Variance, Lab06PositionMass, Lab06Band, Lab06Arcsine,
        ];
        Lab07HitOrMiss = Block(
            PiHat + EqualsSign + "<mn>4</mn><mo>·</mo><mfrac>" + Word(words.Hits) + "<mi>k</mi></mfrac>"
            + Gap + Annotation(words.HitOrMiss));
        Lab07MeanValue = Block(
            PiHat + EqualsSign + "<mfrac><mn>1</mn><mi>k</mi></mfrac><mo>·</mo>" + SumOverK
            + "<mn>4</mn><mo>·</mo><msqrt><mrow><mn>1</mn>" + Minus + USubOneSquared + "</mrow></msqrt>"
            + Gap + Annotation(words.MeanValue));
        Lab07Expectation = Block(
            "<mi mathvariant=\"normal\">E</mi><mo stretchy=\"false\">[</mo>" + PiHat + "<mo stretchy=\"false\">]</mo>" + EqualsSign + "<mi>π</mi>");
        Lab07HitVariance = Block(
            "<mi>v</mi>" + EqualsSign + "<mn>16</mn><mo>·</mo><mo>(</mo>" + PiOverFour + "<mo>)</mo><mo>(</mo><mn>1</mn>"
            + Minus + PiOverFour + "<mo>)</mo><mo>≈</mo><mn>2.697</mn>" + Gap + Annotation(words.HitOrMiss));
        Lab07MeanValueVariance = Block(
            "<mi>v</mi>" + EqualsSign + "<mfrac><mn>32</mn><mn>3</mn></mfrac>" + Minus
            + "<msup><mi>π</mi><mn>2</mn></msup><mo>≈</mo><mn>0.797</mn>" + Gap + Annotation(words.MeanValue));
        Lab07StandardError = Block(
            "<mi>SE</mi><mo>(</mo>" + PiHat + "<mo>)</mo>" + EqualsSign
            + "<msqrt><mfrac><mi>v</mi><mi>k</mi></mfrac></msqrt>");
        Lab07Theory =
        [
            Lab07HitOrMiss, Lab07MeanValue, Lab07Expectation, Lab07HitVariance, Lab07MeanValueVariance, Lab07StandardError,
        ];
        Lab08Brownian = Block(
            "<mi>W</mi><mo>(</mo>" + TSubK + "<mo>)</mo>" + EqualsSign
            + "<msqrt><mrow><mi>T</mi><mo>/</mo><mi>K</mi></mrow></msqrt><mo>·</mo>"
            + "<mo>(</mo><msub><mi>Z</mi><mn>1</mn></msub><mo>+</mo><mo>…</mo><mo>+</mo><msub><mi>Z</mi><mi>k</mi></msub><mo>)</mo>"
            + "<mo separator=\"true\">,</mo>" + Gap
            + "<msub><mi>Z</mi><mi>i</mi></msub><mo>~</mo><mi>N</mi>"
            + "<mo>(</mo><mn>0</mn><mo separator=\"true\">,</mo><mn>1</mn><mo>)</mo>");
        Lab08Price = Block(SSubT + EqualsSign + S0PlusNuT + "<mo>+</mo>" + Sigma + WSubT);
        Lab08Mean = Block(ExpectationOfST + EqualsSign + S0PlusNuT);
        Lab08Variance = Block(
            "<mi>Var</mi><mo>(</mo>" + SSubT + "<mo>)</mo>" + EqualsSign + "<msup><mi>σ</mi><mn>2</mn></msup><mi>t</mi>");
        Lab08Band = Block(
            ExpectationOfST + "<mo>±</mo><mn>2</mn>" + Sigma + "<msqrt><mi>t</mi></msqrt>");
        Lab08NegativeShare = Block(
            "<mi>P</mi><mo>(</mo>" + SSubT + "<mo>&lt;</mo><mn>0</mn><mo>)</mo>" + EqualsSign + Phi
            + "<mo>(</mo>" + Minus + "<mfrac><mrow>" + S0PlusNuT + "</mrow><mrow>" + Sigma + "<msqrt><mi>t</mi></msqrt></mrow></mfrac>"
            + "<mo>)</mo>");
        Lab08Gbm = BlockTwoLines(
            S0 + "<mo>·</mo><mi>exp</mi><mo>(</mo><mo>(</mo><mi>ν</mi><mo>/</mo>" + S0 + Minus + "<mn>½</mn>"
            + "<msup><mrow><mo>(</mo>" + Sigma + "<mo>/</mo>" + S0 + "<mo>)</mo></mrow><mn>2</mn></msup>"
            + "<mo>)</mo><mi>t</mi>",
            "<mo>+</mo><mo>(</mo>" + Sigma + "<mo>/</mo>" + S0 + "<mo>)</mo>" + WSubT + "<mo>)</mo>"
            + Gap + Annotation(words.Gbm));
        Lab08Theory =
        [
            Lab08Brownian, Lab08Price, Lab08Mean, Lab08Variance, Lab08Band, Lab08NegativeShare, Lab08Gbm,
        ];
        Lab09Regression = Block(
            "<msub><mi>y</mi><mi>t</mi></msub>" + EqualsSign + "<mi>α</mi><mo>+</mo><mi>β</mi><msub><mi>x</mi><mi>t</mi></msub>"
            + "<mo>+</mo><msub><mi>ε</mi><mi>t</mi></msub>");
        Lab09BetaEstimate = Block(
            BetaHat + EqualsSign + "<mfrac><mrow><mi>Cov</mi><mo>(</mo><mi>x</mi><mo separator=\"true\">,</mo><mi>y</mi>"
            + "<mo>)</mo></mrow><mrow><mi>Var</mi><mo>(</mo><mi>x</mi><mo>)</mo></mrow></mfrac>");
        Lab09AlphaEstimate = Block(
            AlphaHat + EqualsSign + "<mover accent=\"true\"><mi>y</mi><mo>¯</mo></mover>" + Minus + BetaHat + XBar);
        Lab09ResidualVariance = Block(
            ResidualVariance + EqualsSign + "<mfrac><mi>SSR</mi><mrow><mi>n</mi>" + Minus + "<mn>2</mn></mrow></mfrac>");
        Lab09BetaStandardError = Block(
            "<mi>se</mi><mo>(</mo>" + BetaHat + "<mo>)</mo>" + EqualsSign + "<mfrac>" + ResidualSd
            + "<msqrt>" + SumOfSquaredXDeviations + "</msqrt></mfrac>");
        Lab09AlphaStandardError = Block(
            "<mi>se</mi><mo>(</mo>" + AlphaHat + "<mo>)</mo>" + EqualsSign + ResidualSd + "<mo>·</mo><msqrt><mrow>"
            + "<mfrac><mn>1</mn><mi>n</mi></mfrac><mo>+</mo><mfrac><msup>" + XBar + "<mn>2</mn></msup><mrow>"
            + SumOfSquaredXDeviations + "</mrow></mfrac></mrow></msqrt>");
        Lab09AlphaT = Block(
            "<mi>t</mi>" + EqualsSign + "<mfrac>" + AlphaHat + "<mrow><mi>se</mi><mo>(</mo>" + AlphaHat + "<mo>)</mo></mrow></mfrac>");
        Lab09RSquared = Block(
            "<msup><mi>R</mi><mn>2</mn></msup>" + EqualsSign + "<mfrac><mrow>" + SystematicVariance + "</mrow><mrow>"
            + SystematicVariance + "<mo>+</mo><msubsup><mi>s</mi><mi>ε</mi><mn>2</mn></msubsup></mrow></mfrac>"
            + Gap + Annotation(words.Theory));
        Lab09Capm = Block(
            ExpectedReturn("<mi>i</mi>") + Minus + RiskFree + EqualsSign + "<msub><mi>β</mi><mi>i</mi></msub><mo>(</mo>"
            + ExpectedReturn("<mi>m</mi>") + Minus + RiskFree + "<mo>)</mo>");
        Lab09Theory =
        [
            Lab09Regression, Lab09BetaEstimate, Lab09AlphaEstimate, Lab09ResidualVariance, Lab09BetaStandardError,
            Lab09AlphaStandardError, Lab09AlphaT, Lab09RSquared, Lab09Capm,
        ];
        Lab10D1 = Block(
            D1 + EqualsSign + "<mfrac><mrow><mi>ln</mi><mo>(</mo>" + S0 + "<mo>/</mo><mi>K</mi><mo>)</mo><mo>+</mo>"
            + "<mo>(</mo><mi>r</mi><mo>+</mo><mn>½</mn><msup>" + Sigma + "<mn>2</mn></msup><mo>)</mo><mi>T</mi></mrow>"
            + "<mrow>" + SigmaRootT + "</mrow></mfrac>");
        Lab10D2 = Block(D2 + EqualsSign + D1 + Minus + SigmaRootT);
        Lab10Call = Block(
            "<mi>C</mi>" + EqualsSign + S0 + Phi + "<mo>(</mo>" + D1 + "<mo>)</mo>" + Minus + DiscountedStrike + Phi
            + "<mo>(</mo>" + D2 + "<mo>)</mo>");
        Lab10Put = Block(
            "<mi>P</mi>" + EqualsSign + DiscountedStrike + Phi + "<mo>(</mo>" + Minus + D2 + "<mo>)</mo>" + Minus + S0 + Phi
            + "<mo>(</mo>" + Minus + D1 + "<mo>)</mo>");
        Lab10Parity = Block(
            "<mi>C</mi>" + Minus + "<mi>P</mi>" + EqualsSign + S0 + Minus + DiscountedStrike);
        Lab10TerminalPrice = Block(
            "<msub><mi>S</mi><mi>T</mi></msub>" + EqualsSign + S0 + "<mo>·</mo><mi>exp</mi><mo>(</mo><mo>(</mo><mi>r</mi>"
            + Minus + "<mn>½</mn><msup>" + Sigma + "<mn>2</mn></msup><mo>)</mo><mi>T</mi><mo>+</mo>" + SigmaRootT
            + "<mo>·</mo><mi>Z</mi><mo>)</mo>");
        Lab10Estimate = Block(
            Word(words.Estimate) + EqualsSign + Discount + "<mo>·</mo><mfrac><mn>1</mn><mi>n</mi></mfrac><mo>∑</mo>"
            + "<msub><mtext>payoff</mtext><mi>i</mi></msub>");
        Lab10StandardError = Block(
            "<mtext>SE</mtext>" + EqualsSign + "<mfrac><mi>s</mi><msqrt><mi>n</mi></msqrt></mfrac>");
        Lab10Theory =
        [
            Lab10D1, Lab10D2, Lab10Call, Lab10Put, Lab10Parity, Lab10TerminalPrice, Lab10Estimate, Lab10StandardError,
        ];
        Lab10Model = Block(
            "<mi>d</mi>" + SSubT + EqualsSign + "<mi>μ</mi>" + SSubT + "<mi>d</mi><mi>t</mi><mo>+</mo>" + Sigma + SSubT
            + "<mi>d</mi>" + WSubT);
        Lab10Pde = BlockCentredLines(
            DVdt + "<mo>+</mo><mn>½</mn><msup>" + Sigma + "<mn>2</mn></msup><msup><mi>S</mi><mn>2</mn></msup>" + D2VdS2
            + "<mo>+</mo><mi>r</mi><mi>S</mi>" + DVdS + Minus + "<mi>r</mi><mi>V</mi>" + EqualsSign + "<mn>0</mn>"
            + "<mo separator=\"true\">,</mo>",
            "<mi>V</mi><mo>(</mo><mi>T</mi><mo separator=\"true\">,</mo><mi>S</mi><mo>)</mo>" + EqualsSign
            + "<mtext>payoff</mtext><mo>(</mo><mi>S</mi><mo>)</mo>");
        Lab10Paper = [Lab10Model, Lab10Pde];
        Lab10HedgeSelfFinancing = BlockTwoLines(
            Delta + "<mi>B</mi>" + EqualsSign + Minus + "<mo>(</mo>" + DeltaNew + Minus + DeltaOld + "<mo>)</mo><mo>·</mo><mi>S</mi>",
            Minus + "<mi>κ</mi><mo>·</mo><mo>|</mo>" + DeltaNew + Minus + DeltaOld + "<mo>|</mo><mo>·</mo><mi>S</mi>");
        Lab10HedgeCashGrowth = Block(
            "<mi>B</mi><mo>·</mo><msup><mi>e</mi><mrow><mi>r</mi>" + Delta + "<mi>t</mi></mrow></msup>");
        Lab10HedgeError = Block(
            "<mi>e</mi>" + EqualsSign + Delta + "<mo>·</mo><msub><mi>S</mi><mi>T</mi></msub><mo>+</mo>"
            + "<msub><mi>B</mi><mi>T</mi></msub>" + Minus + "<mtext>payoff</mtext>");
        Lab10HedgeReference = Block(
            "<mi>sd</mi><mo>(</mo><mi>e</mi><mo>)</mo><mo>≈</mo><msup><mi>e</mi><mrow><mi>r</mi><mi>T</mi></mrow></msup>"
            + "<mo>·</mo><msqrt>" + PiOverFour + "</msqrt><mo>·</mo>" + Sigma + "<mo>·</mo><mfrac><mtext>vega</mtext>"
            + "<msqrt><mi>n</mi></msqrt></mfrac>");
        Lab10HedgeTheory =
        [
            Lab10HedgeSelfFinancing, Lab10HedgeCashGrowth, Lab10HedgeError, Lab10HedgeReference,
        ];
        Lab11Family = BlockTwoLines(
            SigmaLoc + "<mo>(</mo><mi>t</mi><mo separator=\"true\">,</mo><mi>S</mi><mo>)</mo>" + EqualsSign + Sigma0
            + "<mo>(</mo><mn>1</mn><mo>+</mo><mi>s</mi><mo>·</mo><mi>tanh</mi><mi>x</mi><mo>+</mo><mi>c</mi><mo>·</mo>"
            + "<msup><mi>tanh</mi><mn>2</mn></msup><mi>x</mi><mo>)</mo><mo>(</mo><mn>1</mn><mo>+</mo><mi>τ</mi><mi>t</mi>"
            + "<mo>)</mo><mo separator=\"true\">,</mo>",
            "<mi>x</mi>" + EqualsSign + "<mi>ln</mi><mo>(</mo><mi>S</mi><mo>/</mo>" + S0 + "<mo>)</mo>");
        Lab11Forward = BlockTwoLines(
            DCdT + EqualsSign + "<mn>½</mn>" + SigmaLocSquared + TK + "<msup><mi>K</mi><mn>2</mn></msup>" + D2CdK2
            + "<mo separator=\"true\">,</mo>",
            "<mi>C</mi><mo>(</mo><mn>0</mn><mo separator=\"true\">,</mo><mi>K</mi><mo>)</mo>" + EqualsSign
            + "<mi>max</mi><mo>(</mo>" + S0 + Minus + "<mi>K</mi><mo separator=\"true\">,</mo><mn>0</mn><mo>)</mo>");
        Lab11Dupire = Block(
            SigmaLocSquared + TK + EqualsSign + "<mn>2</mn>" + DCdT + "<mo>/</mo><mo>(</mo>"
            + "<msup><mi>K</mi><mn>2</mn></msup>" + D2CdK2 + "<mo>)</mo>");
        Lab11Implied = Block(
            "<msub><mi>C</mi><mtext>BS</mtext></msub><mo>(</mo><msub>" + Sigma + "<mtext>imp</mtext></msub><mo>)</mo>"
            + EqualsSign + "<mi>C</mi>");
        Lab11Theory =
        [
            Lab11Family, Lab11Forward, Lab11Dupire, Lab11Implied,
        ];
        Lab12CharacteristicFunction = Block(
            "<mi>φ</mi><mo>(</mo><mi>u</mi><mo>)</mo>" + EqualsSign + "<mi>exp</mi><mo>(</mo><mi>i</mi><mi>u</mi>"
            + "<mo>(</mo><mi>ln</mi>" + S0 + "<mo>+</mo><mo>(</mo><mi>r</mi>" + Minus + "<mn>½</mn><msup>" + Sigma
            + "<mn>2</mn></msup><mo>)</mo><mi>T</mi><mo>)</mo>" + Minus + "<mn>½</mn><msup>" + Sigma + "<mn>2</mn></msup>"
            + "<msup><mi>u</mi><mn>2</mn></msup><mi>T</mi><mo>)</mo>");
        Lab12DampedTransform = Block(
            "<mi>ψ</mi><mo>(</mo><mi>v</mi><mo>)</mo>" + EqualsSign + "<mfrac><mrow>" + Discount
            + "<mi>φ</mi><mo>(</mo><mi>v</mi>" + Minus + "<mo>(</mo><mi>a</mi><mo>+</mo><mn>1</mn><mo>)</mo><mi>i</mi>"
            + "<mo>)</mo></mrow><mrow><msup><mi>a</mi><mn>2</mn></msup><mo>+</mo><mi>a</mi>" + Minus
            + "<msup><mi>v</mi><mn>2</mn></msup><mo>+</mo><mi>i</mi><mo>(</mo><mn>2</mn><mi>a</mi><mo>+</mo><mn>1</mn>"
            + "<mo>)</mo><mi>v</mi></mrow></mfrac>");
        Lab12CallIntegral = Block(
            "<mi>C</mi><mo>(</mo><mi>k</mi><mo>)</mo>" + EqualsSign + "<mfrac><msup><mi>e</mi><mrow>" + Minus
            + "<mi>a</mi><mi>k</mi></mrow></msup><mi>π</mi></mfrac><munderover><mo>∫</mo><mn>0</mn><mi>∞</mi></munderover>"
            + "<mi>Re</mi><mo stretchy=\"false\">[</mo><msup><mi>e</mi><mrow>" + Minus + "<mi>i</mi><mi>v</mi><mi>k</mi>"
            + "</mrow></msup><mi>ψ</mi><mo>(</mo><mi>v</mi><mo>)</mo><mo stretchy=\"false\">]</mo><mi>d</mi><mi>v</mi>");
        Lab12GridRelation = Block(
            "<mi>λ</mi><mi>η</mi>" + EqualsSign + "<mfrac><mrow><mn>2</mn><mi>π</mi></mrow><mi>N</mi></mfrac>");
        Lab12MomentCondition = Block(
            "<msub><mi mathvariant=\"normal\">E</mi><mi>Q</mi></msub><mo stretchy=\"false\">[</mo><msubsup><mi>S</mi>"
            + "<mi>T</mi><mrow><mi>a</mi><mo>+</mo><mn>1</mn></mrow></msubsup><mo stretchy=\"false\">]</mo><mo>&lt;</mo>"
            + "<mi>∞</mi>");
        Lab12Theory =
        [
            Lab12CharacteristicFunction, Lab12DampedTransform, Lab12CallIntegral, Lab12GridRelation, Lab12MomentCondition,
        ];
        Lab13Covariance = Block(
            "<mi>Cov</mi><mo>(</mo><mi>X</mi><mo separator=\"true\">,</mo><mi>Y</mi><mo>)</mo>" + EqualsSign
            + "<mi mathvariant=\"normal\">E</mi><mo stretchy=\"false\">[</mo><mo>(</mo><mi>X</mi>" + Minus + MuX
            + "<mo>)</mo><mo>(</mo><mi>Y</mi>" + Minus + MuY + "<mo>)</mo><mo stretchy=\"false\">]</mo>");
        Lab13Correlation = Block(
            "<mi>ρ</mi>" + EqualsSign + "<mfrac><mrow><mi>Cov</mi><mo>(</mo><mi>X</mi><mo separator=\"true\">,</mo>"
            + "<mi>Y</mi><mo>)</mo></mrow><mrow>" + SigmaX + SigmaY + "</mrow></mfrac>");
        Lab13CovarianceMatrix = Block(
            "<mi mathvariant=\"normal\">Σ</mi>" + EqualsSign
            + Matrix("<msubsup><mi>σ</mi><mi>x</mi><mn>2</mn></msubsup>", RhoSigmaXSigmaY, RhoSigmaXSigmaY,
                "<msubsup><mi>σ</mi><mi>y</mi><mn>2</mn></msubsup>"));
        Lab13Cholesky = Block(
            "<mi>L</mi>" + EqualsSign
            + Matrix(SigmaX, "<mn>0</mn>", "<mi>ρ</mi>" + SigmaY,
                SigmaY + "<msqrt><mn>1</mn>" + Minus + "<msup><mi>ρ</mi><mn>2</mn></msup></msqrt>"));
        Lab13Construction = Block(
            "<msup><mrow><mo>(</mo><mi>X</mi><mo separator=\"true\">,</mo><mi>Y</mi><mo>)</mo></mrow>" + Transpose + "</msup>"
            + EqualsSign + "<mi>L</mi><mo>·</mo><msup><mrow><mo>(</mo><msub><mi>Z</mi><mn>1</mn></msub>"
            + "<mo separator=\"true\">,</mo><msub><mi>Z</mi><mn>2</mn></msub><mo>)</mo></mrow>" + Transpose + "</msup>");
        Lab13Conditional = Block(
            "<mi>Y</mi><mo>|</mo><mi>X</mi><mo>=</mo><mi>x</mi><mo>~</mo><mi>N</mi><mo>(</mo>"
            + "<mfrac><mrow><mi>ρ</mi>" + SigmaY + "<mi>x</mi></mrow>" + SigmaX + "</mfrac><mo separator=\"true\">,</mo>"
            + "<msubsup><mi>σ</mi><mi>y</mi><mn>2</mn></msubsup><mo>(</mo><mn>1</mn>" + Minus
            + "<msup><mi>ρ</mi><mn>2</mn></msup><mo>)</mo><mo>)</mo>");
        Lab13SampleCorrelation = Block(
            "<mi>r</mi>" + EqualsSign + "<mfrac><mrow>" + SumOverI + "<mo>(</mo>" + XSubI + Minus + XBar + "<mo>)</mo>"
            + "<mo>(</mo>" + YSubI + Minus + YBar + "<mo>)</mo></mrow><msqrt>" + SumOverI
            + "<msup><mrow><mo>(</mo>" + XSubI + Minus + XBar + "<mo>)</mo></mrow><mn>2</mn></msup><mo>·</mo>" + SumOverI
            + "<msup><mrow><mo>(</mo>" + YSubI + Minus + YBar + "<mo>)</mo></mrow><mn>2</mn></msup></msqrt></mfrac>");
        Lab13Theory =
        [
            Lab13Covariance, Lab13Correlation, Lab13CovarianceMatrix, Lab13Cholesky, Lab13Construction, Lab13Conditional,
            Lab13SampleCorrelation,
        ];
        Lab14Model = BlockTwoLines(
            "<mi>y</mi>" + EqualsSign + B0 + "<mo>+</mo>" + B1 + "<mi>x</mi><mo>+</mo><mi>ε</mi><mo separator=\"true\">,</mo>",
            "<mi>ε</mi><mo>~</mo><mi>N</mi><mo>(</mo><mn>0</mn><mo separator=\"true\">,</mo><msup><mi>s</mi><mn>2</mn></msup>"
            + "<msup><mrow><mo>(</mo><mn>1</mn><mo>+</mo><mi>h</mi><mo>|</mo><mi>x</mi><mo>|</mo><mo>)</mo></mrow><mn>2</mn></msup>"
            + "<mo>)</mo>");
        Lab14Sse = Block(
            SseOf(C0, C1) + EqualsSign + SumOverI + "<msup><mrow><mo>(</mo>" + YSubI + Minus + C0 + Minus + C1 + XSubI
            + "<mo>)</mo></mrow><mn>2</mn></msup>");
        Lab14SlopeEstimate = Block(
            BHat1 + EqualsSign + "<mfrac><mrow>" + SumOverI + "<mo>(</mo>" + XSubI + Minus + XBar + "<mo>)</mo><mo>(</mo>"
            + YSubI + Minus + YBar + "<mo>)</mo></mrow><mrow>" + SumOfSquaredXDeviationsOverI + "</mrow></mfrac>");
        Lab14InterceptEstimate = Block(BHat0 + EqualsSign + YBar + Minus + BHat1 + XBar);
        Lab14SseDecomposition = BlockThreeLines(
            SseOf(C0, C1) + EqualsSign + SseOf(BHat0, BHat1),
            "<mo>+</mo><mi>n</mi><msup><mrow><mo>(</mo>" + BHat0 + Minus + C0 + "<mo>+</mo><mo>(</mo>" + BHat1 + Minus + C1
            + "<mo>)</mo>" + XBar + "<mo>)</mo></mrow><mn>2</mn></msup>",
            "<mo>+</mo><msup><mrow><mo>(</mo>" + BHat1 + Minus + C1 + "<mo>)</mo></mrow><mn>2</mn></msup>"
            + SumOfSquaredXDeviationsOverI);
        Lab14ResidualVariance = Block(
            ResidualVariance + EqualsSign + "<mfrac><mi>SSE</mi><mrow><mi>n</mi>" + Minus + "<mn>2</mn></mrow></mfrac>");
        Lab14SlopeStandardError = Block(
            StandardErrorOf(BHat1) + EqualsSign + "<mfrac>" + ResidualSd + "<msqrt>" + SumOfSquaredXDeviationsOverI
            + "</msqrt></mfrac>");
        Lab14InterceptStandardError = Block(
            StandardErrorOf(BHat0) + EqualsSign + ResidualSd + "<mo>·</mo><msqrt><mrow><mfrac><mn>1</mn><mi>n</mi></mfrac>"
            + "<mo>+</mo><mfrac><msup>" + XBar + "<mn>2</mn></msup><mrow>" + SumOfSquaredXDeviationsOverI
            + "</mrow></mfrac></mrow></msqrt>");
        Lab14SlopeT = Block(
            "<mi>t</mi>" + EqualsSign + "<mfrac>" + BHat1 + "<mrow>" + StandardErrorOf(BHat1) + "</mrow></mfrac>");
        Lab14Leverage = Block(
            Word(words.Leverage) + EqualsSign + "<mfrac><mn>1</mn><mi>n</mi></mfrac><mo>+</mo><mfrac><msup><mrow><mo>(</mo>"
            + "<msub><mi>x</mi><mi>o</mi></msub>" + Minus + XBar + "<mo>)</mo></mrow><mn>2</mn></msup><mrow>"
            + SumOfSquaredXDeviationsOverI + "</mrow></mfrac>");
        Lab14Theory =
        [
            Lab14Model, Lab14Sse, Lab14SlopeEstimate, Lab14InterceptEstimate, Lab14SseDecomposition, Lab14ResidualVariance,
            Lab14SlopeStandardError, Lab14InterceptStandardError, Lab14SlopeT, Lab14Leverage,
        ];
        Lab15Dynamics = BlockCentredLines(
            "<mi>d</mi><mi>S</mi>" + EqualsSign + "<mi>r</mi><mi>S</mi><mi>d</mi><mi>t</mi><mo>+</mo>" + RootV
            + "<mi>S</mi><mi>d</mi>" + WSuperS + "<mo separator=\"true\">,</mo>",
            "<mi>d</mi><mi>v</mi>" + EqualsSign + "<mi>κ</mi><mo>(</mo><mi>θ</mi>" + Minus + "<mi>v</mi><mo>)</mo>"
            + "<mi>d</mi><mi>t</mi><mo>+</mo><mi>ξ</mi>" + RootV + "<mi>d</mi>" + WSuperV + "<mo separator=\"true\">,</mo>",
            "<mi>d</mi>" + WSuperS + "<mi>d</mi>" + WSuperV + EqualsSign + "<mi>ρ</mi><mi>d</mi><mi>t</mi>");
        Lab15Price = Block(
            "<mi>C</mi>" + EqualsSign + S0 + "<msub><mi>P</mi><mn>1</mn></msub>" + Minus + DiscountedStrike
            + "<msub><mi>P</mi><mn>2</mn></msub>");
        Lab15LewisIntegral = BlockTwoLines(
            "<mi>C</mi>" + EqualsSign + S0 + Minus + "<mfrac><mrow><msqrt><mi>F</mi><mi>K</mi></msqrt>" + Discount
            + "</mrow><mi>π</mi></mfrac><munderover><mo>∫</mo><mn>0</mn><mi>∞</mi></munderover><mfrac><mrow><mi>Re</mi>"
            + "<mo stretchy=\"false\">[</mo><msup><mi>e</mi><mrow><mi>i</mi><mi>u</mi><mi>ln</mi><mo>(</mo><mi>F</mi>"
            + "<mo>/</mo><mi>K</mi><mo>)</mo></mrow></msup><mi>φ</mi><mo>(</mo><mi>u</mi>" + Minus + "<mi>i</mi><mo>/</mo>"
            + "<mn>2</mn><mo>)</mo><mo stretchy=\"false\">]</mo></mrow><mrow><msup><mi>u</mi><mn>2</mn></msup><mo>+</mo>"
            + "<mn>1</mn><mo>/</mo><mn>4</mn></mrow></mfrac><mi>d</mi><mi>u</mi><mo separator=\"true\">,</mo>",
            "<mi>F</mi>" + EqualsSign + S0 + "<msup><mi>e</mi><mrow><mi>r</mi><mi>T</mi></mrow></msup>");
        Lab15Theory =
        [
            Lab15Dynamics, Lab15Price, Lab15LewisIntegral,
        ];
        All =
        [
            RunningMean, Band,
            Lab02NormalStandardDeviation, Lab02UniformStandardDeviation, Lab02ExponentialStandardDeviation,
            Lab02BinomialStandardDeviation,
            Lab02PoissonMean, Lab02PoissonStandardDeviation,
            StandardisedMean, StandardisedSkewness, StandardisedExcessKurtosis,
            SkewnessZero, NormalExcessKurtosis, UniformExcessKurtosis, ExponentialSkewness, ExponentialExcessKurtosis,
            BinomialSkewness, BinomialExcessKurtosis, PoissonSkewness, PoissonExcessKurtosis,
            NormalDensity, NormalMean, NormalVariance,
            UniformDensity, UniformMean, UniformVariance,
            ExponentialDensity, ExponentialMean, ExponentialVariance,
            BinomialMass, BinomialMean, BinomialVariance,
            PoissonMass, PoissonMeanAndVariance,
            UniformFromBits, NormalTransform, UniformTransform, ExponentialTransform, DiscreteInverse,
            SampleMean, SampleVariance, FrequencyAxis, DensityAxis,
            Lab04SampleMean, UnbiasedSampleVariance, BiasedSampleVariance, ConfidenceInterval,
            StudentTQuantile, NaiveZQuantile, ExpectedWidth, C4, ExpectedUnbiasedVariance, ExpectedBiasedVariance,
            Lab05TestStatistic, Lab05Rejection, Lab05PValue, Lab05Delta, Lab05Power, Lab05Level,
            Lab05FamilyRateNull, Lab05FamilyRateAtMu,
            Lab06Walk, Lab06Step, Lab06Mean, Lab06Variance, Lab06PositionMass, Lab06Band, Lab06Arcsine,
            Lab07HitOrMiss, Lab07MeanValue, Lab07Expectation, Lab07HitVariance, Lab07MeanValueVariance, Lab07StandardError,
            Lab08Brownian, Lab08Price, Lab08Mean, Lab08Variance, Lab08Band, Lab08NegativeShare, Lab08Gbm,
            Lab09Regression, Lab09BetaEstimate, Lab09AlphaEstimate, Lab09ResidualVariance, Lab09BetaStandardError,
            Lab09AlphaStandardError, Lab09AlphaT, Lab09RSquared, Lab09Capm,
            Lab10Model, Lab10Pde, Lab10D1, Lab10D2, Lab10Call, Lab10Put, Lab10Parity, Lab10TerminalPrice, Lab10Estimate,
            Lab10StandardError,
            Lab10HedgeSelfFinancing, Lab10HedgeCashGrowth, Lab10HedgeError, Lab10HedgeReference,
            Lab11Family, Lab11Forward, Lab11Dupire, Lab11Implied,
            Lab12CharacteristicFunction, Lab12DampedTransform, Lab12CallIntegral, Lab12GridRelation, Lab12MomentCondition,
            Lab13Covariance, Lab13Correlation, Lab13CovarianceMatrix, Lab13Cholesky, Lab13Construction, Lab13Conditional,
            Lab13SampleCorrelation,
            Lab14Model, Lab14Sse, Lab14SlopeEstimate, Lab14InterceptEstimate, Lab14SseDecomposition, Lab14ResidualVariance,
            Lab14SlopeStandardError, Lab14InterceptStandardError, Lab14SlopeT, Lab14Leverage,
            Lab15Dynamics, Lab15Price, Lab15LewisIntegral,
        ];
    }

    /// <summary>
    /// Normal density: f(x) = 1/(σ√(2π)) · exp(−(x − μ)²/(2σ²)). The exponent is written on the
    /// baseline with exp, the fraction stacked inside the parentheses, so no script sits inside a
    /// script (spec Q-025 F07, DEC-188).
    /// </summary>
    public MarkupString NormalDensity { get; }

    /// <summary>Normal mean: E[X] = μ.</summary>
    public MarkupString NormalMean { get; }

    /// <summary>Normal variance: Var[X] = σ².</summary>
    public MarkupString NormalVariance { get; }

    /// <summary>Uniform density: f(x) = 1/(b−a) for a ≤ x ≤ b, 0 otherwise.</summary>
    public MarkupString UniformDensity { get; }

    /// <summary>Uniform mean: E[X] = (a+b)/2.</summary>
    public MarkupString UniformMean { get; }

    /// <summary>Uniform variance: Var[X] = (b−a)²/12.</summary>
    public MarkupString UniformVariance { get; }

    /// <summary>Exponential density: f(x) = λe^(−λx) for x ≥ 0.</summary>
    public MarkupString ExponentialDensity { get; }

    /// <summary>Exponential mean: E[X] = 1/λ.</summary>
    public MarkupString ExponentialMean { get; }

    /// <summary>Exponential variance: Var[X] = 1/λ².</summary>
    public MarkupString ExponentialVariance { get; }

    /// <summary>Binomial mass: P(X = x) = C(m, x) pˣ(1−p)^(m−x) for x = 0, 1, …, m.</summary>
    public MarkupString BinomialMass { get; }

    /// <summary>Binomial mean: E[X] = mp.</summary>
    public MarkupString BinomialMean { get; }

    /// <summary>Binomial variance: Var[X] = mp(1−p).</summary>
    public MarkupString BinomialVariance { get; }

    /// <summary>Poisson mass: P(X = x) = e^(−λ)λˣ/x! for x = 0, 1, 2, ….</summary>
    public MarkupString PoissonMass { get; }

    /// <summary>Poisson mean and variance, one formula: E[X] = Var[X] = λ.</summary>
    public MarkupString PoissonMeanAndVariance { get; }

    // The Methodology page's formulas (spec Q-007): how engine v1 makes and summarises a number.

    /// <summary>The uniform from one 64-bit output: U = (k + 1/2) / 2⁵², 0 ≤ k &lt; 2⁵².</summary>
    public MarkupString UniformFromBits { get; }

    /// <summary>The Normal transform: X = μ + σ Φ⁻¹(U).</summary>
    public MarkupString NormalTransform { get; }

    /// <summary>The Uniform transform: X = a + (b − a) U.</summary>
    public MarkupString UniformTransform { get; }

    /// <summary>The Exponential transform: X = −ln(1 − U) / λ.</summary>
    public MarkupString ExponentialTransform { get; }

    /// <summary>The discrete inverse (Binomial and Poisson): X = min{x : F(x) ≥ U}.</summary>
    public MarkupString DiscreteInverse { get; }

    /// <summary>The sample mean: x̄ = (1/k) Σ xᵢ.</summary>
    public MarkupString SampleMean { get; }

    /// <summary>The sample variance: s² = (1/(k − 1)) Σ (xᵢ − x̄)².</summary>
    public MarkupString SampleVariance { get; }

    /// <summary>The frequency y-axis: frequency = count / k.</summary>
    public MarkupString FrequencyAxis { get; }

    /// <summary>The density y-axis: density = count / (k × bin width).</summary>
    public MarkupString DensityAxis { get; }

    // LAB02's Theory formulas (spec Q-011): the running mean and the band always, then E[X] and σ
    // for the selected distribution only.

    /// <summary>The running mean: x̄ₖ = (X₁ + … + Xₖ) / k.</summary>
    public MarkupString RunningMean { get; }

    /// <summary>The band: E[X] ± 1.96 · σ/√k.</summary>
    public MarkupString Band { get; }

    /// <summary>
    /// LAB02 Normal standard deviation: √Var[X] = σ (the parameter σ is the standard deviation).
    /// Deliberately not "σ = σ" (product-owner); pinned by
    /// <c>Lab02TextTests.Theory_NormalStandardDeviation_IsRootVarianceEqualsSigma</c>.
    /// </summary>
    public MarkupString Lab02NormalStandardDeviation { get; }

    /// <summary>LAB02 Uniform standard deviation: σ = (b−a)/√12.</summary>
    public MarkupString Lab02UniformStandardDeviation { get; }

    /// <summary>LAB02 Exponential standard deviation: σ = 1/λ.</summary>
    public MarkupString Lab02ExponentialStandardDeviation { get; }

    /// <summary>LAB02 Binomial standard deviation: σ = √(mp(1−p)).</summary>
    public MarkupString Lab02BinomialStandardDeviation { get; }

    /// <summary>LAB02 Poisson mean: E[X] = λ.</summary>
    public MarkupString Lab02PoissonMean { get; }

    /// <summary>LAB02 Poisson standard deviation: σ = √λ.</summary>
    public MarkupString Lab02PoissonStandardDeviation { get; }

    // LAB03's Theory formulas (spec Q-014): Z and the skewness and excess kurtosis of Z always,
    // then μ, σ, γ₁ and γ₂ of the selected source only (doc 04's catalogue).

    /// <summary>The standardised mean: Z = √n·(x̄ − μ)/σ.</summary>
    public MarkupString StandardisedMean { get; }

    /// <summary>The skewness of Z: skewness of Z = γ₁/√n.</summary>
    public MarkupString StandardisedSkewness { get; }

    /// <summary>The excess kurtosis of Z: excess kurtosis of Z = γ₂/n.</summary>
    public MarkupString StandardisedExcessKurtosis { get; }

    /// <summary>A symmetric source's skewness (Normal, Uniform): γ₁ = 0.</summary>
    public MarkupString SkewnessZero { get; }

    /// <summary>Normal excess kurtosis: γ₂ = 0.</summary>
    public MarkupString NormalExcessKurtosis { get; }

    /// <summary>Uniform excess kurtosis: γ₂ = −6/5.</summary>
    public MarkupString UniformExcessKurtosis { get; }

    /// <summary>Exponential skewness: γ₁ = 2.</summary>
    public MarkupString ExponentialSkewness { get; }

    /// <summary>Exponential excess kurtosis: γ₂ = 6.</summary>
    public MarkupString ExponentialExcessKurtosis { get; }

    /// <summary>Binomial skewness: γ₁ = (1 − 2p)/√(mp(1−p)).</summary>
    public MarkupString BinomialSkewness { get; }

    /// <summary>Binomial excess kurtosis: γ₂ = (1 − 6p(1−p))/(mp(1−p)).</summary>
    public MarkupString BinomialExcessKurtosis { get; }

    /// <summary>Poisson skewness: γ₁ = 1/√λ.</summary>
    public MarkupString PoissonSkewness { get; }

    /// <summary>Poisson excess kurtosis: γ₂ = 1/λ.</summary>
    public MarkupString PoissonExcessKurtosis { get; }

    // LAB04's Theory formulas (spec Q-017, LAB04 copy): the estimators, the interval, both methods'
    // quantiles and coverages, the expected width with c₄(n), and the expectations of the two
    // variance estimators. No formula is an interval for σ² (LAB04-4).

    /// <summary>LAB04's sample mean: x̄ = (1/n)·Σxᵢ.</summary>
    public MarkupString Lab04SampleMean { get; }

    /// <summary>The unbiased sample variance: s²ₙ₋₁ = Σ(xᵢ − x̄)²/(n − 1).</summary>
    public MarkupString UnbiasedSampleVariance { get; }

    /// <summary>The biased sample variance: s²ₙ = Σ(xᵢ − x̄)²/n.</summary>
    public MarkupString BiasedSampleVariance { get; }

    /// <summary>The confidence interval for the mean: x̄ ± q·s/√n.</summary>
    public MarkupString ConfidenceInterval { get; }

    /// <summary>Student t: q = t₁₋α/₂, n−1, coverage 1 − α.</summary>
    public MarkupString StudentTQuantile { get; }

    /// <summary>Naive z: q = z₁₋α/₂, coverage 2·F_t,n−1(z₁₋α/₂) − 1.</summary>
    public MarkupString NaiveZQuantile { get; }

    /// <summary>The expected width: E[width] = 2·q·σ·c₄(n)/√n.</summary>
    public MarkupString ExpectedWidth { get; }

    /// <summary>The bias factor: c₄(n) = √(2/(n − 1))·Γ(n/2)/Γ((n − 1)/2).</summary>
    public MarkupString C4 { get; }

    /// <summary>The expectation of the unbiased variance: E[s²ₙ₋₁] = σ².</summary>
    public MarkupString ExpectedUnbiasedVariance { get; }

    /// <summary>The expectation of the biased variance: E[s²ₙ] = (n − 1)σ²/n.</summary>
    public MarkupString ExpectedBiasedVariance { get; }

    /// <summary>
    /// LAB04's Theory formulas (spec Q-017), both methods shown: x̄, s²ₙ₋₁ and s²ₙ, the interval
    /// x̄ ± q·s/√n, Student t's and naive z's quantile and coverage, E[width] with c₄(n), and
    /// E[s²ₙ₋₁] and E[s²ₙ].
    /// </summary>
    public IReadOnlyList<MarkupString> Lab04Theory { get; }

    // LAB05's Theory formulas (spec Q-020, LAB05 copy; DEC-121): the test statistic, the decision,
    // the p-value, the standardised effect, the power, the level and the two family rates.

    /// <summary>LAB05's test statistic: Z = √n·(x̄ − μ₀)/σ.</summary>
    public MarkupString Lab05TestStatistic { get; }

    /// <summary>LAB05's decision: reject H₀ when |Z| &gt; z₁₋α/₂.</summary>
    public MarkupString Lab05Rejection { get; }

    /// <summary>LAB05's p-value: p = 2·Φ(−|Z|).</summary>
    public MarkupString Lab05PValue { get; }

    /// <summary>LAB05's standardised effect: Δ = √n·(μ − μ₀)/σ.</summary>
    public MarkupString Lab05Delta { get; }

    /// <summary>LAB05's power: power(μ) = Φ(−z₁₋α/₂ + Δ) + Φ(−z₁₋α/₂ − Δ).</summary>
    public MarkupString Lab05Power { get; }

    /// <summary>LAB05's level: P(reject | H₀) = α.</summary>
    public MarkupString Lab05Level { get; }

    /// <summary>LAB05's family rate under H₀: P(at least one of m tests rejects | H₀) = 1 − (1 − α)ᵐ.</summary>
    public MarkupString Lab05FamilyRateNull { get; }

    /// <summary>LAB05's family rate at μ: P(at least one of m tests rejects | μ) = 1 − (1 − power(μ))ᵐ.</summary>
    public MarkupString Lab05FamilyRateAtMu { get; }

    /// <summary>
    /// LAB05's Theory formulas (spec Q-020, LAB05 copy): Z, the decision, the p-value, Δ, the power,
    /// the level and the two family rates (under H₀, then at μ), in that order.
    /// </summary>
    public IReadOnlyList<MarkupString> Lab05Theory { get; }

    // LAB06's Theory formulas (spec Q-022, LAB06 copy; DEC-146): the walk, its steps, the mean, the
    // variance, the position mass, the band and the arcsine density.

    /// <summary>LAB06's walk: S₀ = 0, Sₖ = ε₁ + … + εₖ.</summary>
    public MarkupString Lab06Walk { get; }

    /// <summary>LAB06's step: εᵢ = +1 with probability p, −1 otherwise.</summary>
    public MarkupString Lab06Step { get; }

    /// <summary>LAB06's mean: E[Sₖ] = k(2p − 1).</summary>
    public MarkupString Lab06Mean { get; }

    /// <summary>LAB06's variance: Var(Sₖ) = 4kp(1 − p).</summary>
    public MarkupString Lab06Variance { get; }

    /// <summary>LAB06's position mass: P(Sₖ = 2j − k) = C(k, j)·pʲ·(1 − p)ᵏ⁻ʲ.</summary>
    public MarkupString Lab06PositionMass { get; }

    /// <summary>LAB06's band: E[Sₖ] ± 2·√(4kp(1 − p)).</summary>
    public MarkupString Lab06Band { get; }

    /// <summary>LAB06's arcsine density: f(x) = 1/(π√(x(1 − x))).</summary>
    public MarkupString Lab06Arcsine { get; }

    /// <summary>
    /// LAB06's Theory formulas (spec Q-022, LAB06 copy): the walk, its steps, E[Sₖ], Var(Sₖ), the
    /// position mass, the band and the arcsine density, in that order.
    /// </summary>
    public IReadOnlyList<MarkupString> Lab06Theory { get; }

    // LAB07's Theory formulas (spec Q-024, LAB07 copy; DEC-168): both estimators, the expectation,
    // the variance per point of each estimator and the standard error.

    /// <summary>LAB07's hit-or-miss estimator: π̂ = 4·(hits/k).</summary>
    public MarkupString Lab07HitOrMiss { get; }

    /// <summary>LAB07's mean-value estimator: π̂ = (1/k)·Σ 4·√(1 − U₁²).</summary>
    public MarkupString Lab07MeanValue { get; }

    /// <summary>LAB07's expectation: E[π̂] = π.</summary>
    public MarkupString Lab07Expectation { get; }

    /// <summary>LAB07's hit-or-miss variance per point: v = 16·(π/4)(1 − π/4) ≈ 2.697.</summary>
    public MarkupString Lab07HitVariance { get; }

    /// <summary>LAB07's mean-value variance per point: v = 32/3 − π² ≈ 0.797.</summary>
    public MarkupString Lab07MeanValueVariance { get; }

    /// <summary>LAB07's standard error: SE(π̂) = √(v/k).</summary>
    public MarkupString Lab07StandardError { get; }

    /// <summary>
    /// LAB07's Theory formulas (spec Q-024, LAB07 copy): both estimators, E[π̂] = π, the variance
    /// per point of hit or miss and of mean value, and the standard error, in that order.
    /// </summary>
    public IReadOnlyList<MarkupString> Lab07Theory { get; }

    // LAB08's Theory formulas (spec Q-029, LAB08 copy; DEC-223): the Brownian motion from its
    // shocks, the price, its mean and variance, the band, the share below 0 and the GBM twin. A
    // ratio inside a script or an exponent is written with a slash on the baseline.

    /// <summary>LAB08's Brownian motion: W(t_k) = √(T/K)·(Z₁ + … + Z_k), Z_i ~ N(0, 1).</summary>
    public MarkupString Lab08Brownian { get; }

    /// <summary>LAB08's price: S_t = S₀ + νt + σW_t.</summary>
    public MarkupString Lab08Price { get; }

    /// <summary>LAB08's mean: E[S_t] = S₀ + νt.</summary>
    public MarkupString Lab08Mean { get; }

    /// <summary>LAB08's variance: Var(S_t) = σ²t.</summary>
    public MarkupString Lab08Variance { get; }

    /// <summary>LAB08's band: E[S_t] ± 2σ√t.</summary>
    public MarkupString Lab08Band { get; }

    /// <summary>LAB08's share below 0: P(S_t &lt; 0) = Φ(−(S₀ + νt)/(σ√t)).</summary>
    public MarkupString Lab08NegativeShare { get; }

    /// <summary>LAB08's GBM twin: S₀·exp((ν/S₀ − ½(σ/S₀)²)t + (σ/S₀)W_t).</summary>
    public MarkupString Lab08Gbm { get; }

    /// <summary>
    /// LAB08's Theory formulas (spec Q-029, LAB08 copy): the Brownian motion, the price, E[S_t],
    /// Var(S_t), the band, P(S_t &lt; 0) and the GBM twin, in that order.
    /// </summary>
    public IReadOnlyList<MarkupString> Lab08Theory { get; }

    // LAB09's Theory formulas (spec Q-031, LAB09 copy): the regression, the least-squares estimates,
    // the residual variance, the standard errors, the alpha's t, the theory R² and the CAPM. A sum
    // is written without limits, over the months so far.

    /// <summary>LAB09's regression: y_t = α + βx_t + ε_t.</summary>
    public MarkupString Lab09Regression { get; }

    /// <summary>LAB09's slope estimate: β̂ = Cov(x, y)/Var(x).</summary>
    public MarkupString Lab09BetaEstimate { get; }

    /// <summary>LAB09's intercept estimate: α̂ = ȳ − β̂x̄.</summary>
    public MarkupString Lab09AlphaEstimate { get; }

    /// <summary>LAB09's residual variance: s_e² = SSR/(n − 2).</summary>
    public MarkupString Lab09ResidualVariance { get; }

    /// <summary>LAB09's slope standard error: se(β̂) = s_e/√Σ(x − x̄)².</summary>
    public MarkupString Lab09BetaStandardError { get; }

    /// <summary>LAB09's intercept standard error: se(α̂) = s_e·√(1/n + x̄²/Σ(x − x̄)²).</summary>
    public MarkupString Lab09AlphaStandardError { get; }

    /// <summary>LAB09's alpha t-statistic: t = α̂/se(α̂).</summary>
    public MarkupString Lab09AlphaT { get; }

    /// <summary>LAB09's theory R²: R² = β²s_x²/(β²s_x² + s_ε²), labelled as theory.</summary>
    public MarkupString Lab09RSquared { get; }

    /// <summary>LAB09's CAPM: E[R_i] − R_f = β_i(E[R_m] − R_f).</summary>
    public MarkupString Lab09Capm { get; }

    /// <summary>
    /// LAB09's Theory formulas (spec Q-031, LAB09 copy): the regression, β̂, α̂, s_e², se(β̂), se(α̂),
    /// t, the theory R² and the CAPM, in that order.
    /// </summary>
    public IReadOnlyList<MarkupString> Lab09Theory { get; }

    // LAB10's Theory formulas (spec Q-035, LAB10 copy; doc 05): d₁ and d₂, the call and the put,
    // put-call parity, the price at maturity, the Monte Carlo estimate and its standard error. A
    // sum is written without limits, over the paths so far.

    /// <summary>LAB10's d₁ = (ln(S₀/K) + (r + ½σ²)T)/(σ√T).</summary>
    public MarkupString Lab10D1 { get; }

    /// <summary>LAB10's d₂ = d₁ − σ√T.</summary>
    public MarkupString Lab10D2 { get; }

    /// <summary>LAB10's call: C = S₀Φ(d₁) − Ke^{−rT}Φ(d₂).</summary>
    public MarkupString Lab10Call { get; }

    /// <summary>LAB10's put: P = Ke^{−rT}Φ(−d₂) − S₀Φ(−d₁).</summary>
    public MarkupString Lab10Put { get; }

    /// <summary>LAB10's put-call parity: C − P = S₀ − Ke^{−rT}.</summary>
    public MarkupString Lab10Parity { get; }

    /// <summary>LAB10's price at maturity: S_T = S₀·exp((r − ½σ²)T + σ√T·Z).</summary>
    public MarkupString Lab10TerminalPrice { get; }

    /// <summary>LAB10's Monte Carlo estimate: estimate = e^{−rT}·(1/n)Σ payoff_i.</summary>
    public MarkupString Lab10Estimate { get; }

    /// <summary>LAB10's standard error: SE = s/√n.</summary>
    public MarkupString Lab10StandardError { get; }

    /// <summary>
    /// LAB10's Theory formulas (spec Q-035, LAB10 copy): d₁, d₂, C, P, parity, S_T, the estimate and
    /// its standard error, in that order.
    /// </summary>
    public IReadOnlyList<MarkupString> Lab10Theory { get; }

    // LAB10's paper-section formulas (specs Q-051, Q-052): the model and the Black-Scholes
    // equation, after the essay and before the citation.

    /// <summary>LAB10's model: dS_t = μS_t dt + σS_t dW_t.</summary>
    public MarkupString Lab10Model { get; }

    /// <summary>
    /// LAB10's Black-Scholes equation, ∂V/∂t + ½σ²S² ∂²V/∂S² + rS ∂V/∂S − rV = 0, with V(T, S) = payoff(S),
    /// on two lines, each centred. μ is not in it.
    /// </summary>
    public MarkupString Lab10Pde { get; }

    /// <summary>LAB10's paper-section formulas (spec Q-052, P2): the model, then the PDE.</summary>
    public IReadOnlyList<MarkupString> Lab10Paper { get; }

    // LAB10's Hedging Theory formulas (spec Q-036, the copy's *Formulas*; doc 05): the
    // self-financing rule with costs, the cash growth, the hedge error at maturity and the
    // Kamal-Derman reference spread.

    /// <summary>LAB10's self-financing rule: ΔB = −(Δ_new − Δ_old)·S − κ·|Δ_new − Δ_old|·S, on two lines.</summary>
    public MarkupString Lab10HedgeSelfFinancing { get; }

    /// <summary>LAB10's cash growth over a step: B·e^{rΔt}.</summary>
    public MarkupString Lab10HedgeCashGrowth { get; }

    /// <summary>LAB10's hedge error at maturity: e = Δ·S_T + B_T − payoff.</summary>
    public MarkupString Lab10HedgeError { get; }

    /// <summary>LAB10's reference spread: sd(e) ≈ e^{rT}·√(π/4)·σ·vega/√n.</summary>
    public MarkupString Lab10HedgeReference { get; }

    /// <summary>
    /// LAB10's Hedging Theory formulas (spec Q-036): the self-financing rule, the cash growth, the
    /// hedge error and the reference spread, in that order.
    /// </summary>
    public IReadOnlyList<MarkupString> Lab10HedgeTheory { get; }

    // LAB11's Theory formulas (spec Q-038, the copy's *Formulas*; rule 7): the local volatility
    // family, the forward equation with its payoff, Dupire's formula and the implied volatility.
    // The true, implied and recovered volatilities' symbols appear only here, with real subscripts.

    /// <summary>LAB11's family: σ_loc(t, S) = σ₀(1 + s·tanh x + c·tanh² x)(1 + τt), x = ln(S/S₀), on two lines.</summary>
    public MarkupString Lab11Family { get; }

    /// <summary>LAB11's forward equation: ∂C/∂T = ½σ_loc²(T, K)K² ∂²C/∂K², C(0, K) = max(S₀ − K, 0), on two lines.</summary>
    public MarkupString Lab11Forward { get; }

    /// <summary>
    /// LAB11's Dupire formula: σ_loc²(T, K) = 2 ∂C/∂T / (K² ∂²C/∂K²), the division on the baseline
    /// so no fraction sits inside a fraction and no script reaches the second level.
    /// </summary>
    public MarkupString Lab11Dupire { get; }

    /// <summary>LAB11's implied volatility: C_BS(σ_imp) = C.</summary>
    public MarkupString Lab11Implied { get; }

    /// <summary>
    /// LAB11's Theory formulas (spec Q-038): the family, the forward equation, Dupire's formula and
    /// the implied volatility, in that order.
    /// </summary>
    public IReadOnlyList<MarkupString> Lab11Theory { get; }

    // LAB12's Theory formulas (spec Q-040, the copy's *Formulas*; LAB12-1): the characteristic
    // function, the damped transform, the call as an integral over frequencies, the grid relation and
    // the moment condition. The exponent of φ is written on the baseline with exp, so no script sits
    // inside a script.

    /// <summary>LAB12's characteristic function: φ(u) = exp(iu(ln S₀ + (r − ½σ²)T) − ½σ²u²T).</summary>
    public MarkupString Lab12CharacteristicFunction { get; }

    /// <summary>LAB12's damped transform: ψ(v) = e^{−rT} φ(v − (a + 1)i) / (a² + a − v² + i(2a + 1)v).</summary>
    public MarkupString Lab12DampedTransform { get; }

    /// <summary>LAB12's call as an integral: C(k) = (e^{−ak}/π) ∫₀^∞ Re[e^{−ivk} ψ(v)] dv.</summary>
    public MarkupString Lab12CallIntegral { get; }

    /// <summary>LAB12's grid relation: λη = 2π/N.</summary>
    public MarkupString Lab12GridRelation { get; }

    /// <summary>LAB12's moment condition (LAB12-1): E_Q[S_T^{a+1}] &lt; ∞.</summary>
    public MarkupString Lab12MomentCondition { get; }

    /// <summary>
    /// LAB12's Theory formulas (spec Q-040): φ, ψ, the call integral, the grid relation and the
    /// moment condition, in that order.
    /// </summary>
    public IReadOnlyList<MarkupString> Lab12Theory { get; }

    // LAB13's Theory formulas (spec Q-064, the copy's *Formulas*): covariance, ρ, the covariance
    // matrix Σ, the Cholesky factor L, the construction from (Z₁, Z₂), the normal family's
    // conditional distribution and the sample r with the n-ary sum sign, never the matrix letter Σ.
    // No formula adds a FormulaText word.

    /// <summary>LAB13's covariance: Cov(X, Y) = E[(X − μₓ)(Y − μᵧ)].</summary>
    public MarkupString Lab13Covariance { get; }

    /// <summary>LAB13's correlation: ρ = Cov(X, Y)/(σₓσᵧ).</summary>
    public MarkupString Lab13Correlation { get; }

    /// <summary>LAB13's covariance matrix: Σ = [[σₓ², ρσₓσᵧ], [ρσₓσᵧ, σᵧ²]].</summary>
    public MarkupString Lab13CovarianceMatrix { get; }

    /// <summary>LAB13's Cholesky factor: L = [[σₓ, 0], [ρσᵧ, σᵧ√(1 − ρ²)]].</summary>
    public MarkupString Lab13Cholesky { get; }

    /// <summary>LAB13's construction: (X, Y)ᵀ = L·(Z₁, Z₂)ᵀ.</summary>
    public MarkupString Lab13Construction { get; }

    /// <summary>LAB13's conditional distribution for the normal family: Y | X = x ~ N(ρσᵧx/σₓ, σᵧ²(1 − ρ²)).</summary>
    public MarkupString Lab13Conditional { get; }

    /// <summary>
    /// LAB13's sample correlation: r = ∑ᵢ(xᵢ − x̄)(yᵢ − ȳ)/√(∑ᵢ(xᵢ − x̄)²·∑ᵢ(yᵢ − ȳ)²), with the n-ary
    /// sum sign (U+2211).
    /// </summary>
    public MarkupString Lab13SampleCorrelation { get; }

    /// <summary>
    /// LAB13's Theory formulas (spec Q-064): Cov, ρ, Σ, L, the construction, the conditional
    /// distribution and r, in that order.
    /// </summary>
    public IReadOnlyList<MarkupString> Lab13Theory { get; }

    // LAB14's Theory formulas (spec Q-066, the copy's *Theory block*): the model, SSE, both
    // estimates, the SSE bowl, the residual variance, both standard errors, t and the leverage, with
    // the n-ary sum sign (U+2211). The leverage is the word "leverage", never h, which is the
    // heteroskedasticity: FormulaText.Leverage.

    /// <summary>LAB14's model: y = b₀ + b₁x + ε, ε ~ N(0, s²(1 + h|x|)²), on two lines.</summary>
    public MarkupString Lab14Model { get; }

    /// <summary>LAB14's sum of squared errors of a line: SSE(c₀, c₁) = ∑ᵢ(yᵢ − c₀ − c₁xᵢ)².</summary>
    public MarkupString Lab14Sse { get; }

    /// <summary>LAB14's least-squares slope: b̂₁ = ∑ᵢ(xᵢ − x̄)(yᵢ − ȳ)/∑ᵢ(xᵢ − x̄)².</summary>
    public MarkupString Lab14SlopeEstimate { get; }

    /// <summary>LAB14's least-squares intercept: b̂₀ = ȳ − b̂₁x̄.</summary>
    public MarkupString Lab14InterceptEstimate { get; }

    /// <summary>
    /// LAB14's SSE bowl: SSE(c₀, c₁) = SSE(b̂₀, b̂₁) + n(b̂₀ − c₀ + (b̂₁ − c₁)x̄)² + (b̂₁ − c₁)²∑ᵢ(xᵢ − x̄)², on
    /// three lines.
    /// </summary>
    public MarkupString Lab14SseDecomposition { get; }

    /// <summary>LAB14's residual variance: s_e² = SSE/(n − 2).</summary>
    public MarkupString Lab14ResidualVariance { get; }

    /// <summary>LAB14's slope standard error: se(b̂₁) = s_e/√∑ᵢ(xᵢ − x̄)².</summary>
    public MarkupString Lab14SlopeStandardError { get; }

    /// <summary>LAB14's intercept standard error: se(b̂₀) = s_e·√(1/n + x̄²/∑ᵢ(xᵢ − x̄)²).</summary>
    public MarkupString Lab14InterceptStandardError { get; }

    /// <summary>LAB14's slope t: t = b̂₁/se(b̂₁).</summary>
    public MarkupString Lab14SlopeT { get; }

    /// <summary>LAB14's leverage of the extra point: leverage = 1/n + (xₒ − x̄)²/∑ᵢ(xᵢ − x̄)².</summary>
    public MarkupString Lab14Leverage { get; }

    /// <summary>
    /// LAB14's Theory formulas (spec Q-066), in the copy's order: the model, SSE, b̂₁, b̂₀, the SSE
    /// bowl, s_e², se(b̂₁), se(b̂₀), t and the leverage.
    /// </summary>
    public IReadOnlyList<MarkupString> Lab14Theory { get; }

    // LAB15's formulas (spec Q-069, the copy's *Formulas*; rule 11): the dynamics, Heston's price
    // and Lewis's single integral. The note under the price and the lead of the integral are
    // Lab15Text's.

    /// <summary>
    /// LAB15's dynamics under Q, one equation per centred line: dS = r S dt + √v S dW^S,
    /// dv = κ(θ − v) dt + ξ √v dW^v, dW^S dW^v = ρ dt.
    /// </summary>
    public MarkupString Lab15Dynamics { get; }

    /// <summary>LAB15's call price as Heston wrote it: C = S₀ P₁ − K e^{−rT} P₂.</summary>
    public MarkupString Lab15Price { get; }

    /// <summary>
    /// LAB15's call price as one integral (Lewis), on two lines: C = S₀ − (√(F K) e^{−rT} / π) ∫₀^∞
    /// Re[e^{i u ln(F/K)} φ(u − i/2)] / (u² + 1/4) du, F = S₀ e^{rT}.
    /// </summary>
    public MarkupString Lab15LewisIntegral { get; }

    /// <summary>LAB15's formulas (spec Q-069), in the copy's order: the dynamics, Heston's price and Lewis's integral.</summary>
    public IReadOnlyList<MarkupString> Lab15Theory { get; }

    /// <summary>Every formula above, for a check that each one is well-formed MathML Core.</summary>
    public IReadOnlyList<MarkupString> All { get; }

    /// <summary>
    /// The Theory block's formulas for <paramref name="distribution"/>: its density or mass, then
    /// its mean and variance (the Poisson's in one formula).
    /// </summary>
    public DistributionFormulas For(Lab01Distribution distribution) => distribution switch
    {
        Lab01Distribution.Normal => new(NormalDensity, [NormalMean, NormalVariance]),
        Lab01Distribution.Uniform => new(UniformDensity, [UniformMean, UniformVariance]),
        Lab01Distribution.Exponential => new(ExponentialDensity, [ExponentialMean, ExponentialVariance]),
        Lab01Distribution.Binomial => new(BinomialMass, [BinomialMean, BinomialVariance]),
        Lab01Distribution.Poisson => new(PoissonMass, [PoissonMeanAndVariance]),
        _ => throw new ArgumentOutOfRangeException(nameof(distribution), distribution, "Unknown distribution."),
    };

    /// <summary>
    /// LAB02's Theory formulas for <paramref name="distribution"/> (spec Q-011, Q11): the running
    /// mean and the band, then E[X] and σ of the selected distribution only; for Cauchy the running
    /// mean alone - no band formula, no E[X] and no σ (they are undefined).
    /// </summary>
    public IReadOnlyList<MarkupString> Lab02Theory(Lab02Distribution distribution) => distribution switch
    {
        Lab02Distribution.Normal => [RunningMean, Band, NormalMean, Lab02NormalStandardDeviation],
        Lab02Distribution.Uniform => [RunningMean, Band, UniformMean, Lab02UniformStandardDeviation],
        Lab02Distribution.Exponential => [RunningMean, Band, ExponentialMean, Lab02ExponentialStandardDeviation],
        Lab02Distribution.Binomial => [RunningMean, Band, BinomialMean, Lab02BinomialStandardDeviation],
        Lab02Distribution.Poisson => [RunningMean, Band, Lab02PoissonMean, Lab02PoissonStandardDeviation],
        Lab02Distribution.Cauchy => [RunningMean],
        _ => throw new ArgumentOutOfRangeException(nameof(distribution), distribution, "Unknown distribution."),
    };

    /// <summary>
    /// LAB03's Theory formulas for <paramref name="distribution"/> (spec Q-014): Z = √n·(x̄ − μ)/σ,
    /// the skewness of Z = γ₁/√n and its excess kurtosis = γ₂/n, then the mean, the standard
    /// deviation, γ₁ and γ₂ of the selected source only.
    /// </summary>
    public IReadOnlyList<MarkupString> Lab03Theory(Lab03Distribution distribution) => distribution switch
    {
        Lab03Distribution.Normal => Lab03(NormalMean, Lab02NormalStandardDeviation, SkewnessZero, NormalExcessKurtosis),
        Lab03Distribution.Uniform => Lab03(UniformMean, Lab02UniformStandardDeviation, SkewnessZero, UniformExcessKurtosis),
        Lab03Distribution.Exponential =>
            Lab03(ExponentialMean, Lab02ExponentialStandardDeviation, ExponentialSkewness, ExponentialExcessKurtosis),
        Lab03Distribution.Binomial =>
            Lab03(BinomialMean, Lab02BinomialStandardDeviation, BinomialSkewness, BinomialExcessKurtosis),
        Lab03Distribution.Poisson =>
            Lab03(Lab02PoissonMean, Lab02PoissonStandardDeviation, PoissonSkewness, PoissonExcessKurtosis),
        _ => throw new ArgumentOutOfRangeException(nameof(distribution), distribution, "Unknown distribution."),
    };

    private MarkupString[] Lab03(
        MarkupString mean, MarkupString standardDeviation, MarkupString skewness, MarkupString excessKurtosis) =>
        [StandardisedMean, StandardisedSkewness, StandardisedExcessKurtosis, mean, standardDeviation, skewness, excessKurtosis];

    // A LAB05 family rate: P(at least one of m tests rejects | condition) = 1 − (1 − rate)ᵐ.
    private MarkupString FamilyRate(string condition, string rate) => BlockTwoLines(
        "<mi>P</mi><mo>(</mo>" + Word(words.AtLeastOneOf) + "<mspace width=\"0.25em\"></mspace><mi>m</mi>"
        + "<mspace width=\"0.25em\"></mspace>" + Word(words.TestsRejects) + "<mo>|</mo>" + condition + "<mo>)</mo>",
        EqualsSign + "<mn>1</mn>" + Minus
        + "<msup><mrow><mo>(</mo><mn>1</mn>" + Minus + rate + "<mo>)</mo></mrow><mi>m</mi></msup>");

    // LAB09's E[R_i] and E[R_m]: the expected return of asset i or of the market.
    private static string ExpectedReturn(string index) =>
        "<mi mathvariant=\"normal\">E</mi><mo stretchy=\"false\">[</mo><msub><mi>R</mi>" + index + "</msub>"
        + "<mo stretchy=\"false\">]</mo>";

    // A 2 x 2 matrix in parentheses, row by row, in display style like every other table here
    // (DEC-424); the parentheses stretch over both rows.
    private static string Matrix(string a11, string a12, string a21, string a22) =>
        "<mrow><mo>(</mo><mtable displaystyle=\"true\"><mtr><mtd>" + a11 + "</mtd><mtd>" + a12 + "</mtd></mtr>"
        + "<mtr><mtd>" + a21 + "</mtd><mtd>" + a22 + "</mtd></mtr></mtable><mo>)</mo></mrow>";

    // LAB14's SSE of the line with intercept a and slope b: "SSE(a, b)".
    private static string SseOf(string intercept, string slope) =>
        "<mi>SSE</mi><mo>(</mo>" + intercept + "<mo separator=\"true\">,</mo>" + slope + "<mo>)</mo>";

    // A standard error: "se(b̂₁)". Its parentheses do not stretch: beside a fraction they would grow to
    // the fraction's height, not the estimate's.
    private static string StandardErrorOf(string estimate) =>
        "<mi>se</mi><mo stretchy=\"false\">(</mo>" + estimate + "<mo stretchy=\"false\">)</mo>";

    // A prose word of FormulaText as an mtext, XML-escaped (spec Q-060, R5).
    private static string Word(string word) => "<mtext>" + Escape(word) + "</mtext>";

    // An annotation after a formula, a prose word in parentheses: "(hit or miss)".
    private static string Annotation(string word) => "<mtext>(" + Escape(word) + ")</mtext>";

    private static string Escape(string text) =>
        text.Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal);

    private static MarkupString Block(string content) => new(Open + "block\"><mrow>" + content + "</mrow></math>");

    // A block formula too wide for its column, broken onto two lines (spec Q-027, rule 12,
    // DEC-196): one <math> (two would be announced as two formulas), its lines the rows of a
    // one-column table, the second indented 1em; app.css left-aligns them, since columnalign is
    // not in MathML Core. Every table here is in display style (spec Q-052, S1, DEC-424): MathML
    // Core's UA stylesheet makes an mtable compact, which would shrink its fractions.
    private static MarkupString BlockTwoLines(string first, string second) => new(
        Open + "block\"><mrow><mtable class=\"quant-formula-lines\" displaystyle=\"true\"><mtr><mtd>" + first + "</mtd></mtr>"
        + "<mtr><mtd>" + Gap + second + "</mtd></mtr></mtable></mrow></math>");

    // A block formula too wide for two lines (LAB14's SSE bowl), broken onto three as
    // BlockTwoLines breaks onto two: the second and third lines indented 1em.
    private static MarkupString BlockThreeLines(string first, string second, string third) => new(
        Open + "block\"><mrow><mtable class=\"quant-formula-lines\" displaystyle=\"true\"><mtr><mtd>" + first + "</mtd></mtr>"
        + "<mtr><mtd>" + Gap + second + "</mtd></mtr><mtr><mtd>" + Gap + third + "</mtd></mtr></mtable></mrow></math>");

    // A system of equations, one per line, each line centred (app.css), so every line shares
    // the axis of the block formulas around it; in display style like every other table here
    // (DEC-424).
    private static MarkupString BlockCentredLines(params string[] lines) => new(
        Open + "block\"><mrow><mtable class=\"quant-formula-centred\" displaystyle=\"true\">"
        + string.Concat(lines.Select(line => "<mtr><mtd>" + line + "</mtd></mtr>"))
        + "</mtable></mrow></math>");

    private static MarkupString Inline(string content) => new(Open + "inline\"><mrow>" + content + "</mrow></math>");
}

/// <summary>A distribution's formulas: its density or mass (block) and its moments (inline).</summary>
public sealed record DistributionFormulas(MarkupString Density, IReadOnlyList<MarkupString> Moments);
