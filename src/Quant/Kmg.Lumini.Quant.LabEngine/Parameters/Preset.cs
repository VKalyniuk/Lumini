namespace Kmg.Lumini.Quant.LabEngine.Parameters;

/// <summary>
/// A named set of parameter values. Applying it overwrites the listed ids and keeps every other
/// value; it keeps progress (the page clamps progress to the new size, ENG-13).
/// </summary>
public sealed record Preset(string Id, IReadOnlyDictionary<string, double> Values)
{
    /// <summary><paramref name="current"/> with the listed ids overwritten; an unknown id throws.</summary>
    public ParameterValues ApplyTo(ParameterValues current) => Overwrite(current, Values);

    internal static ParameterValues Overwrite(ParameterValues current, IReadOnlyDictionary<string, double> values)
    {
        ArgumentNullException.ThrowIfNull(current);
        var result = current;
        foreach (var (id, value) in values)
        {
            result = result.With(id, value);
        }

        return result;
    }
}
