using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;

namespace Kmg.Lumini.Notifications.Sdk;

/// <summary>
/// Marker every Notifications resource interface derives from, so <c>AddNotificationsSdk</c>
/// registers them all.
/// </summary>
[ServiceAudience("notifications")]
public interface INotificationsApi : IKmgHttpClient;
