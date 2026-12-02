using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.Notifications.Infrastructure.Emails;

/// <summary>
/// Runs <see cref="EmailDeliveryRelay"/> for the life of the service: a pass every
/// <c>Email:Delivery:PollingInterval</c>, each in a scope of its own so its write context is fresh.
/// </summary>
internal sealed class EmailDeliveryRelayService(
    IServiceScopeFactory scopes,
    EmailOptions options,
    TimeProvider time,
    ILogger<EmailDeliveryRelayService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var relay = scope.ServiceProvider.GetRequiredService<EmailDeliveryRelay>();

                // The store claims each delivery in a transaction, which the write context's retrying
                // strategy allows only inside one of its executions. A pass retried after a database
                // failure may send an email twice - at least once, as ever.
                await scope.ServiceProvider.GetRequiredService<WriteDbContext>().Database
                    .CreateExecutionStrategy()
                    .ExecuteAsync(relay.DeliverOnce, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                // The deliveries could not be read - the database is away. Nothing is lost: they stay
                // pending until the next pass.
                logger.LogError(exception, "An email delivery pass failed; it is retried.");
            }

            try
            {
                await Task.Delay(options.Delivery.PollingInterval, time, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
