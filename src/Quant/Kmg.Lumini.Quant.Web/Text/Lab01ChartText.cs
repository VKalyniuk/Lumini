namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// Every string LAB01's chart renders (spec Q-059, R16), moved from <see cref="Lab01Text"/>: the
/// chart's accessible name and its four axis titles. The home page's hero draws the same chart,
/// so these are Home's copy as well as the LAB01 page's. The class is English; a translation is a
/// subclass that overrides every virtual member (spec Q-059, R11). The y titles have measured
/// widths in <see cref="ChartTitleWidths"/>.
/// </summary>
public class Lab01ChartText
{
    /// <summary>The accessible name of the chart.</summary>
    public virtual string ChartLabel => "Histogram of the sample with the theory";

    /// <summary>The x-axis label.</summary>
    public virtual string AxisX => "Value x";

    /// <summary>The y-axis label for density.</summary>
    public virtual string AxisYDensity => "Density";

    /// <summary>The y-axis label for frequency.</summary>
    public virtual string AxisYFrequency => "Frequency (share of observations)";

    /// <summary>The y-axis label for probability mass.</summary>
    public virtual string AxisYProbabilityMass => "Probability mass";
}
