using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Notifications.Sdk.EmailTemplates.Commands;

/// <summary>
/// Removes the caller's active organization's override of one kind of email, so the kind is sent
/// with the next override up its path, or the built-in default (spec 027). Where there is none it
/// succeeds and does nothing.
/// </summary>
/// <remarks>Acts in the active organization, as every template request does.</remarks>
[RequiresPermission(EntityType.EmailTemplate, AccessType.Write)]
public class RemoveEmailTemplateOverrideCommand : ICommand, IOrganizationScopedRequest
{
    public EmailTemplateKind Kind { get; set; }

    Guid? IOrganizationScopedRequest.TargetOrganizationId => null;
}
