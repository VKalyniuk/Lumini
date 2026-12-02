namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// The prose words inside the formulas, in Spanish, for every lab (spec Q-060, R7; DEC-444): the
/// glossary's formula-word table. Notation words stay literal in <see cref="Formulas"/>.
/// </summary>
public sealed class FormulaTextEs : FormulaText
{
    /// <inheritdoc />
    public override string For => "para";

    /// <inheritdoc />
    public override string Otherwise => "en otro caso";

    /// <inheritdoc />
    public override string Frequency => "frecuencia relativa";

    /// <inheritdoc />
    public override string Density => "densidad";

    /// <inheritdoc />
    public override string Count => "recuento";

    /// <inheritdoc />
    public override string BinWidth => "ancho del intervalo";

    /// <inheritdoc />
    public override string SkewnessOf => "asimetría de";

    /// <inheritdoc />
    public override string ExcessKurtosisOf => "exceso de curtosis de";

    /// <inheritdoc />
    public override string StudentT => "t de Student:";

    /// <inheritdoc />
    public override string NaiveZ => "z ingenuo:";

    /// <inheritdoc />
    public override string Coverage => "cobertura";

    /// <inheritdoc />
    public override string Width => "ancho";

    /// <inheritdoc />
    public override string Reject => "rechazar";

    /// <inheritdoc />
    public override string When => "si";

    /// <inheritdoc />
    public override string Power => "potencia";

    /// <inheritdoc />
    public override string AtLeastOneOf => "al menos uno de los";

    /// <inheritdoc />
    public override string TestsRejects => "contrastes rechaza";

    /// <inheritdoc />
    public override string WithProbability => "con probabilidad";

    /// <inheritdoc />
    public override string Hits => "aciertos";

    /// <inheritdoc />
    public override string HitOrMiss => "acierto o fallo";

    /// <inheritdoc />
    public override string MeanValue => "valor medio";

    /// <inheritdoc />
    public override string Gbm => "MBG";

    /// <inheritdoc />
    public override string Theory => "teoría";

    /// <inheritdoc />
    public override string Estimate => "estimación";

    /// <inheritdoc />
    public override string Leverage => "palanca";
}
