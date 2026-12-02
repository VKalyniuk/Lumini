namespace Kmg.Lumini.Quant.LabEngine.Parameters;

/// <summary>
/// A limit on the product of two <see cref="ParameterKind.Integer"/> parameters: it holds when
/// <c>first * second &lt;= Max</c>, and is checked only when both ends apply. A link that breaks
/// it resets <see cref="SecondId"/> when that came from the query, else <see cref="FirstId"/>.
/// </summary>
public sealed record ProductLimit(string FirstId, string SecondId, double Max)
{
    /// <summary>Whether the limit holds for the given first and second values.</summary>
    public bool Holds(double first, double second) => first * second <= Max;
}
