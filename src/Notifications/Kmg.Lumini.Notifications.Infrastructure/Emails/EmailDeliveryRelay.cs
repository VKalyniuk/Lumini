using Kmg.Lumini.Notifications.Application.Emails;
using Kmg.Lumini.Notifications.Domain.Emails;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.Notifications.Infrastructure.Emails;

/// <summary>
/// One pass over the due deliveries: claims them one at a time, sends each, records what became of
/// it and commits it before claiming the next, then deletes the finished records past their
/// retention.
/// </summary>
/// <remarks>
/// <para>
/// Order does not matter between emails, so a delivery the server refuses does not stop the pass.
/// A server that cannot be reached at all does: the email's failure is recorded and the pass ends,
/// rather than wait out the timeout for every delivery after it. A sender that throws counts as
/// such a server.
/// </para>
/// <para>
/// Delivery is at least once: a relay that stops between the server's acceptance and the commit
/// sends that email again. The subject and bodies are never logged - they will carry one-time links.
/// </para>
/// </remarks>
public sealed class EmailDeliveryRelay(
    IEmailDeliveryStore store,
    IEmailSender sender,
    EmailOptions options,
    TimeProvider time,
    ILogger<EmailDeliveryRelay> logger)
{
    public async Task DeliverOnce(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        await store.DeleteFinishedAsync(now - options.Retention.Sent, now - options.Retention.Failed, cancellationToken);

        for (var sent = 0; sent < options.Delivery.BatchSize; sent++)
        {
            var delivery = await store.ClaimNextDueAsync(time.GetUtcNow(), cancellationToken);
            if (delivery is null)
            {
                return;
            }

            var result = await SendAsync(delivery, cancellationToken);
            Record(delivery, result);
            await store.CompleteAsync(cancellationToken);

            if (result is EmailSendResult.Transient { ServerUnreachable: true })
            {
                logger.LogWarning("The SMTP server could not be reached; the pass ends and the next one tries again.");
                return;
            }
        }
    }

    private async Task<EmailSendResult> SendAsync(EmailDelivery delivery, CancellationToken cancellationToken)
    {
        try
        {
            return await sender.SendAsync(
                new EmailMessage(delivery.Recipient, delivery.Subject!, delivery.TextBody!, delivery.HtmlBody),
                cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            return EmailSendResult.TransientFailure($"{exception.GetType().Name}: {exception.Message}", serverUnreachable: true);
        }
    }

    private void Record(EmailDelivery delivery, EmailSendResult result)
    {
        var at = time.GetUtcNow();

        switch (result)
        {
            case EmailSendResult.Permanent permanent:
                delivery.RecordPermanentFailure(permanent.Reason, at);
                logger.LogError(
                    "The email delivery {DeliveryId} was refused for good and has failed: {Error}",
                    delivery.Id,
                    permanent.Reason);
                break;

            case EmailSendResult.Transient transient:
                var delay = EmailDelivery.RetryDelay(delivery.Attempts + 1, options.Delivery.InitialRetryDelay);
                delivery.RecordTransientFailure(transient.Reason, at, delay, options.Delivery.MaxAttempts);
                if (delivery.Status == EmailDeliveryStatus.Failed)
                {
                    logger.LogError(
                        "The email delivery {DeliveryId} failed after {Attempts} attempts: {Error}",
                        delivery.Id,
                        delivery.Attempts,
                        transient.Reason);
                }
                else
                {
                    logger.LogWarning(
                        "The email delivery {DeliveryId} failed (attempt {Attempts}); it is tried again at {NextAttemptAt}: {Error}",
                        delivery.Id,
                        delivery.Attempts,
                        delivery.NextAttemptAt,
                        transient.Reason);
                }

                break;

            default:
                delivery.MarkSent(at);
                logger.LogInformation("The email delivery {DeliveryId} was sent.", delivery.Id);
                break;
        }
    }
}
