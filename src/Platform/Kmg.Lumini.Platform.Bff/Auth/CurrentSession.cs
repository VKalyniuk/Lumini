using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;

namespace Kmg.Lumini.Platform.Bff.Auth;

/// <summary>
/// The session this request belongs to, resolved once from the bearer token and read by everything
/// downstream - the proxy transform that mints a token, the gate that blocks a caller with an
/// outstanding password change, and the auth endpoints.
/// </summary>
internal sealed class CurrentSession
{
    public Session? Value { get; set; }
}
