namespace Kmg.Lumini.Quant.LabEngine.Parameters;

/// <summary>
/// A lab's definition: its parameters (ENG-11), constraints, presets and "Try this"
/// experiments. A value is valid when it is finite, within <c>[Min, Max]</c>, a whole number
/// for <see cref="ParameterKind.Integer"/>, a choice index for <see cref="ParameterKind.Choice"/>,
/// every <see cref="Constraint"/> whose two ends apply holds, and every
/// <see cref="ProductLimit"/> whose two ends apply holds. A parameter that does not apply is
/// never checked by <see cref="Violations"/>. Progress is bounded by the always-applying
/// Integer <see cref="SizeParameterId"/> or by <see cref="ProgressBound"/>, at most one of the
/// two; with neither a state has no progress (<see cref="ProgressMaxOf"/>).
/// </summary>
public sealed record LabDefinition(
    string Id,
    string Slug,
    string ProgressUnit,
    string? SizeParameterId,
    IReadOnlyList<ParameterDefinition> Parameters,
    IReadOnlyList<Constraint> Constraints,
    IReadOnlyList<Preset> Presets,
    IReadOnlyList<TryThis> TryThis)
{
    /// <summary>The limits on the product of two parameters; none unless set.</summary>
    public IReadOnlyList<ProductLimit> ProductLimits { get; init; } = [];

    /// <summary>
    /// The progress bound as a function of the values, <c>null</c> where a state has no progress;
    /// none unless set. A static, pure function: the record's equality compares it by reference.
    /// </summary>
    public Func<ParameterValues, int?>? ProgressBound { get; init; }

    /// <summary>
    /// The progress bound of <paramref name="values"/>: <see cref="ProgressBound"/> when set, else
    /// the value of <see cref="SizeParameterId"/> when set, else <c>null</c> (no progress). The
    /// values are not validated.
    /// </summary>
    /// <exception cref="InvalidOperationException">The bound is negative: a definition defect.</exception>
    public int? ProgressMaxOf(ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        int? bound = ProgressBound is not null ? ProgressBound(values)
            : SizeParameterId is not null ? (int)values[SizeParameterId]
            : null;
        if (bound < 0)
        {
            throw new InvalidOperationException($"Lab '{Id}' has a negative progress bound {bound}.");
        }

        return bound;
    }

    /// <summary>Every parameter at its <see cref="ParameterDefinition.Default"/>.</summary>
    public ParameterValues Defaults() =>
        new(Parameters.Select(p => p.Id).ToArray(), Parameters.Select(p => p.Default).ToArray());

    /// <summary>The parameter with id <paramref name="id"/>; an unknown id throws.</summary>
    public ParameterDefinition Parameter(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        foreach (var parameter in Parameters)
        {
            if (string.Equals(parameter.Id, id, StringComparison.Ordinal))
            {
                return parameter;
            }
        }

        throw new ArgumentException($"Unknown parameter id '{id}'.", nameof(id));
    }

    /// <summary>
    /// Whether parameter <paramref name="id"/> applies under <paramref name="values"/>: always
    /// when it has no <see cref="ParameterDefinition.AppliesWhen"/>, else while the named choice
    /// holds one of the listed indexes.
    /// </summary>
    public bool Applies(string id, ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var condition = Parameter(id).AppliesWhen;
        if (condition is null)
        {
            return true;
        }

        var choice = values[condition.ParameterId];
        foreach (var index in condition.ChoiceIndexes)
        {
            if (choice == index)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Checks <paramref name="value"/> for parameter <paramref name="id"/> with every other
    /// parameter as in <paramref name="values"/>: first the value itself, then every constraint
    /// on <paramref name="id"/> whose two ends apply, then every product limit on
    /// <paramref name="id"/> whose two ends apply.
    /// </summary>
    public ParameterCheck Check(string id, double value, ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var parameter = Parameter(id);
        var own = CheckValue(parameter, value);
        if (own != ParameterCheck.Valid)
        {
            return own;
        }

        var candidate = values.With(id, value);
        foreach (var constraint in Constraints)
        {
            var isLower = string.Equals(constraint.LowerId, id, StringComparison.Ordinal);
            var isUpper = string.Equals(constraint.UpperId, id, StringComparison.Ordinal);
            if (!isLower && !isUpper)
            {
                continue;
            }

            if (!Applies(constraint.LowerId, candidate) || !Applies(constraint.UpperId, candidate))
            {
                continue;
            }

            if (!constraint.Holds(candidate[constraint.LowerId], candidate[constraint.UpperId]))
            {
                return ParameterCheck.ConstraintViolated;
            }
        }

        foreach (var limit in ProductLimits)
        {
            var isFirst = string.Equals(limit.FirstId, id, StringComparison.Ordinal);
            var isSecond = string.Equals(limit.SecondId, id, StringComparison.Ordinal);
            if (!isFirst && !isSecond)
            {
                continue;
            }

            if (!Applies(limit.FirstId, candidate) || !Applies(limit.SecondId, candidate))
            {
                continue;
            }

            if (!limit.Holds(candidate[limit.FirstId], candidate[limit.SecondId]))
            {
                return ParameterCheck.ConstraintViolated;
            }
        }

        return ParameterCheck.Valid;
    }

    /// <summary>
    /// The largest value parameter <paramref name="id"/> may take with every other parameter as
    /// in <paramref name="values"/>: its <see cref="ParameterDefinition.Max"/>, lowered for every
    /// product limit on <paramref name="id"/> whose two ends apply to <c>floor(limit.Max / other)</c>.
    /// When <paramref name="id"/> does not apply, or no limit on it applies, it is the
    /// <see cref="ParameterDefinition.Max"/>; an unknown id throws.
    /// </summary>
    public double EffectiveMax(string id, ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var max = Parameter(id).Max;
        if (!Applies(id, values))
        {
            return max;
        }

        foreach (var limit in ProductLimits)
        {
            string otherId;
            if (string.Equals(limit.FirstId, id, StringComparison.Ordinal))
            {
                otherId = limit.SecondId;
            }
            else if (string.Equals(limit.SecondId, id, StringComparison.Ordinal))
            {
                otherId = limit.FirstId;
            }
            else
            {
                continue;
            }

            if (!Applies(otherId, values))
            {
                continue;
            }

            max = Math.Min(max, Math.Floor(limit.Max / values[otherId]));
        }

        return max;
    }

    /// <summary>The ids of the applying parameters whose values are not valid, in definition order.</summary>
    public IReadOnlyList<string> Violations(ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var violations = new List<string>();
        foreach (var parameter in Parameters)
        {
            if (Applies(parameter.Id, values)
                && Check(parameter.Id, values[parameter.Id], values) != ParameterCheck.Valid)
            {
                violations.Add(parameter.Id);
            }
        }

        return violations;
    }

    private static ParameterCheck CheckValue(ParameterDefinition parameter, double value)
    {
        if (!double.IsFinite(value))
        {
            return ParameterCheck.OutOfRange;
        }

        var inRange = value >= parameter.Min && value <= parameter.Max;
        var whole = Math.Floor(value) == value;
        return parameter.Kind switch
        {
            ParameterKind.Choice => inRange && whole && value >= 0 && value < parameter.Choices.Count
                ? ParameterCheck.Valid
                : ParameterCheck.NotAChoice,
            _ when !inRange => ParameterCheck.OutOfRange,
            ParameterKind.Integer when !whole => ParameterCheck.NotInteger,
            _ => ParameterCheck.Valid,
        };
    }
}
