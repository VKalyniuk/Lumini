namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>LAB10's simulation measure on tab B; the value is the choice index of the <c>measure</c> parameter.</summary>
public enum Lab10Measure
{
    /// <summary><c>q</c>, index 0: the risk-neutral measure, drift <c>r</c>.</summary>
    Q = 0,

    /// <summary><c>p</c>, index 1: the real-world measure, drift <c>mu</c>.</summary>
    P = 1,
}
