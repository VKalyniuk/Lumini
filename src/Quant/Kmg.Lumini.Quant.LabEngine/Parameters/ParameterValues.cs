namespace Kmg.Lumini.Quant.LabEngine.Parameters;

/// <summary>
/// An immutable value for every parameter of a lab, applying or not, so switching a choice back
/// restores the other values within a session (DEC-29). Equality is by value over every id.
/// Values are not checked here: <see cref="LabDefinition.Check"/> and
/// <see cref="LabDefinition.Violations"/> decide validity.
/// </summary>
public sealed class ParameterValues : IEquatable<ParameterValues>
{
    private readonly Dictionary<string, int> _index;
    private readonly double[] _values;

    internal ParameterValues(IReadOnlyList<string> ids, IReadOnlyList<double> values)
    {
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(values);
        if (ids.Count != values.Count)
        {
            throw new ArgumentException("Every id needs exactly one value.", nameof(values));
        }

        _index = new Dictionary<string, int>(ids.Count, StringComparer.Ordinal);
        _values = new double[ids.Count];
        for (var i = 0; i < ids.Count; i++)
        {
            if (!_index.TryAdd(ids[i], i))
            {
                throw new ArgumentException($"The parameter id '{ids[i]}' is given twice.", nameof(ids));
            }

            _values[i] = values[i];
        }
    }

    private ParameterValues(Dictionary<string, int> index, double[] values)
    {
        _index = index;
        _values = values;
    }

    /// <summary>The value of parameter <paramref name="id"/>; an unknown id throws.</summary>
    public double this[string id] => _values[IndexOf(id)];

    /// <summary>A copy with parameter <paramref name="id"/> set to <paramref name="value"/>; an unknown id throws.</summary>
    public ParameterValues With(string id, double value)
    {
        var i = IndexOf(id);
        var values = (double[])_values.Clone();
        values[i] = value;
        return new ParameterValues(_index, values);
    }

    /// <inheritdoc />
    public bool Equals(ParameterValues? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (other._index.Count != _index.Count)
        {
            return false;
        }

        foreach (var (id, i) in _index)
        {
            if (!other._index.TryGetValue(id, out var j) || !_values[i].Equals(other._values[j]))
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as ParameterValues);

    /// <summary>
    /// A hash over the values only, independent of the ids' order (string hash codes are
    /// banned in the engine; equal instances still hash equally).
    /// </summary>
    public override int GetHashCode()
    {
        var hash = _values.Length;
        foreach (var value in _values)
        {
            hash = unchecked(hash + value.GetHashCode());
        }

        return hash;
    }

    private int IndexOf(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return _index.TryGetValue(id, out var i)
            ? i
            : throw new ArgumentException($"Unknown parameter id '{id}'.", nameof(id));
    }
}
