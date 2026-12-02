using Kmg.Lumini.Access.Application.Applications.Contexts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.Access.Infrastructure.Applications;

/// <summary>
/// Runs <see cref="IApplicationContextRefresh"/> for the life of the service (spec Q-058, R4): once at
/// start, then every <see cref="Interval"/>, each pass in a scope of its own.
/// </summary>
/// <remarks>
/// A failed pass - the read side or the cache is away - is logged at <c>Warning</c> and the loop
/// goes on; the after-commit replace still covers changes in between.
/// </remarks>
internal sealed class ApplicationContextRefreshService(
    IServiceScopeFactory scopes,
    TimeProvider time,
    ILogger<ApplicationContextRefreshService> logger) : BackgroundService
{
    /// <summary>How long a pass waits for the next one.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IApplicationContextRefresh>().RunAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "An application context refresh failed; it runs again in {Interval}.", Interval);
            }

            try
            {
                await Task.Delay(Interval, time, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
