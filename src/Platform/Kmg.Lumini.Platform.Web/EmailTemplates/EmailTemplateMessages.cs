using System.Net;

namespace Kmg.Lumini.Platform.Web.EmailTemplates;

/// <summary>What the email template pages say when a request fails.</summary>
public static class EmailTemplateMessages
{
    /// <summary>A failed read of the list page.</summary>
    public static string ForList(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.Forbidden => "You may not see the email templates here.",
        _ => "The email templates could not be loaded."
    };

    /// <summary>
    /// A failed read of one template. The gate answers 403 to a caller without the right and the
    /// service 404 for a kind that is not there; the page does not say which.
    /// </summary>
    public static string ForRead(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.Forbidden or HttpStatusCode.NotFound => "This email template does not exist, or is not yours to see.",
        _ => "The email template could not be loaded."
    };

    /// <summary>
    /// A refused Save: the service's own message - an unknown placeholder, a body without its
    /// link, a refusal - when it sent one.
    /// </summary>
    public static string ForSave(string? serviceMessage) =>
        string.IsNullOrWhiteSpace(serviceMessage) ? "The email template could not be saved." : serviceMessage;

    /// <summary>A refused "Remove override": the service's own message when it sent one.</summary>
    public static string ForRemoveOverride(string? serviceMessage) =>
        string.IsNullOrWhiteSpace(serviceMessage) ? "The override could not be removed." : serviceMessage;
}
