namespace Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;

/// <summary>
/// Names the service an SDK goes to, on the SDK's marker interface, so a caller token minted for
/// one of its clients carries that service's audience.
/// </summary>
/// <remarks>
/// The audience is <c>lumini:&lt;cluster id&gt;</c>, the convention the BFF already mints person
/// tokens by. Declared by the SDK rather than configured beside each client, so a registration
/// cannot name the wrong service.
/// </remarks>
/// <param name="clusterId">The service's cluster id: <c>access</c>, <c>customer</c>.</param>
[AttributeUsage(AttributeTargets.Interface, AllowMultiple = false, Inherited = false)]
public sealed class ServiceAudienceAttribute(string clusterId) : Attribute
{
    public string ClusterId { get; } = clusterId;

    /// <summary>The audience a caller token for this service carries.</summary>
    public string Audience => $"lumini:{ClusterId}";
}
