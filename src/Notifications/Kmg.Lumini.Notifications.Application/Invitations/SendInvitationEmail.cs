using Kmg.Lumini.Access.Sdk.Messages;
using Kmg.Lumini.BuildingBlocks.Application.Messaging;
using Kmg.Lumini.Notifications.Application.EmailTemplates;
using Kmg.Lumini.Notifications.Application.Emails;
using Kmg.Lumini.Notifications.Domain.Emails;
using Kmg.Lumini.Notifications.Domain.Templates;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.Notifications.Application.Invitations;

/// <summary>
/// Access invited a user: their invitation email is recorded for the relay to send.
/// </summary>
/// <remarks>
/// A message handler, not a command: no gate runs, because the invitation was authorized in
/// Access, where it was issued. It records one delivery and nothing else; the bus commits it
/// once, with the inbox record.
///
/// An address no mail server could take is this handler's to drop, not the bus's to retry:
/// <see cref="EmailDelivery.Create"/> would throw on it, and the message would go round five
/// retries into the dead-letter queue to fail the same way each time. It is logged by user id -
/// never the address, never the token - and handled.
///
/// What the email says is the override nearest to the recipient's organization, which the
/// message's path names, or the built-in default (<see cref="TemplatedEmail"/>), read before
/// anything is recorded.
/// </remarks>
internal sealed class SendInvitationEmail(
    IEmailDeliveryRepository deliveries,
    IEmailTemplateRepository templates,
    FrontendOptions options,
    TimeProvider clock,
    ILogger<SendInvitationEmail> logger) : IMessageHandler<UserInvitedMessage>
{
    public async Task Handle(UserInvitedMessage message, CancellationToken cancellationToken)
    {
        if (!EmailDelivery.IsValidRecipient(message.Email))
        {
            logger.LogWarning(
                "The invitation for user {UserId} was not sent: their address is not one valid recipient.",
                message.UserId);

            return;
        }

        var values = new EmailTemplateValues(
            message.FirstName,
            message.Email,
            options.LinkTo("invitation", message.Token),
            message.ExpiresAt);
        var email = await TemplatedEmail.RenderAsync(
            templates, TemplateKind.Invitation, message.OrganizationAncestry, values, cancellationToken);

        deliveries.Add(EmailDelivery.Create(message.Email, email.Subject, email.TextBody, email.HtmlBody, clock.GetUtcNow()));
    }
}
