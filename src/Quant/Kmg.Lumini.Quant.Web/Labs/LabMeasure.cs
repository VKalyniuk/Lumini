namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The measure a chart or readout depends on (FIN-03, spec Q-042): a lab maps its own measure to
/// it for <see cref="LabMeasureBadge"/>, <see cref="LabMeasurePillSvg"/> and the stage's pill.
/// </summary>
public enum LabMeasure
{
    /// <summary>The real-world measure P, in the <c>measure-p</c> colour.</summary>
    P,

    /// <summary>The risk-neutral measure Q, in the <c>measure-q</c> colour.</summary>
    Q,
}
