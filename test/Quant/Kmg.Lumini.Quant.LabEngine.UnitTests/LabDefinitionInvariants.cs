using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

/// <summary>
/// The definition invariants every lab definition must satisfy (spec Q-005, Parameters, Rules).
/// </summary>
internal static class LabDefinitionInvariants
{
    private static readonly string[] ReservedKeys = ["v", "s", "t"];

    /// <summary>The defaults and the result of every preset and try-this applied to the defaults.</summary>
    public static IReadOnlyList<ParameterValues> ReachableStates(LabDefinition definition)
    {
        var defaults = definition.Defaults();
        var states = new List<ParameterValues> { defaults };
        states.AddRange(definition.Presets.Select(p => p.ApplyTo(defaults)));
        states.AddRange(definition.TryThis.Select(t => t.ApplyTo(defaults)));
        return states;
    }

    public static void AssertHold(LabDefinition definition)
    {
        var parameters = definition.Parameters;

        // Ids are unique.
        parameters.Select(p => p.Id).ShouldBeUnique();

        // The size parameter, when set, exists, is an Integer and always applies.
        if (definition.SizeParameterId is { } sizeId)
        {
            var size = definition.Parameter(sizeId);
            size.Kind.ShouldBe(ParameterKind.Integer);
            size.AppliesWhen.ShouldBeNull();
        }

        // One meaning per definition: a size parameter or a bound, never both.
        (definition.SizeParameterId is not null && definition.ProgressBound is not null)
            .ShouldBeFalse("SizeParameterId and ProgressBound are both set");

        for (var i = 0; i < parameters.Count; i++)
        {
            var parameter = parameters[i];

            // v, s and t are never parameter keys.
            ReservedKeys.ShouldNotContain(parameter.Key, parameter.Id);

            // A Choice parameter's range is its choice indexes; its choices are lowercase.
            if (parameter.Kind == ParameterKind.Choice)
            {
                parameter.Choices.Count.ShouldBeGreaterThan(0, parameter.Id);
                parameter.Min.ShouldBe(0, parameter.Id);
                parameter.Max.ShouldBe(parameter.Choices.Count - 1, parameter.Id);
                parameter.Choices.ShouldAllBe(c => c == c.ToLowerInvariant());
                parameter.Choices.ShouldBeUnique();
            }
            else
            {
                parameter.Choices.ShouldBeEmpty(parameter.Id);
                parameter.Min.ShouldBeLessThanOrEqualTo(parameter.Max, parameter.Id);
            }

            // An AppliesWhen names an earlier Choice parameter that always applies.
            if (parameter.AppliesWhen is { } condition)
            {
                var earlier = parameters.Take(i).SingleOrDefault(p => p.Id == condition.ParameterId);
                earlier.ShouldNotBeNull($"{parameter.Id} depends on a parameter that is not earlier");
                earlier.Kind.ShouldBe(ParameterKind.Choice, parameter.Id);
                earlier.AppliesWhen.ShouldBeNull(parameter.Id);
                condition.ChoiceIndexes.ShouldNotBeEmpty(parameter.Id);
                condition.ChoiceIndexes.ShouldAllBe(c => c >= 0 && c < earlier.Choices.Count);
            }

            // Keys are unique among parameters that can apply together.
            for (var j = 0; j < i; j++)
            {
                if (parameters[j].Key == parameter.Key)
                {
                    CanApplyTogether(parameters[j], parameter)
                        .ShouldBeFalse($"{parameters[j].Id} and {parameter.Id} share key '{parameter.Key}'");
                }
            }
        }

        // Constraints name known parameters.
        foreach (var constraint in definition.Constraints)
        {
            definition.Parameter(constraint.LowerId).Kind.ShouldNotBe(ParameterKind.Choice);
            definition.Parameter(constraint.UpperId).Kind.ShouldNotBe(ParameterKind.Choice);
        }

        // Product limits join two Integer parameters with Min > 0, and keep every effective
        // maximum at or above the other end's Min.
        foreach (var limit in definition.ProductLimits)
        {
            var name = $"{limit.FirstId}*{limit.SecondId}";
            var first = definition.Parameter(limit.FirstId);
            var second = definition.Parameter(limit.SecondId);
            first.Kind.ShouldBe(ParameterKind.Integer, name);
            second.Kind.ShouldBe(ParameterKind.Integer, name);
            first.Min.ShouldBeGreaterThan(0, name);
            second.Min.ShouldBeGreaterThan(0, name);
            limit.Max.ShouldBeGreaterThanOrEqualTo(first.Min * second.Max, name);
            limit.Max.ShouldBeGreaterThanOrEqualTo(first.Max * second.Min, name);
        }

        // Every Default is valid on its own, and the defaults satisfy every Constraint and every
        // ProductLimit, applying or not.
        var defaults = definition.Defaults();
        definition.Violations(defaults).ShouldBeEmpty();
        foreach (var parameter in parameters)
        {
            definition.Check(parameter.Id, parameter.Default, defaults).ShouldBe(ParameterCheck.Valid, parameter.Id);
        }

        foreach (var constraint in definition.Constraints)
        {
            constraint.Holds(defaults[constraint.LowerId], defaults[constraint.UpperId])
                .ShouldBeTrue($"{constraint.LowerId}..{constraint.UpperId}");
        }

        foreach (var limit in definition.ProductLimits)
        {
            limit.Holds(defaults[limit.FirstId], defaults[limit.SecondId])
                .ShouldBeTrue($"{limit.FirstId}*{limit.SecondId}");
        }

        // Preset and try-this ids are unique.
        definition.Presets.Select(p => p.Id).ShouldBeUnique();
        definition.TryThis.Select(t => t.Id).ShouldBeUnique();

        // Every preset and try-this, applied to the defaults or to any other preset's result, is valid.
        foreach (var state in ReachableStates(definition))
        {
            foreach (var preset in definition.Presets)
            {
                definition.Violations(preset.ApplyTo(state)).ShouldBeEmpty(preset.Id);
            }

            foreach (var tryThis in definition.TryThis)
            {
                var result = tryThis.ApplyTo(state);
                definition.Violations(result).ShouldBeEmpty(tryThis.Id);

                // A try-this whose state has no progress keeps progress: it has none to end.
                if (definition.ProgressMaxOf(result) is null)
                {
                    tryThis.Progress.ShouldBe(ProgressDirective.Keep, tryThis.Id);
                }
            }
        }

        // Every reachable state has no progress or a bound of at least 0.
        foreach (var state in ReachableStates(definition))
        {
            definition.ProgressMaxOf(state).GetValueOrDefault().ShouldBeGreaterThanOrEqualTo(0);
        }
    }

    private static bool CanApplyTogether(ParameterDefinition first, ParameterDefinition second)
    {
        if (first.AppliesWhen is null || second.AppliesWhen is null)
        {
            return true;
        }

        if (first.AppliesWhen.ParameterId != second.AppliesWhen.ParameterId)
        {
            return true;
        }

        return first.AppliesWhen.ChoiceIndexes.Intersect(second.AppliesWhen.ChoiceIndexes).Any();
    }
}
