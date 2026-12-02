using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Every number and name the bus runs by, from the <c>Messaging</c> section. Each has a default
/// that applies when it is absent, and a deployed environment overrides any of them in its values
/// file without a build.
/// </summary>
public sealed class MessagingOptions
{
    public const string Section = "Messaging";

    /// <summary>The topic exchange every message is published to, its name as the routing key.</summary>
    public string Exchange { get; set; } = "lumini";

    /// <summary>How long sent outbox rows and handled inbox rows are kept before they are deleted.</summary>
    public TimeSpan Retention { get; set; } = TimeSpan.FromDays(7);

    public ReconnectOptions Reconnect { get; set; } = new();

    public RetryOptions Retry { get; set; } = new();

    public OutboxOptions Outbox { get; set; } = new();

    public CleanupOptions Cleanup { get; set; } = new();

    /// <summary>Reads the <c>Messaging</c> section, keeping the default of anything it leaves out.</summary>
    public static MessagingOptions From(IConfiguration configuration)
    {
        var options = new MessagingOptions();
        configuration.GetSection(Section).Bind(options);

        return options;
    }

    public sealed class ReconnectOptions
    {
        /// <summary>The wait between two attempts to reach the broker.</summary>
        public TimeSpan Delay { get; set; } = TimeSpan.FromSeconds(5);
    }

    /// <summary>A consumer's retries of a message whose handler throws.</summary>
    public sealed class RetryOptions
    {
        /// <summary>How many times a failed message is retried before it goes to the dead-letter queue.</summary>
        public int Attempts { get; set; } = 5;

        /// <summary>The wait before each retry: the TTL of the consumer's retry queue.</summary>
        public TimeSpan Delay { get; set; } = TimeSpan.FromSeconds(30);
    }

    public sealed class CleanupOptions
    {
        /// <summary>How often a consumer deletes the inbox records older than the retention.</summary>
        public TimeSpan Interval { get; set; } = TimeSpan.FromHours(1);
    }

    public sealed class OutboxOptions
    {
        /// <summary>
        /// The wait after a send the broker refused or could not take. The outbox retries without
        /// limit: a broker that is down is no reason to lose a message.
        /// </summary>
        public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(30);

        /// <summary>How often the relay looks for pending rows when the last pass sent everything.</summary>
        public TimeSpan PollingInterval { get; set; } = TimeSpan.FromSeconds(1);

        /// <summary>How many pending rows one pass of the relay claims.</summary>
        public int BatchSize { get; set; } = 100;
    }
}
