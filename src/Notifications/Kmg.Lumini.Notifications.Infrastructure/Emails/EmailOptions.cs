using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.Notifications.Infrastructure.Emails;

/// <summary>
/// What every email is sent as, how long its record is kept, and how the delivery relay runs, from
/// the <c>Email</c> section. Every value but <see cref="From"/> has a default that applies when it is
/// absent.
/// </summary>
public sealed class EmailOptions
{
    public const string Section = "Email";

    /// <summary>
    /// The sender of every email, e.g. <c>Lumini &lt;no-reply@lumini.local&gt;</c>. Required: there is
    /// no address that would be right everywhere, so a missing one fails startup.
    /// </summary>
    public string From { get; set; } = string.Empty;

    public RetentionOptions Retention { get; set; } = new();

    public DeliveryOptions Delivery { get; set; } = new();

    /// <summary>Reads the <c>Email</c> section, keeping the default of anything it leaves out.</summary>
    /// <exception cref="InvalidOperationException"><c>Email:From</c> is not configured.</exception>
    public static EmailOptions Read(IConfiguration configuration)
    {
        var options = new EmailOptions();
        configuration.GetSection(Section).Bind(options);

        if (string.IsNullOrWhiteSpace(options.From))
        {
            throw new InvalidOperationException(
                $"'{Section}:From' is not configured. Every email needs a sender address, e.g. 'Lumini <no-reply@example.com>'.");
        }

        return options;
    }

    /// <summary>How long the record of a finished delivery is kept, its content already cleared.</summary>
    public sealed class RetentionOptions
    {
        public TimeSpan Sent { get; set; } = TimeSpan.FromDays(7);

        /// <summary>Longer than <see cref="Sent"/>: nothing alerts on a failed delivery yet.</summary>
        public TimeSpan Failed { get; set; } = TimeSpan.FromDays(30);
    }

    public sealed class DeliveryOptions
    {
        /// <summary>How often the relay looks for due deliveries.</summary>
        public TimeSpan PollingInterval { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>How many deliveries one pass of the relay sends at most.</summary>
        public int BatchSize { get; set; } = 50;

        /// <summary>How many failed attempts make a delivery failed for good.</summary>
        public int MaxAttempts { get; set; } = 6;

        /// <summary>The wait after the first failed attempt; it doubles after each one after it.</summary>
        public TimeSpan InitialRetryDelay { get; set; } = TimeSpan.FromMinutes(1);
    }
}
