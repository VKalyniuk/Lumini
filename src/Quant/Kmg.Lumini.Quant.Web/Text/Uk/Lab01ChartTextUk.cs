namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// The strings LAB01's chart renders, in Ukrainian (spec Q-059, R16; the copy file's hero chart
/// strings). The y titles have measured widths in <see cref="ChartTitleWidths"/> (R19).
/// </summary>
public sealed class Lab01ChartTextUk : Lab01ChartText
{
    /// <inheritdoc />
    public override string ChartLabel => "Гістограма вибірки з теоретичною кривою";

    /// <inheritdoc />
    public override string AxisX => "Значення x";

    /// <inheritdoc />
    public override string AxisYDensity => "Щільність";

    /// <inheritdoc />
    public override string AxisYFrequency => "Відносна частота";

    /// <inheritdoc />
    public override string AxisYProbabilityMass => "Імовірність";
}
