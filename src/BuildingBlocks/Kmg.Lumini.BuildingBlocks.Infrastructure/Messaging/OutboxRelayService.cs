using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Runs <see cref="OutboxRelay"/> for the life of a publishing service: a pass every
/// <c>Messaging:Outbox:PollingInterval</c>, or <c>Messaging:Outbox:RetryDelay</c> after a pass that
/// could not send everything. Each pass has a scope of its own, so its write context is fresh.
/// </summary>
internal sealed class OutboxRelayService(
    IServiceScopeFactory scopes,
    MessagingOptions options,
    TimeProvider time,
    ILogger<OutboxRelayService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var allSent = false;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var relay = scope.ServiceProvider.GetRequiredService<OutboxRelay>();

                // The pass is the retriable unit: the store claims its rows in a transaction, which
                // the write context's retrying strategy allows only inside one of its executions.
                // A pass retried after a transient failure claims again and may send a row twice -
                // at least once, as ever.
                allSent = await scope.ServiceProvider.GetRequiredService<WriteDbContext>().Database
                    .CreateExecutionStrategy()
                    .ExecuteAsync(relay.RelayOnce, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                // The outbox itself could not be read - the database is away. Nothing is lost:
                // the rows stay where they are until the next pass.
                logger.LogError(exception, "An outbox relay pass failed; it is retried.");
            }

            try
            {
                await Task.Delay(allSent ? options.Outbox.PollingInterval : options.Outbox.RetryDelay, time, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
