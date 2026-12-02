namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// The prose words inside the formulas, in Ukrainian, for every lab (spec Q-060, R7; DEC-444): the
/// glossary's formula-word table. Notation words stay literal in <see cref="Formulas"/>.
/// </summary>
public sealed class FormulaTextUk : FormulaText
{
    /// <inheritdoc />
    public override string For => "для";

    /// <inheritdoc />
    public override string Otherwise => "інакше";

    /// <inheritdoc />
    public override string Frequency => "відносна частота";

    /// <inheritdoc />
    public override string Density => "щільність";

    /// <inheritdoc />
    public override string Count => "кількість";

    /// <inheritdoc />
    public override string BinWidth => "ширина інтервалу";

    /// <inheritdoc />
    public override string SkewnessOf => "асиметрія";

    /// <inheritdoc />
    public override string ExcessKurtosisOf => "ексцес";

    /// <inheritdoc />
    public override string StudentT => "t Стьюдента:";

    /// <inheritdoc />
    public override string NaiveZ => "наївне z:";

    /// <inheritdoc />
    public override string Coverage => "покриття";

    /// <inheritdoc />
    public override string Width => "ширина";

    /// <inheritdoc />
    public override string Reject => "відхилити";

    /// <inheritdoc />
    public override string When => "коли";

    /// <inheritdoc />
    public override string Power => "потужність";

    /// <inheritdoc />
    public override string AtLeastOneOf => "хоча б один із";

    /// <inheritdoc />
    public override string TestsRejects => "тестів відхиляє";

    /// <inheritdoc />
    public override string WithProbability => "з імовірністю";

    /// <inheritdoc />
    public override string Hits => "влучання";

    /// <inheritdoc />
    public override string HitOrMiss => "влучання чи промах";

    /// <inheritdoc />
    public override string MeanValue => "середнє значення";

    /// <inheritdoc />
    public override string Gbm => "ГБР";

    /// <inheritdoc />
    public override string Theory => "теорія";

    /// <inheritdoc />
    public override string Estimate => "оцінка";

    /// <inheritdoc />
    public override string Leverage => "важіль";
}
