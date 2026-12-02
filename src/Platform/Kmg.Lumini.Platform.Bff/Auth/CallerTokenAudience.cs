using Yarp.ReverseProxy.Configuration;

namespace Kmg.Lumini.Platform.Bff.Auth;

/// <summary>
/// Which audience a caller token is minted for: the service it is going to, named after the
/// YARP cluster that reaches it. Each service accepts only tokens for its own audience, so a
/// token minted for one is refused by another.
/// </summary>
/// <remarks>
/// A convention rather than a setting, so a new cluster needs no audience configured beside it
/// and cannot be given the wrong one. The signing key is shared and symmetric, so this
/// separates services by configuration, not by cryptography (spec 015).
/// </remarks>
internal static class CallerTokenAudience
{
    /// <summary>The cluster that reaches the Access service, which the BFF's own SDK calls go to.</summary>
    public const string AccessClusterId = "access";

    /// <summary>The audience of the service behind <paramref name="clusterId"/>.</summary>
    public static string For(string clusterId) => $"lumini:{clusterId}";

    /// <summary>The audience of the service a proxied route goes to.</summary>
    /// <exception cref="InvalidOperationException">The route names no cluster.</exception>
    public static string ForRoute(RouteConfig route) =>
        For(route.ClusterId is { Length: > 0 } clusterId
            ? clusterId
            : throw new InvalidOperationException($"Route '{route.RouteId}' names no cluster, so no caller token can be minted for it."));

    /// <summary>The audience of the BFF's own SDK calls, which all go to Access.</summary>
    public static string ForSdk => For(AccessClusterId);
}
