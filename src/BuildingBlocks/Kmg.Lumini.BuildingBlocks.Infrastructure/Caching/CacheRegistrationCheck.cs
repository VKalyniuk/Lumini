using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;

/// <summary>
/// Refuses to start a service that registers a write model but no cache. The commit behavior
/// needs the cache to remove what a command made stale; without this check the gap would
/// surface as a resolution failure on every command instead of once, at startup, by name.
/// </summary>
/// <remarks>
/// <c>ValidateOnBuild</c> does not catch it: it skips open-generic registrations, and the
/// commit behavior is one.
/// </remarks>
internal sealed class CacheRegistrationCheck(IServiceProviderIsService services) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (!services.IsService(typeof(ICacheService)))
        {
            throw new InvalidOperationException(
                "A write model is registered but no cache is. Call AddRedisCache next to " +
                "AddWriteDbContext: the commit removes the cache entries a command made stale.");
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
