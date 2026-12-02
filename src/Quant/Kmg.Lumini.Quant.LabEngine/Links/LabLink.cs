using System.Globalization;
using System.Text;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Links;

/// <summary>
/// The canonical lab link codec (ENG-40 as amended, ENG-42, DEC-21, DEC-29). <see cref="Format"/>
/// writes the canonical query of a valid state; <see cref="Parse"/> reads any query back to a
/// valid state, falling back to the default for every value it got wrong and naming those keys.
/// For valid values <c>x</c>, seed <c>s</c> and progress <c>t</c>, <c>Parse(Format(x, s, t))</c>
/// returns <c>s</c>, <c>t</c>, no rejected key, and <c>x</c> on every applying parameter. A state
/// without progress (<see cref="LabDefinition.ProgressMaxOf"/> is <c>null</c>) never carries
/// <c>t</c>, and its <c>t</c> is ignored like an unknown key.
/// </summary>
public static class LabLink
{
    /// <summary>The URL key of the engine version.</summary>
    public const string VersionKey = "v";

    /// <summary>The URL key of the seed.</summary>
    public const string SeedKey = "s";

    /// <summary>The URL key of the progress.</summary>
    public const string ProgressKey = "t";

    /// <summary>
    /// The canonical query for a lab's state, without a leading <c>?</c>: <c>v</c> and <c>s</c>
    /// first, then every applying parameter that differs from its default in definition order,
    /// then <c>t</c> if the state has progress and it is not 0; each value escaped with
    /// <see cref="Uri.EscapeDataString"/>.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="values"/> are not valid.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="progress"/> lies outside <c>0..ProgressMaxOf(values)</c>, or is not 0 for a
    /// state without progress.
    /// </exception>
    public static string Format(LabDefinition lab, ParameterValues values, Seed seed, int progress)
    {
        ArgumentNullException.ThrowIfNull(lab);
        ArgumentNullException.ThrowIfNull(values);

        var violations = lab.Violations(values);
        if (violations.Count != 0)
        {
            throw new ArgumentException(
                $"The values are not valid: {string.Join(", ", violations)}.", nameof(values));
        }

        var bound = lab.ProgressMaxOf(values);
        if (bound is null)
        {
            if (progress != 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(progress), progress, "A state without progress has progress 0.");
            }
        }
        else if (progress < 0 || progress > bound)
        {
            throw new ArgumentOutOfRangeException(
                nameof(progress), progress, "Progress must lie within 0 and the sample size.");
        }

        var query = new StringBuilder();
        Append(query, VersionKey, EngineVersion.Current.ToString(CultureInfo.InvariantCulture));
        Append(query, SeedKey, seed.ToString());

        foreach (var parameter in lab.Parameters)
        {
            var value = values[parameter.Id];
            if (!lab.Applies(parameter.Id, values) || value == parameter.Default)
            {
                continue;
            }

            Append(query, parameter.Key, FormatValue(parameter, value));
        }

        if (progress != 0)
        {
            Append(query, ProgressKey, progress.ToString(CultureInfo.InvariantCulture));
        }

        return query.ToString();
    }

    /// <summary>
    /// Reads a raw query string, with or without a leading <c>?</c>; <c>null</c> or empty is no
    /// keys. Pairs are split as the WHATWG <c>application/x-www-form-urlencoded</c> parser does.
    /// Keys match case-sensitively and the first occurrence of a key wins. Unknown keys and keys
    /// of parameters that do not apply are ignored silently; an invalid value takes the default
    /// and its key is rejected. The progress is kept as given: the caller clamps it to the size.
    /// When the parsed values have no progress, the progress is 0 and <c>t</c> is ignored like an
    /// unknown key, whatever its text.
    /// </summary>
    public static LinkParseResult Parse(LabDefinition lab, string? query)
    {
        ArgumentNullException.ThrowIfNull(lab);

        var pairs = FirstOccurrences(Split(query));
        var rejected = new HashSet<string>(StringComparer.Ordinal);

        var engineVersionDiffers = false;
        int? linkEngineVersion = null;
        if (pairs.TryGetValue(VersionKey, out var version))
        {
            if (int.TryParse(version.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            {
                linkEngineVersion = number;
                engineVersionDiffers = number != EngineVersion.Current;
            }
            else
            {
                rejected.Add(VersionKey);
            }
        }

        var seed = Seed.Default;
        if (pairs.TryGetValue(SeedKey, out var seedText))
        {
            if (Seed.TryParse(seedText.Value, out var parsed))
            {
                seed = parsed;
            }
            else
            {
                rejected.Add(SeedKey);
            }
        }

        var progress = 0;
        if (pairs.TryGetValue(ProgressKey, out var progressText)
            && !int.TryParse(progressText.Value, NumberStyles.None, CultureInfo.InvariantCulture, out progress))
        {
            progress = 0;
            rejected.Add(ProgressKey);
        }

        var values = lab.Defaults();
        var fromQuery = new HashSet<string>(StringComparer.Ordinal);
        foreach (var parameter in ReadOrder(lab))
        {
            if (!pairs.TryGetValue(parameter.Key, out var text) || !lab.Applies(parameter.Id, values))
            {
                continue;
            }

            if (TryParseValue(parameter, text.Value, out var value)
                && lab.Check(parameter.Id, value, values) is ParameterCheck.Valid or ParameterCheck.ConstraintViolated)
            {
                values = values.With(parameter.Id, value);
                fromQuery.Add(parameter.Id);
            }
            else
            {
                rejected.Add(parameter.Key);
            }
        }

        values = ResolveConstraintsAndLimits(lab, values, fromQuery, rejected);

        if (lab.ProgressMaxOf(values) is null)
        {
            progress = 0;
            rejected.Remove(ProgressKey);
        }

        var rejectedKeys = rejected
            .OrderBy(key => pairs[key].Position)
            .ToArray();

        return new LinkParseResult(values, seed, progress, rejectedKeys, engineVersionDiffers, linkEngineVersion);
    }

    private static void Append(StringBuilder query, string key, string value)
    {
        if (query.Length != 0)
        {
            query.Append('&');
        }

        query.Append(key).Append('=').Append(Uri.EscapeDataString(value));
    }

    private static string FormatValue(ParameterDefinition parameter, double value) =>
        parameter.Kind == ParameterKind.Choice
            ? parameter.Choices[(int)value]
            : (value == 0 ? 0.0 : value).ToString(CultureInfo.InvariantCulture);

    private static bool TryParseValue(ParameterDefinition parameter, string text, out double value)
    {
        if (parameter.Kind != ParameterKind.Choice)
        {
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        for (var i = 0; i < parameter.Choices.Count; i++)
        {
            if (string.Equals(parameter.Choices[i], text, StringComparison.OrdinalIgnoreCase))
            {
                value = i;
                return true;
            }
        }

        value = 0;
        return false;
    }

    /// <summary>
    /// The always-applying <see cref="ParameterKind.Choice"/> parameters first, then every other
    /// parameter, each group in definition order, so applicability is decided by parsed choices.
    /// </summary>
    private static IEnumerable<ParameterDefinition> ReadOrder(LabDefinition lab)
    {
        static bool IsGate(ParameterDefinition p) => p.Kind == ParameterKind.Choice && p.AppliesWhen is null;

        return lab.Parameters.Where(IsGate).Concat(lab.Parameters.Where(p => !IsGate(p)));
    }

    /// <summary>
    /// Until nothing changes: resets to their defaults the ends of every violated constraint that
    /// came from the query, and for every broken product limit resets its second end when that
    /// came from the query, else its first end when that did; every reset key is rejected. The
    /// defaults satisfy every constraint and every limit, so this settles.
    /// </summary>
    private static ParameterValues ResolveConstraintsAndLimits(
        LabDefinition lab, ParameterValues values, HashSet<string> fromQuery, HashSet<string> rejected)
    {
        var changed = true;
        while (changed)
        {
            changed = false;
            foreach (var constraint in lab.Constraints)
            {
                if (!lab.Applies(constraint.LowerId, values)
                    || !lab.Applies(constraint.UpperId, values)
                    || constraint.Holds(values[constraint.LowerId], values[constraint.UpperId]))
                {
                    continue;
                }

                foreach (var id in new[] { constraint.LowerId, constraint.UpperId })
                {
                    if (fromQuery.Remove(id))
                    {
                        var parameter = lab.Parameter(id);
                        values = values.With(id, parameter.Default);
                        rejected.Add(parameter.Key);
                        changed = true;
                    }
                }
            }

            foreach (var limit in lab.ProductLimits)
            {
                if (!lab.Applies(limit.FirstId, values)
                    || !lab.Applies(limit.SecondId, values)
                    || limit.Holds(values[limit.FirstId], values[limit.SecondId]))
                {
                    continue;
                }

                var id = fromQuery.Contains(limit.SecondId) ? limit.SecondId
                    : fromQuery.Contains(limit.FirstId) ? limit.FirstId
                    : null;
                if (id is not null)
                {
                    fromQuery.Remove(id);
                    var parameter = lab.Parameter(id);
                    values = values.With(id, parameter.Default);
                    rejected.Add(parameter.Key);
                    changed = true;
                }
            }
        }

        return values;
    }

    private static List<(string Key, string Value)> Split(string? query)
    {
        var pairs = new List<(string Key, string Value)>();
        if (string.IsNullOrEmpty(query))
        {
            return pairs;
        }

        var text = query[0] == '?' ? query[1..] : query;
        foreach (var sequence in text.Split('&'))
        {
            if (sequence.Length == 0)
            {
                continue;
            }

            var equals = sequence.IndexOf('=', StringComparison.Ordinal);
            var name = equals < 0 ? sequence : sequence[..equals];
            var value = equals < 0 ? string.Empty : sequence[(equals + 1)..];
            pairs.Add((Decode(name), Decode(value)));
        }

        return pairs;
    }

    private static string Decode(string text) => Uri.UnescapeDataString(text.Replace('+', ' '));

    private static Dictionary<string, (string Value, int Position)> FirstOccurrences(
        List<(string Key, string Value)> pairs)
    {
        var first = new Dictionary<string, (string Value, int Position)>(StringComparer.Ordinal);
        for (var i = 0; i < pairs.Count; i++)
        {
            first.TryAdd(pairs[i].Key, (pairs[i].Value, i));
        }

        return first;
    }
}
