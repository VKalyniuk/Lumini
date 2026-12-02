using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates.Commands;
using Refit;

namespace Kmg.Lumini.Notifications.Sdk;

/// <summary>
/// The email templates of the caller's active organization: per kind of email, its own override,
/// the nearest ancestor's, or the default (specs 026, 027). The set of kinds is fixed in code, so
/// there is no create; DELETE removes the organization's override.
/// </summary>
[RestResource(EmailTemplateEndpoints.Resource)]
public interface IEmailTemplateApi : INotificationsApi
{
    [Get(EmailTemplateEndpoints.GetList)]
    Task<Result<IReadOnlyList<EmailTemplateSummaryDto>>> GetListAsync(CancellationToken cancellationToken = default);

    [Get(EmailTemplateEndpoints.Get)]
    Task<Result<EmailTemplateDto?>> GetAsync(EmailTemplateKind kind, CancellationToken cancellationToken = default);

    [Put(EmailTemplateEndpoints.Update)]
    Task<Result> UpdateAsync(
        EmailTemplateKind kind,
        [Body] UpdateEmailTemplateCommand command,
        CancellationToken cancellationToken = default);

    [Delete(EmailTemplateEndpoints.RemoveOverride)]
    Task<Result> RemoveOverrideAsync(EmailTemplateKind kind, CancellationToken cancellationToken = default);
}

public static class EmailTemplateEndpoints
{
    public const string Resource = "email-templates";

    public const string GetList = "";

    public const string Get = "/{kind}";

    public const string Update = "/{kind}";

    public const string RemoveOverride = "/{kind}";
}
