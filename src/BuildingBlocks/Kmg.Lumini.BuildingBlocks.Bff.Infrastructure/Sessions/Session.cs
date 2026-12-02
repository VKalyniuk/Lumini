namespace Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;

/// <summary>
/// A signed-in person at one application: what the browser's session token resolves to, and everything
/// the BFF needs to mint a caller token without asking Access again.
/// </summary>
/// <param name="Id">
/// How the BFF addresses the session - to slide it, revoke it, clear its flag. Never sent to
/// the browser, which holds only a random token whose hash finds this row.
/// </param>
/// <param name="UserId">Who this is. Sessions are revoked by person, so this is what a revocation matches on.</param>
/// <param name="ApplicationId">
/// Which application they signed in to. A session belongs to one: entering one application
/// is not entering another.
/// </param>
/// <param name="Issuer">The identity provider that vouched for them - the token's <c>idp</c>.</param>
/// <param name="Subject">That provider's opaque handle for them - the token's <c>sub</c>.</param>
/// <param name="CreatedAt">When they signed in.</param>
/// <param name="IdleExpiresAt">When the session dies if nothing else happens. Slides as they work.</param>
/// <param name="AbsoluteExpiresAt">
/// When it dies whatever happens, so an actively used stolen token is not immortal.
/// </param>
/// <param name="MustChangePassword">
/// Whether a password change is outstanding. Carried on the session because the gate runs on
/// every request and cannot ask Access each time.
/// </param>
/// <param name="ActiveOrganizationId">
/// The organization this session stands in, carried to the service as the caller token's
/// <c>org</c>. Per session, so two devices of one person can stand in different
/// organizations. <c>null</c> for a session opened before sessions carried one; the service
/// places it on the caller's membership. A request the service re-checks against reach, not a grant.
/// </param>
public sealed record Session(
    Guid Id,
    Guid UserId,
    Guid ApplicationId,
    string Issuer,
    string Subject,
    DateTimeOffset CreatedAt,
    DateTimeOffset IdleExpiresAt,
    DateTimeOffset AbsoluteExpiresAt,
    bool MustChangePassword,
    Guid? ActiveOrganizationId);
