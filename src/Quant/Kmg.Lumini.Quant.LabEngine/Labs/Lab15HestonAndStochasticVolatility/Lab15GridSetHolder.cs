namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// The grid set of maturity T at unit spot for one grid key (spec Q-071 rule 13), shared by smile
/// item 40 (<c>T (40 / 40.0)</c> is exactly T) and the theory's <see cref="Lab15Theory.AtmVolatility"/>,
/// so a model change builds it once, whichever reads it first. Item 40 steps its
/// <see cref="Builder"/>; <see cref="Set"/> completes that same builder without a budget. Mutable,
/// single owner: the run that created it, replaced when the grid key changes.
/// </summary>
internal sealed class Lab15GridSetHolder
{
    private readonly Action? _built;
    private Lab15Nodes.Builder? _builder;
    private Lab15Nodes? _set;

    /// <summary>
    /// The holder of the grid set of <paramref name="unitModel"/> at <paramref name="maturity"/>;
    /// <paramref name="built"/> runs once, when the set is built.
    /// </summary>
    public Lab15GridSetHolder(in Lab15Model unitModel, double maturity, Action? built = null)
    {
        Model = unitModel;
        Maturity = maturity;
        _built = built;
    }

    /// <summary>The model at unit spot the set is of.</summary>
    public Lab15Model Model { get; }

    /// <summary>The maturity T the set is of.</summary>
    public double Maturity { get; }

    /// <summary>True once the set is built.</summary>
    public bool IsBuilt => _set is not null;

    /// <summary>The builder of the set, started on first read; item 40 steps it until it is complete.</summary>
    /// <exception cref="InvalidOperationException">The set is built.</exception>
    public Lab15Nodes.Builder Builder =>
        _set is null
            ? _builder ??= Lab15Nodes.Builder.ForGrid(Model, Maturity)
            : throw new InvalidOperationException("The grid set is built.");

    /// <summary>The set, completing the builder without a budget when it is not complete; the same instance on every read.</summary>
    public Lab15Nodes Set
    {
        get
        {
            if (_set is null)
            {
                var builder = _builder ?? Lab15Nodes.Builder.ForGrid(Model, Maturity);
                builder.Step(int.MaxValue);
                _set = builder.Build();
                _builder = null;
                _built?.Invoke();
            }

            return _set;
        }
    }
}
