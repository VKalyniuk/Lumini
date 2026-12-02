using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>Opens a connection to the broker, with everything this service sends and consumes over it.</summary>
public interface IBrokerConnector
{
    Task<IBrokerConnection> ConnectAsync(CancellationToken cancellationToken);
}

/// <summary>An open connection to the broker.</summary>
public interface IBrokerConnection : IAsyncDisposable
{
    /// <summary>Completes when the connection is lost or closed.</summary>
    Task Closed { get; }
}

/// <summary>
/// Holds this service's connection to the broker: connects in the background, and after a failed
/// attempt or a lost connection connects again, <c>Messaging:Reconnect:Delay</c> later.
/// </summary>
/// <remarks>
/// The service never waits on it: it starts, and serves, with the broker away. RabbitMQ.Client's own
/// automatic recovery is off, so this is the one reconnect loop - including for a first connection
/// that fails, which the client's recovery would not retry.
/// </remarks>
public sealed class MessagingHost : BackgroundService
{
    private readonly IBrokerConnector _connector;
    private readonly MessagingOptions _options;
    private readonly ILogger<MessagingHost> _logger;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;

    public MessagingHost(
        IBrokerConnector connector,
        MessagingOptions options,
        TimeProvider time,
        ILogger<MessagingHost> logger)
        : this(connector, options, logger, (delay, cancellationToken) => Task.Delay(delay, time, cancellationToken))
    {
    }

    // The wait between attempts, replaceable so a test can see it asked for and release it.
    internal MessagingHost(
        IBrokerConnector connector,
        MessagingOptions options,
        ILogger<MessagingHost> logger,
        Func<TimeSpan, CancellationToken, Task> delay)
    {
        _connector = connector;
        _options = options;
        _logger = logger;
        _delay = delay;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await _connector.ConnectAsync(stoppingToken);
                _logger.LogInformation("Connected to the message broker.");

                await connection.Closed.WaitAsync(stoppingToken);
                _logger.LogWarning(
                    "The connection to the message broker was lost; reconnecting in {Delay}.",
                    _options.Reconnect.Delay);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    exception,
                    "The message broker could not be reached; retrying in {Delay}.",
                    _options.Reconnect.Delay);
            }

            try
            {
                await _delay(_options.Reconnect.Delay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
