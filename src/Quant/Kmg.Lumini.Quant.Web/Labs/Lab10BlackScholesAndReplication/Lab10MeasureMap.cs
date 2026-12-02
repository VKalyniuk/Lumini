using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB10's measure as the badge's (spec Q-035, rule 9; FIN-03): tab B's <see cref="Lab10Measure"/>
/// to the <see cref="LabMeasure"/> that <see cref="LabMeasureBadge"/>, <see cref="LabMeasurePillSvg"/>
/// and the stage's pill read. Tab A is always <see cref="LabMeasure.Q"/>.
/// </summary>
public static class Lab10MeasureMap
{
    /// <summary>The badge measure of <paramref name="measure"/>: Q for Q, P for P.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="measure"/> is not a defined value.</exception>
    public static LabMeasure ToLabMeasure(this Lab10Measure measure) => measure switch
    {
        Lab10Measure.Q => LabMeasure.Q,
        Lab10Measure.P => LabMeasure.P,
        _ => throw new ArgumentOutOfRangeException(nameof(measure), measure, "Not a LAB10 measure."),
    };
}
