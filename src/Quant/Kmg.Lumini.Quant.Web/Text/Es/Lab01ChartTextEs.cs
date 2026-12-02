namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// The strings LAB01's chart renders, in Spanish (spec Q-059, R16; the copy file's hero chart
/// strings). The y titles have measured widths in <see cref="ChartTitleWidths"/> (R19).
/// </summary>
public sealed class Lab01ChartTextEs : Lab01ChartText
{
    /// <inheritdoc />
    public override string ChartLabel => "Histograma de la muestra con la teoría";

    /// <inheritdoc />
    public override string AxisX => "Valor x";

    /// <inheritdoc />
    public override string AxisYDensity => "Densidad";

    /// <inheritdoc />
    public override string AxisYFrequency => "Frecuencia relativa";

    /// <inheritdoc />
    public override string AxisYProbabilityMass => "Masa de probabilidad";
}
