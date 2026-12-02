using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Application.Sources;

namespace Kmg.Lumini.LeadGenSearch.PilotHost;

/// <summary>
/// The source switches and the social discovery allowlist a scenario sets, owned by this host
/// alone (spec LG-020, Contracts).
/// </summary>
/// <remarks>
/// They reach the production entry assembly as this process's environment variables, which
/// <c>WebApplication.CreateBuilder</c> reads before the service registers anything. Inherited
/// values of the same keys are removed first, so the launcher cannot widen them; what the service
/// actually resolved is checked again by <see cref="Verify"/> once it runs.
/// </remarks>
internal static class PilotScenarioConfiguration
{
    // The keys this host owns, in configuration form; every other setting is the launcher's.
    private static readonly string[] OwnedKeyPrefixes =
    [
        SourceUsageOptions.Section + ":",
        SocialDiscoveryOptions.Section + ":" + nameof(SocialDiscoveryOptions.Enabled),
        SocialDiscoveryOptions.Section + ":" + nameof(SocialDiscoveryOptions.AllowedOrigins),
    ];

    /// <summary>Removes the inherited owned keys and sets <paramref name="scenario"/>'s values.</summary>
    public static void Apply(PilotScenario scenario)
    {
        foreach (var key in Environment.GetEnvironmentVariables().Keys.Cast<object>().Select(key => (string)key).ToList())
        {
            var configurationKey = key.Replace("__", ":", StringComparison.Ordinal);
            if (OwnedKeyPrefixes.Any(prefix => IsOwned(configurationKey, prefix)))
            {
                Environment.SetEnvironmentVariable(key, null);
            }
        }

        var enabled = scenario == PilotScenario.SyntheticEnabled;
        Set(SourceUsageOptions.Section, nameof(SourceUsageOptions.GooglePlacesEnabled), enabled);
        Set(SourceUsageOptions.Section, nameof(SourceUsageOptions.GooglePlacesLocalTransformsEnabled), enabled);
        Set(SocialDiscoveryOptions.Section, nameof(SocialDiscoveryOptions.Enabled), enabled);

        if (enabled)
        {
            for (var i = 0; i < ScriptedWebsiteSocialDiscovery.AllowedOrigins.Count; i++)
            {
                Environment.SetEnvironmentVariable(
                    $"{SocialDiscoveryOptions.Section}__{nameof(SocialDiscoveryOptions.AllowedOrigins)}__{i}",
                    ScriptedWebsiteSocialDiscovery.AllowedOrigins[i]);
            }
        }
    }

    /// <summary>Checks that the running service resolved exactly <paramref name="scenario"/>'s values.</summary>
    /// <exception cref="InvalidOperationException">A switch or the allowlist differs.</exception>
    public static void Verify(PilotScenario scenario, SourceUsageOptions sources, SocialDiscoveryOptions discovery)
    {
        var enabled = scenario == PilotScenario.SyntheticEnabled;
        IReadOnlyList<string> origins = enabled ? ScriptedWebsiteSocialDiscovery.AllowedOrigins : [];

        if (sources.GooglePlacesEnabled != enabled
            || sources.GooglePlacesLocalTransformsEnabled != enabled
            || discovery.Enabled != enabled
            || !discovery.AllowedOrigins.SequenceEqual(origins, StringComparer.Ordinal))
        {
            throw new InvalidOperationException(
                $"The service did not resolve the source switches and allowlist of the {scenario} scenario.");
        }
    }

    private static bool IsOwned(string configurationKey, string prefix) =>
        configurationKey.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
        && (prefix.EndsWith(':') || configurationKey.Length == prefix.Length || configurationKey[prefix.Length] == ':');

    private static void Set(string section, string name, bool value) =>
        Environment.SetEnvironmentVariable($"{section}__{name}", value ? "true" : "false");
}
