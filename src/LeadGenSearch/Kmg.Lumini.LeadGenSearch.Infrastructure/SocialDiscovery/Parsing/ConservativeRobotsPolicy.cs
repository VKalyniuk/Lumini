using System.Net;
using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery.Parsing;

/// <summary>What a website's <c>robots.txt</c> answer lets discovery do with its homepage.</summary>
internal enum RobotsVerdict
{
    /// <summary>No restriction applies; the allowlist still decides whether to fetch.</summary>
    Allowed,

    /// <summary>The policy refuses this crawler; the homepage is not fetched.</summary>
    Denied,

    /// <summary>The policy uses syntax this conservative reader does not decide; the homepage is not fetched.</summary>
    Unsupported,

    /// <summary>The answer was neither a policy nor an explicit absence; the homepage is not fetched.</summary>
    Failed,
}

/// <summary>
/// Reads a website's <c>robots.txt</c> answer conservatively (spec LG-014, rule 7): only blank
/// lines, comments, <c>User-agent</c> groups, <c>Allow</c> and <c>Disallow</c>. Anything else, a
/// malformed group or an ambiguous duplicate group refuses instead of guessing.
/// </summary>
/// <remarks>
/// The group for <see cref="ProductToken"/> is chosen case-insensitively, otherwise the <c>*</c>
/// group. Any nonempty <c>Disallow</c> in the chosen group denies, whatever <c>Allow</c> says,
/// because discovery fetches the root page only and does not match paths.
/// </remarks>
internal static class ConservativeRobotsPolicy
{
    /// <summary>The product token discovery identifies itself with.</summary>
    public const string ProductToken = "LuminiLeadGen";

    private const string AnyAgent = "*";

    private const char ByteOrderMark = (char)0xFEFF;

    /// <summary>Decides from the status and, for a 2xx answer, the decoded body.</summary>
    /// <param name="status">The <c>robots.txt</c> response status.</param>
    /// <param name="body">The complete decoded body of a 2xx answer; ignored otherwise.</param>
    public static RobotsVerdict Decide(HttpStatusCode status, string? body)
    {
        var code = (int)status;
        if (code is 404 or 410)
            return RobotsVerdict.Allowed;
        if (code is 401 or 403)
            return RobotsVerdict.Denied;
        if (code is < 200 or > 299 || body is null)
            return RobotsVerdict.Failed;

        return Evaluate(body);
    }

    /// <summary>Decides from a complete decoded <c>robots.txt</c> body.</summary>
    public static RobotsVerdict Evaluate(string body)
    {
        if (body.Length > SocialDiscoveryOptions.MaxRobotsBytes)
            return RobotsVerdict.Failed;

        var groups = new List<Group>();
        Group? current = null;

        foreach (var rawLine in body.TrimStart(ByteOrderMark).Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            var hash = line.IndexOf('#');
            if (hash >= 0)
                line = line[..hash];
            line = line.Trim(' ', '\t');
            if (line.Length == 0)
                continue;

            if (line.Any(c => char.IsControl(c) && c != '\t'))
                return RobotsVerdict.Unsupported;

            var colon = line.IndexOf(':');
            if (colon <= 0)
                return RobotsVerdict.Unsupported;

            var field = line[..colon].Trim(' ', '\t');
            var value = line[(colon + 1)..].Trim(' ', '\t');

            if (field.Equals("user-agent", StringComparison.OrdinalIgnoreCase))
            {
                if (value.Length == 0 || value.Any(c => c is ' ' or '\t'))
                    return RobotsVerdict.Unsupported;

                // A value that names this crawler with anything more, such as a version, is ambiguous.
                if (value.StartsWith(ProductToken, StringComparison.OrdinalIgnoreCase)
                    && !value.Equals(ProductToken, StringComparison.OrdinalIgnoreCase))
                {
                    return RobotsVerdict.Unsupported;
                }

                if (current is null || current.HasRules)
                {
                    current = new Group();
                    groups.Add(current);
                }

                current.Agents.Add(value);
            }
            else if (field.Equals("allow", StringComparison.OrdinalIgnoreCase)
                || field.Equals("disallow", StringComparison.OrdinalIgnoreCase))
            {
                // A rule before any User-agent line belongs to no group.
                if (current is null)
                    return RobotsVerdict.Unsupported;

                current.HasRules = true;
                if (value.Length > 0 && field.Equals("disallow", StringComparison.OrdinalIgnoreCase))
                    current.Disallows = true;
            }
            else
            {
                return RobotsVerdict.Unsupported;
            }
        }

        var selected = Select(groups, ProductToken, out var ambiguous);
        if (!ambiguous && selected is null)
            selected = Select(groups, AnyAgent, out ambiguous);

        if (ambiguous)
            return RobotsVerdict.Unsupported;

        return selected is { Disallows: true } ? RobotsVerdict.Denied : RobotsVerdict.Allowed;
    }

    private static Group? Select(List<Group> groups, string agent, out bool ambiguous)
    {
        var matching = groups
            .Where(group => group.Agents.Any(a => a.Equals(agent, StringComparison.OrdinalIgnoreCase)))
            .Take(2)
            .ToList();

        ambiguous = matching.Count > 1;
        return matching.Count == 1 ? matching[0] : null;
    }

    private sealed class Group
    {
        public List<string> Agents { get; } = [];

        public bool HasRules { get; set; }

        public bool Disallows { get; set; }
    }
}
