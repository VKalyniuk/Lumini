using System.Net;

namespace Kmg.Lumini.Platform.Web.Organizations;

/// <summary>What the organization pages say when a request fails.</summary>
public static class OrganizationMessages
{
    /// <summary>A failed read of the list page's first level.</summary>
    public static string ForList(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.Forbidden => "You may not see organizations here.",
        _ => "The organizations could not be loaded."
    };

    /// <summary>
    /// A failed read of one organization. The gate answers 403 for an organization out of reach
    /// and the service 404 for one that is not there; the page does not say which.
    /// </summary>
    public static string ForRead(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.Forbidden or HttpStatusCode.NotFound => "This organization does not exist, or is not yours to see.",
        _ => "The organization could not be loaded."
    };

    /// <summary>
    /// A failed create or rename: the service's own message - an empty name, one too long, a
    /// refusal - when it sent one.
    /// </summary>
    public static string ForSave(string? serviceMessage) =>
        string.IsNullOrWhiteSpace(serviceMessage) ? "The organization could not be saved." : serviceMessage;

    /// <summary>
    /// A refused delete: the service's own message, which names why - children, applications,
    /// members, or the root - when it sent one.
    /// </summary>
    public static string ForDelete(string? serviceMessage) =>
        string.IsNullOrWhiteSpace(serviceMessage) ? "The organization could not be deleted." : serviceMessage;
}
