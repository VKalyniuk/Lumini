using Kmg.Lumini.Access.Sdk.Messages;
using Kmg.Lumini.BuildingBlocks.Application.Messaging;

namespace Kmg.Lumini.Notifications.Application.EmailTemplates;

/// <summary>
/// Access deleted an organization: its email template overrides go with it (spec 027).
/// </summary>
/// <remarks>
/// A message handler, not a command: no gate runs, because the deletion was authorized in Access,
/// where it happened. It does exactly what the message says - removes that organization's
/// overrides, and nothing else. Access refuses to delete an organization with descendants, so no
/// child's override is left behind. The bus commits the change once, with the inbox record.
/// </remarks>
internal sealed class RemoveEmailTemplatesOfDeletedOrganization(IEmailTemplateRepository templates)
    : IMessageHandler<OrganizationDeletedMessage>
{
    public async Task Handle(OrganizationDeletedMessage message, CancellationToken cancellationToken)
    {
        foreach (var template in await templates.ListByOrganizationAsync(message.OrganizationId, cancellationToken))
        {
            templates.Remove(template);
        }
    }
}
