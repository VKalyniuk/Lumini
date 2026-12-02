using System.Net;

namespace Kmg.Lumini.Platform.Web.Roles;

/// <summary>What the role pages say when a request fails.</summary>
public static class RoleMessages
{
    /// <summary>
    /// A failed read of one role. The gate answers 403 for a role out of reach and the service
    /// 404 for one that is not there; the page does not say which.
    /// </summary>
    public static string ForRead(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.Forbidden or HttpStatusCode.NotFound => "This role does not exist, or is not yours to see.",
        _ => "The role could not be loaded."
    };

    /// <summary>
    /// A failed create or update: the service's own message - an empty name, a grant beyond
    /// what the caller holds - when it sent one.
    /// </summary>
    public static string ForSave(string? serviceMessage) =>
        string.IsNullOrWhiteSpace(serviceMessage) ? "The role could not be saved." : serviceMessage;
}
