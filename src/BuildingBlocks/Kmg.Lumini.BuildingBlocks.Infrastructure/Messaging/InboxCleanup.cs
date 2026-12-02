using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Deletes the inbox records older than <c>Messaging:Retention</c>. A consumer has no relay to do
/// it, so it does it itself. A message redelivered after its record is gone would run again; the
/// retention is far longer than any redelivery.
/// </summary>
public sealed class InboxCleanup(IInboxStore inbox, MessagingOptions options, TimeProvider time)
{
    public Task CleanOnce(CancellationToken cancellationToken) =>
        inbox.DeleteHandledBeforeAsync(time.GetUtcNow() - options.Retention, cancellationToken);
}

/// <summary>Runs <see cref="InboxCleanup"/> every <c>Messaging:Cleanup:Interval</c>, in a scope of its own.</summary>
internal sealed class InboxCleanupService(
    IServiceScopeFactory scopes,
    MessagingOptions options,
    TimeProvider time,
    ILogger<InboxCleanupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<InboxCleanup>().CleanOnce(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Old inbox records could not be deleted; it is tried again later.");
            }

            try
            {
                await Task.Delay(options.Cleanup.Interval, time, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
