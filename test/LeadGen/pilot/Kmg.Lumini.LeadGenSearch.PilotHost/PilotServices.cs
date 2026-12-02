using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kmg.Lumini.LeadGenSearch.PilotHost;

/// <summary>
/// The pilot host's only change to the production composition, applied after every production
/// registration (spec LG-020, Contracts): the two external source ports become scripted ones and
/// the two outbound source clients refuse to send. The scripted source's call observer (spec
/// LG-038) is test-only and serves no route.
/// </summary>
internal static class PilotServices
{
    /// <summary>
    /// The production names of the Places and website-inspection HTTP clients. Their types are
    /// internal to Infrastructure, so the names are repeated here; a renamed client is still
    /// unreachable, because no port that uses it stays registered.
    /// </summary>
    public static readonly IReadOnlyList<string> ExternalSourceClients = ["google-places", "website-social-discovery"];

    /// <param name="services">The production registrations.</param>
    /// <param name="observer">The host's call observer, which the scripted source reports to (spec LG-038).</param>
    public static void ReplaceExternalSourcePorts(IServiceCollection services, PilotCallObserver observer)
    {
        services.RemoveAll<PilotCallObserver>();
        services.AddSingleton(observer);

        services.RemoveAll<IBusinessSource>();
        services.AddSingleton<IBusinessSource, ScriptedBusinessSource>();

        services.RemoveAll<IWebsiteSocialDiscovery>();
        services.AddSingleton<IWebsiteSocialDiscovery, ScriptedWebsiteSocialDiscovery>();

        // Defence in depth: anything that still reached a source client fails instead of sending.
        foreach (var name in ExternalSourceClients)
        {
            services.AddHttpClient(name).ConfigurePrimaryHttpMessageHandler(() => new ExternalTrafficRefusedHandler(name));
        }
    }

    /// <summary>Refuses every request of one external source client.</summary>
    private sealed class ExternalTrafficRefusedHandler(string clientName) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new ScriptedFixtureException(
                $"The pilot host refuses outbound traffic of the '{clientName}' client: a synthetic run does no external source work.");
    }
}
