namespace Kmg.Lumini.Notifications.Domain.Emails;

/// <summary>Where an <see cref="EmailDelivery"/> stands.</summary>
public enum EmailDeliveryStatus
{
    /// <summary>Waiting to be sent, or to be tried again after a transient failure.</summary>
    Pending = 0,

    /// <summary>Accepted by the SMTP server. Final.</summary>
    Sent = 1,

    /// <summary>Refused for good, or out of attempts. Final; never retried.</summary>
    Failed = 2,
}
