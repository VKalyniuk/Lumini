namespace Kmg.Lumini.Quant.LabEngine.Parameters;

/// <summary>
/// A "Try this" experiment: a set of parameter values and what happens to progress. Applying it
/// overwrites the listed ids and keeps every other value; <see cref="ProgressDirective.End"/>
/// sets progress to the new size, <see cref="ProgressDirective.Keep"/> keeps it clamped.
/// </summary>
public sealed record TryThis(string Id, IReadOnlyDictionary<string, double> Values, ProgressDirective Progress)
{
    /// <summary><paramref name="current"/> with the listed ids overwritten; an unknown id throws.</summary>
    public ParameterValues ApplyTo(ParameterValues current) => Preset.Overwrite(current, Values);

    /// <summary>
    /// The progress after applying the experiment: <paramref name="newSize"/> for
    /// <see cref="ProgressDirective.End"/>, else <paramref name="currentProgress"/> clamped to
    /// <c>0..newSize</c>. A negative <paramref name="newSize"/> throws.
    /// </summary>
    public int ProgressAfter(int currentProgress, int newSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(newSize);
        return Progress == ProgressDirective.End ? newSize : Math.Clamp(currentProgress, 0, newSize);
    }
}
