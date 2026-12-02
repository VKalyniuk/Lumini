namespace Kmg.Lumini.BuildingBlocks.Application.Identity;

/// <summary>
/// The person behind the current request, identified by the provider that vouched for
/// them (<paramref name="Issuer"/>) and that provider's stable, opaque handle for them
/// (<paramref name="Subject"/>). Together the pair resolves to exactly one user.
/// </summary>
/// <remarks>
/// Besides who the person is, it carries where the request is from: the application they
/// entered and the organization their session stands in. Both are context, not grants, and
/// either may be absent without the person being any less a caller. It carries no name, no
/// claims, and above all no permissions: authorization is derived from the user's roles on
/// every request, so a role change takes effect immediately rather than whenever the
/// caller's token is next refreshed, and the service decides for itself what the application
/// and the organization permit.
/// </remarks>
/// <param name="Issuer">
/// The identity provider, e.g. <c>lumini:local</c>. Not the issuer of the transport token —
/// see <c>ICallerIdentity</c>.
/// </param>
/// <param name="Subject">
/// The provider's identifier for the person. Opaque and stable: never an email address or a
/// sign-in name, both of which can change while the person does not.
/// </param>
/// <param name="ApplicationId">
/// The application the caller signed in to, or <c>null</c> when the request does not say.
/// </param>
/// <param name="ActiveOrganizationId">
/// The organization the caller's session stands in, or <c>null</c> when it names none. A
/// request, not a fact: the service honours it only while it is within the caller's reach.
/// </param>
public sealed record Caller(
    string Issuer,
    string Subject,
    Guid? ApplicationId = null,
    Guid? ActiveOrganizationId = null);
