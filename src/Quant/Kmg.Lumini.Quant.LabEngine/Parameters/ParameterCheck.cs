namespace Kmg.Lumini.Quant.LabEngine.Parameters;

/// <summary>The outcome of checking one parameter value (UX-14).</summary>
public enum ParameterCheck
{
    /// <summary>The value is valid.</summary>
    Valid,

    /// <summary>The value is not finite, or lies outside <c>[Min, Max]</c>.</summary>
    OutOfRange,

    /// <summary>The value of an <see cref="ParameterKind.Integer"/> parameter is not a whole number.</summary>
    NotInteger,

    /// <summary>The value of a <see cref="ParameterKind.Choice"/> parameter is not a choice index.</summary>
    NotAChoice,

    /// <summary>The value breaks a <see cref="Constraint"/> or a <see cref="ProductLimit"/> whose two ends apply.</summary>
    ConstraintViolated,
}
