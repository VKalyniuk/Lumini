using System.Net;

namespace Kmg.Lumini.Platform.Web.Applications;

/// <summary>What the application pages say when a request fails.</summary>
public static class ApplicationMessages
{
    /// <summary>
    /// A failed read of one application. The gate answers 403 for an application out of reach
    /// and the service 404 for one that is not there; the page does not say which.
    /// </summary>
    public static string ForRead(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.Forbidden or HttpStatusCode.NotFound => "This application does not exist, or is not yours to see.",
        _ => "The application could not be loaded."
    };

    /// <summary>
    /// A failed create or update: the service's own message - an empty name, settings that are
    /// not valid JSON, a refusal - when it sent one.
    /// </summary>
    public static string ForSave(string? serviceMessage) =>
        string.IsNullOrWhiteSpace(serviceMessage) ? "The application could not be saved." : serviceMessage;
}
