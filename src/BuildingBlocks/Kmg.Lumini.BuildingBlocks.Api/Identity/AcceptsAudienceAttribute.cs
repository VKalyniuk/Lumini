namespace Kmg.Lumini.BuildingBlocks.Api.Identity;

/// <summary>
/// Endpoint metadata: this endpoint also counts a caller whose token was minted for
/// <see cref="Audience"/>, another service's audience, rather than this one's own. Added on a
/// route group with <c>.WithMetadata(...)</c>.
/// </summary>
/// <remarks>
/// A service forwards the token it received when it asks another for facts on the caller's
/// behalf. Accepting that audience everywhere would let the forwarding service - or whoever took
/// it over - call any route of the other as the user; declaring it per endpoint keeps it to the
/// routes that exist for that purpose.
/// </remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class AcceptsAudienceAttribute(string audience) : Attribute
{
    public string Audience { get; } = audience;
}
