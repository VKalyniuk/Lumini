using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Formatting;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// A lab's control table (spec Q-019, Contracts; DEC-110): a <see cref="ControlSpec"/> per
/// parameter id of <paramref name="definition"/>, and the moves of a slider forwarded to
/// <see cref="LabControls"/> over the parameter's static range - the Uniform stop of a constraint
/// and the product stop over <see cref="LabDefinition.EffectiveMax"/> included. Each lab's static
/// controls class keeps its public API and forwards here. A spec with a display scale or unit
/// (spec Q-044, rule 6) on a ladder, an integer, a choice or a constraint end throws
/// <see cref="ArgumentException"/>.
/// </summary>
/// <param name="definition">The lab's definition: the ranges, the constraints, the product limits.</param>
/// <param name="specs">The control spec of every parameter id.</param>
public sealed class LabControlTable(LabDefinition definition, IReadOnlyDictionary<string, ControlSpec> specs)
{
    private readonly LabDefinition _definition = definition ?? throw new ArgumentNullException(nameof(definition));
    private readonly IReadOnlyDictionary<string, ControlSpec> _specs =
        Checked(definition, specs ?? throw new ArgumentNullException(nameof(specs)));

    /// <summary>The control spec of parameter <paramref name="id"/>; an unknown id throws.</summary>
    public ControlSpec Spec(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return _specs.TryGetValue(id, out var spec)
            ? spec
            : throw new ArgumentException($"Unknown parameter id '{id}'.", nameof(id));
    }

    /// <summary>How many positions the slider of <paramref name="id"/> has; see <see cref="LabControls.SliderPositions"/>.</summary>
    public int SliderPositions(string id)
    {
        var spec = Spec(id);
        var parameter = _definition.Parameter(id);
        return LabControls.SliderPositions(spec, parameter.Min, parameter.Max);
    }

    /// <summary>The value at slider position <paramref name="index"/> of <paramref name="id"/>; see <see cref="LabControls.SliderValue"/>.</summary>
    public double SliderValue(string id, int index)
    {
        var spec = Spec(id);
        var parameter = _definition.Parameter(id);
        return LabControls.SliderValue(spec, parameter.Min, parameter.Max, index);
    }

    /// <summary>The slider position of <paramref name="id"/> that shows <paramref name="value"/>; see <see cref="LabControls.PositionOf"/>.</summary>
    public int PositionOf(string id, double value)
    {
        var spec = Spec(id);
        var parameter = _definition.Parameter(id);
        return LabControls.PositionOf(spec, parameter.Min, parameter.Max, value);
    }

    /// <summary>
    /// The value a slider key moves <paramref name="value"/> to, or null for a key the slider does
    /// not handle; see <see cref="LabControls.NextValue"/>.
    /// </summary>
    public double? NextValue(string id, double value, string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        var spec = Spec(id);
        var parameter = _definition.Parameter(id);
        return LabControls.NextValue(spec, parameter.Min, parameter.Max, value, key);
    }

    /// <summary>The value a drag of <paramref name="id"/> to slider <paramref name="position"/> gives; see <see cref="LabControls.DragValue"/>.</summary>
    public double DragValue(string id, double position)
    {
        var spec = Spec(id);
        var parameter = _definition.Parameter(id);
        return LabControls.DragValue(spec, parameter.Min, parameter.Max, position);
    }

    /// <summary>
    /// The range labels under the slider of <paramref name="id"/>: its static min and max as its
    /// spec shows them (<see cref="ControlSpec.DisplayText"/>; the plain number format at scale 1
    /// with no unit). An unknown id throws.
    /// </summary>
    public (string Min, string Max) RangeLabels(string id)
    {
        var spec = Spec(id);
        var parameter = _definition.Parameter(id);
        return (spec.DisplayText(parameter.Min), spec.DisplayText(parameter.Max));
    }

    /// <summary>
    /// The Uniform stop (UX-15, DEC-29) for a key or drag on <paramref name="id"/>, one end of a
    /// <see cref="Constraint"/> of the lab, moving from <paramref name="current"/> towards
    /// <paramref name="proposed"/> while the other end holds <paramref name="other"/>; see
    /// <see cref="LabControls.UniformStop"/>. A parameter outside every constraint is returned
    /// unchanged.
    /// </summary>
    public ControlStop UniformStop(string id, double current, double proposed, double other)
    {
        ArgumentNullException.ThrowIfNull(id);
        var constraint = _definition.Constraints.FirstOrDefault(c =>
            string.Equals(c.LowerId, id, StringComparison.Ordinal) || string.Equals(c.UpperId, id, StringComparison.Ordinal));
        if (constraint is null)
        {
            return new ControlStop(proposed, false);
        }

        var isLower = string.Equals(constraint.LowerId, id, StringComparison.Ordinal);
        return LabControls.UniformStop(Spec(id), constraint, isLower, current, proposed, other);
    }

    /// <summary>
    /// The product stop (UX-15; spec Q-014, rule 4) for a key or drag on <paramref name="id"/>
    /// from <paramref name="current"/> towards <paramref name="proposed"/>, with the other
    /// parameters as in <paramref name="values"/>; see <see cref="LabControls.ProductStop"/> over
    /// <see cref="LabDefinition.EffectiveMax"/>. A parameter outside the product limit is returned
    /// unchanged, since its effective maximum is its static one.
    /// </summary>
    public ControlStop ProductStop(string id, double current, double proposed, ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return LabControls.ProductStop(Spec(id), current, proposed, _definition.EffectiveMax(id, values));
    }

    // The display scale's limits (spec Q-044, rule 6): a scaled spec has no ladder, and an integer,
    // a choice or a constraint end is neither scaled nor given a unit, so the whole-number message,
    // the rungs, the gap message and the Uniform stop stay in stored units.
    private static IReadOnlyDictionary<string, ControlSpec> Checked(
        LabDefinition definition, IReadOnlyDictionary<string, ControlSpec> specs)
    {
        foreach (var (id, spec) in specs)
        {
            var scaled = spec.DisplayScale != 1;
            if (!scaled && spec.DisplayUnit is null)
            {
                continue;
            }

            if (scaled && spec.Ladder is not null)
            {
                throw new ArgumentException($"The spec of '{id}' has a display scale and a ladder.", nameof(specs));
            }

            var parameter = definition.Parameters.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.Ordinal));
            if (parameter is not null && parameter.Kind is ParameterKind.Integer or ParameterKind.Choice)
            {
                throw new ArgumentException(
                    $"The {parameter.Kind} parameter '{id}' cannot have a display scale or unit.", nameof(specs));
            }

            if (definition.Constraints.Any(c =>
                    string.Equals(c.LowerId, id, StringComparison.Ordinal) || string.Equals(c.UpperId, id, StringComparison.Ordinal)))
            {
                throw new ArgumentException(
                    $"The constraint end '{id}' cannot have a display scale or unit.", nameof(specs));
            }
        }

        return specs;
    }
}
