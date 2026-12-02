using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Notifications.Domain.Templates;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates.Commands;

namespace Kmg.Lumini.Notifications.Application.EmailTemplates;

/// <summary>
/// Changes the text one kind of email is sent with for the caller's active organization: stores
/// an override there, or changes the one there. An ancestor's override is never touched (spec
/// 027). The pipeline commits the change.
/// </summary>
/// <remarks>
/// A template that could send a broken email throws before anything is staged, and is answered
/// 400. Two saves race and the last one wins; two first saves at one organization race on the
/// unique key, and the loser is answered 409 (spec 028).
/// </remarks>
internal sealed class Update(IEmailTemplateRepository templates, ICallerContext callerContext)
    : ICommandHandler<UpdateEmailTemplateCommand>
{
    public async Task Handle(UpdateEmailTemplateCommand request, CancellationToken cancellationToken)
    {
        var kind = TemplateKinds.ToDomain(request.Kind)
            ?? throw new NotFoundException($"There is no email template '{request.Kind}'.");

        var organization = await callerContext.ActiveOrganizationAsync(cancellationToken)
            ?? throw new ForbiddenException("The caller stands in no organization.");

        var here = await templates.GetAsync(organization, kind, cancellationToken);
        if (here is not null)
        {
            here.Update(request.Subject, request.TextBody, request.HtmlBody);
            return;
        }

        await templates.AddAsync(
            EmailTemplate.Create(organization, kind, request.Subject, request.TextBody, request.HtmlBody),
            cancellationToken);
    }
}
