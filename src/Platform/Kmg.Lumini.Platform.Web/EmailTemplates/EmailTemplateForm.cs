using Kmg.Lumini.Notifications.Sdk.EmailTemplates;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates.Commands;

namespace Kmg.Lumini.Platform.Web.EmailTemplates;

/// <summary>
/// The email template page's three fields as typed, and what is sent from them. Kept in plain C#
/// so what is sent and what is offered are tested without rendering. Whether a template could
/// send a broken email is the service's to decide; its reason is shown on a refused Save.
/// </summary>
public sealed class EmailTemplateForm
{
    public string Subject { get; set; } = string.Empty;

    public string TextBody { get; set; } = string.Empty;

    public string HtmlBody { get; set; } = string.Empty;

    /// <summary>The edit page's starting point: the text the kind is sent with now.</summary>
    public static EmailTemplateForm FromDto(EmailTemplateDto template) => new()
    {
        Subject = template.Subject,
        TextBody = template.TextBody,
        HtmlBody = template.HtmlBody ?? string.Empty,
    };

    /// <summary>Whether Save can be pressed: a subject and a plain-text body that are not blank.</summary>
    public bool CanSave() => !string.IsNullOrWhiteSpace(Subject) && !string.IsNullOrWhiteSpace(TextBody);

    /// <summary>The command; an HTML body left empty or blank is sent as none.</summary>
    public UpdateEmailTemplateCommand ToCommand(EmailTemplateKind kind) => new()
    {
        Kind = kind,
        Subject = Subject,
        TextBody = TextBody,
        HtmlBody = string.IsNullOrWhiteSpace(HtmlBody) ? null : HtmlBody,
    };

    /// <summary>
    /// "Remove override" is offered only where there is something to remove - an override of the
    /// active organization itself, not an ancestor's - and only to a caller who may write. The
    /// service still decides.
    /// </summary>
    public static bool CanRemoveOverride(EmailTemplateDto template, bool canWrite) =>
        canWrite && template.Source == EmailTemplateSource.Overridden;

    /// <summary>
    /// Where the text comes from, as the pages say it (spec 027). An ancestor is named when the
    /// caller may read it; otherwise it is "an organization above".
    /// </summary>
    public static string SourceText(EmailTemplateSource source, string? organizationName) => source switch
    {
        EmailTemplateSource.Overridden => "Overridden here",
        EmailTemplateSource.Inherited => $"Inherited from {organizationName ?? "an organization above"}",
        _ => "Default",
    };

    /// <summary>
    /// The kind a route names, by its member name (<c>Invitation</c>, <c>PasswordReset</c>). A
    /// number, or a name that is not a kind, is no kind: the page shows it as not found.
    /// </summary>
    public static bool TryParseKind(string? value, out EmailTemplateKind kind)
    {
        kind = default;
        return !string.IsNullOrWhiteSpace(value)
            && !char.IsAsciiDigit(value[0])
            && value[0] != '-'
            && Enum.TryParse(value, ignoreCase: true, out kind)
            && Enum.IsDefined(kind);
    }
}
