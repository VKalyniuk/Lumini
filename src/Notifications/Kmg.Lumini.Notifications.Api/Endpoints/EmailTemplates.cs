using Kmg.Lumini.BuildingBlocks.Api.Endpoints;
using Kmg.Lumini.Notifications.Sdk;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates.Commands;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates.Queries;

namespace Kmg.Lumini.Notifications.Api.Endpoints;

/// <summary>
/// The email templates (specs 026, 027). The set of kinds is fixed in code: there is no create,
/// and DELETE removes the active organization's override rather than the kind.
/// </summary>
internal class EmailTemplates : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup($"/api/{EmailTemplateEndpoints.Resource}");

        group.MediateGet<GetEmailTemplatesQuery>(EmailTemplateEndpoints.GetList);
        group.MediateGet<GetEmailTemplateQuery>(EmailTemplateEndpoints.Get);
        group.MediatePut<UpdateEmailTemplateCommand>(EmailTemplateEndpoints.Update);
        group.MediateDelete<RemoveEmailTemplateOverrideCommand>(EmailTemplateEndpoints.RemoveOverride);
    }
}
