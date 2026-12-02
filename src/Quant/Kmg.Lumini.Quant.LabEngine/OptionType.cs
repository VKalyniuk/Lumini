namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>A European option's type (LAB10, LAB11 and LAB12).</summary>
public enum OptionType
{
    /// <summary>The right to buy at the strike: payoff <c>max(S_T - K, 0)</c>.</summary>
    Call,

    /// <summary>The right to sell at the strike: payoff <c>max(K - S_T, 0)</c>.</summary>
    Put,
}
