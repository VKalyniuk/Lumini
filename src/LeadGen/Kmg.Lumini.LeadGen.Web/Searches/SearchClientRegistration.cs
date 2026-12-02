using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>The Search pages' services, wired once from <c>Program.cs</c> (spec LG-007, R6).</summary>
public static class SearchClientRegistration
{
    /// <summary>
    /// How long the client waits for an answer: a run is synchronous and may take minutes, and
    /// the BFF's proxy gives up first, at 180 seconds of inactivity.
    /// </summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(210);

    /// <summary>
    /// Registers the LeadGenSearch clients - Search and Lead - once against this app's origin,
    /// through the BFF, with the session handler, the run timeout on the Search client only, and
    /// the run state the Search views share.
    /// </summary>
    /// <remarks>
    /// Through the SDK's own registration, so resource paths and serialization stay the SDK's.
    /// Its callback runs for every resource client, after the SDK set the client's base address,
    /// so the timeout is applied where that address is the Search resource's; the Lead clients
    /// keep the factory default (spec LG-009, R15). Nothing else is attached: no retry policy,
    /// because a run is a paid request and a write must never be sent twice. The Access clients
    /// keep their own timeout.
    /// </remarks>
    public static IServiceCollection AddSearchPages(this IServiceCollection services, string origin)
    {
        ArgumentNullException.ThrowIfNull(origin);

        var searchUri = new Uri($"{origin.TrimEnd('/')}/api/{SearchEndpoints.Resource}");

        services.AddLeadGenSearchSdk<SessionTokenHandler>(
            origin,
            client => client.ConfigureHttpClient(http =>
            {
                if (http.BaseAddress == searchUri)
                {
                    http.Timeout = Timeout;
                }
            }));

        // Scoped, which in a WASM client means one per application: the New view hands its
        // run to the detail view through it.
        services.AddScoped<SearchRunState>();

        return services;
    }
}
