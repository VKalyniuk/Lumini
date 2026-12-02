namespace Kmg.Lumini.Access.Sdk.Credentials;

/// <summary>
/// What a successful credential check hands back: who the caller is at the identity seam,
/// and nothing a client could mistake for authorization.
/// </summary>
/// <remarks>
/// It carries no roles and no grants. Those are read per request, which is what makes a
/// role change take effect on the next request instead of at the next sign-in.
/// </remarks>
/// <param name="UserId">
/// The user this credential belongs to. Here because the BFF keys sessions by person and
/// revokes by person; <paramref name="Subject"/> cannot stand in for it, being a
/// caller-supplied opaque value that happens to equal the id only for the seeded
/// administrator.
/// </param>
/// <param name="Issuer">The identity provider vouching for them, always <c>lumini:local</c> here.</param>
/// <param name="Subject">That provider's stable, opaque handle for them - what the minted token's <c>sub</c> carries.</param>
/// <param name="MustChangePassword">
/// Whether somebody other than the owner chose the current password. While true the BFF
/// blocks everything but changing it and signing out.
/// </param>
/// <param name="ActiveOrganizationId">
/// Where the session starts: the organization last switched to while it is within reach,
/// otherwise their membership's organization. <c>null</c> means the password is right and the person is a member
/// of nothing in the application being entered - the BFF refuses them entry.
/// </param>
public record VerifiedCallerDto(
    Guid UserId,
    string Issuer,
    string Subject,
    bool MustChangePassword,
    Guid? ActiveOrganizationId = null);
