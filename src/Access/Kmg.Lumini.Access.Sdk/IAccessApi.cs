using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;

namespace Kmg.Lumini.Access.Sdk;

/// <summary>
/// Marker every Access resource interface derives from, so <c>AddAccessSdk</c> registers them all.
/// </summary>
[ServiceAudience("access")]
public interface IAccessApi : IKmgHttpClient
{
}
