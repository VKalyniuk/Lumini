using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates.Commands;

namespace Kmg.Lumini.Notifications.Application.EmailTemplates;

/// <summary>
/// Removes the caller's active organization's override of one kind of email, so the kind is sent
/// with the next override up its path, or the default (spec 027). Where there is none it succeeds
/// and does nothing.
/// </summary>
internal sealed class RemoveOverride(IEmailTemplateRepository templates, ICallerContext callerContext)
    : ICommandHandler<RemoveEmailTemplateOverrideCommand>
{
    public async Task Handle(RemoveEmailTemplateOverrideCommand request, CancellationToken cancellationToken)
    {
        var kind = TemplateKinds.ToDomain(request.Kind)
            ?? throw new NotFoundException($"There is no email template '{request.Kind}'.");

        var organization = await callerContext.ActiveOrganizationAsync(cancellationToken)
            ?? throw new ForbiddenException("The caller stands in no organization.");

        if (await templates.GetAsync(organization, kind, cancellationToken) is { } here)
        {
            templates.Remove(here);
        }
    }
}
