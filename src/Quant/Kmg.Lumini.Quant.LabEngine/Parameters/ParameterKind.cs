namespace Kmg.Lumini.Quant.LabEngine.Parameters;

/// <summary>The kind of value a parameter holds.</summary>
public enum ParameterKind
{
    /// <summary>A finite real number.</summary>
    Real,

    /// <summary>A whole number.</summary>
    Integer,

    /// <summary>The index of one of the parameter's choices.</summary>
    Choice,
}
