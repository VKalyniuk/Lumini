using Kmg.Lumini.Notifications.Application.EmailTemplates;
using Kmg.Lumini.Notifications.Domain.Templates;

namespace Kmg.Lumini.Notifications.Application.Emails;

/// <summary>
/// What one email of a kind says: the override nearest to the recipient's organization on its
/// path to the root, or the kind's built-in default, rendered with the email's values (specs 026,
/// 027).
/// </summary>
/// <remarks>
/// The path comes in the message, from Access; a message without one stands at the root. The
/// template is read when the email is recorded, so an edit applies to every email recorded after
/// it commits, and a delivery already recorded keeps the text it was rendered with.
/// </remarks>
internal static class TemplatedEmail
{
    public static async Task<RenderedEmail> RenderAsync(
        IEmailTemplateRepository templates,
        TemplateKind kind,
        IReadOnlyList<Guid>? organizationAncestry,
        EmailTemplateValues values,
        CancellationToken cancellationToken)
    {
        var path = EmailTemplateResolution.PathOf(organizationAncestry);
        var overrides = await templates.ListForAsync(kind, path, cancellationToken);

        return EmailTemplateResolution.Resolve(kind, path, overrides).Render(values);
    }
}
