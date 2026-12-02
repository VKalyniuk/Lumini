namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB15's quadrature constants (spec Q-067 Types, Domain 2): the 16-point Gauss-Legendre rule on
/// (0, 1) every panel uses, the panel widths and the tail check's tolerance and panel cap.
/// </summary>
internal static class Lab15Quadrature
{
    /// <summary>The number of Gauss-Legendre nodes in one panel.</summary>
    public const int PanelNodeCount = 16;

    /// <summary>The width cap from the oscillation, <c>12 / k-hat</c>.</summary>
    public const double OscillationWidth = 12;

    /// <summary>The width cap from the decay, <c>4 / s</c>, <c>s = sqrt(v-bar T)</c>.</summary>
    public const double DecayWidth = 4;

    /// <summary>The tail check stops a node set once its tail bound is at most this, times S0.</summary>
    public const double TailTolerance = 1e-14;

    /// <summary>The most panels a node set has; a set stopped here carries a positive truncation bound.</summary>
    public const int MaxPanels = 512;

    /// <summary>The 16 Gauss-Legendre nodes on (0, 1), ascending, as 17-digit literals.</summary>
    public static readonly double[] Nodes =
    [
        0.0052995325041750337,
        0.027712488463383712,
        0.067184398806084128,
        0.12229779582249848,
        0.19106187779867813,
        0.27099161117138631,
        0.35919822461037054,
        0.45249374508118128,
        0.54750625491881872,
        0.64080177538962946,
        0.72900838882861369,
        0.80893812220132187,
        0.87770220417750152,
        0.93281560119391587,
        0.97228751153661629,
        0.99470046749582497,
    ];

    /// <summary>The weights of <see cref="Nodes"/> on (0, 1), symmetric, summing to 1.</summary>
    public static readonly double[] Weights =
    [
        0.013576229705877047,
        0.031126761969323946,
        0.047579255841246392,
        0.062314485627766936,
        0.074797994408288366,
        0.084578259697501269,
        0.091301707522461794,
        0.094725305227534248,
        0.094725305227534248,
        0.091301707522461794,
        0.084578259697501269,
        0.074797994408288366,
        0.062314485627766936,
        0.047579255841246392,
        0.031126761969323946,
        0.013576229705877047,
    ];
}
