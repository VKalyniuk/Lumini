namespace Kmg.Lumini.BuildingBlocks.Application.Identity;

/// <summary>
/// A Lumini service calling on its own behalf - a background worker, a startup check - rather
/// than relaying a person's request. Named by the service it is (<c>platform</c>, <c>access</c>).
/// </summary>
/// <remarks>
/// Deliberately not a <see cref="Caller"/>. A service is nobody's identity, belongs to no
/// application and stands in no organization, so it holds no grants: it is admitted per request
/// type by name, and only there (see <c>AllowsServiceAttribute</c>). Keeping it a type of its own
/// means nothing written for people can mistake it for one.
/// </remarks>
/// <param name="Name">The service's name, as its token's <c>svc</c> claim carries it.</param>
public sealed record ServiceCaller(string Name)
{
    /// <summary>
    /// The issuer a service's own token is signed as: <c>lumini:&lt;name&gt;</c>. One place, so the
    /// service minting a token and the service reading it cannot disagree.
    /// </summary>
    public static string IssuerFor(string name) => $"lumini:{name}";
}
