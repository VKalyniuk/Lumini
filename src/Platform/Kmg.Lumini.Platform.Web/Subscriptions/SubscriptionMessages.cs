using System.Net;

namespace Kmg.Lumini.Platform.Web.Subscriptions;

/// <summary>What the subscription pages say when a request fails.</summary>
public static class SubscriptionMessages
{
    /// <summary>A failed read of the list page.</summary>
    public static string ForList(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.Forbidden => "You may not see subscriptions here.",
        _ => "The subscriptions could not be loaded."
    };

    /// <summary>
    /// A failed read of one subscription. The gate answers 403 for a subscription out of reach
    /// and the service 404 for one that is not there; the page does not say which.
    /// </summary>
    public static string ForRead(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.Forbidden or HttpStatusCode.NotFound => "This subscription does not exist, or is not yours to see.",
        _ => "The subscription could not be loaded."
    };

    /// <summary>
    /// A failed create or rename: the service's own message - an empty name, one too long, a
    /// refusal - when it sent one.
    /// </summary>
    public static string ForSave(string? serviceMessage) =>
        string.IsNullOrWhiteSpace(serviceMessage) ? "The subscription could not be saved." : serviceMessage;

    /// <summary>A refused delete: the service's own message when it sent one.</summary>
    public static string ForDelete(string? serviceMessage) =>
        string.IsNullOrWhiteSpace(serviceMessage) ? "The subscription could not be deleted." : serviceMessage;
}
