using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Sources;

/// <summary>
/// Warns at startup when no Places API key is configured. It never stops the service: without a
/// key every search fails as its source being unavailable (spec LG-005, rules 6 and 15).
/// </summary>
internal sealed class PlacesApiKeyCheck(PlacesOptions options, ILogger<PlacesApiKeyCheck> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (!options.HasApiKey)
        {
            logger.LogWarning(
                "No Places API key is configured ('{Section}:ApiKey'); every search will fail until one is.",
                PlacesOptions.Section);
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
