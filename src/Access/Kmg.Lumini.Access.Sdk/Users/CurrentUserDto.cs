using Kmg.Lumini.Access.Sdk.Roles;

namespace Kmg.Lumini.Access.Sdk.Users;

/// <summary>
/// Who is signed in and what they may do. What a client needs to render signed-in state
/// without asking a second time.
/// </summary>
/// <param name="LastName"><c>null</c> when the user has none.</param>
/// <param name="Email">The address they sign in with, so a client can show it back to them.</param>
/// <param name="Roles">
/// The roles on the caller's membership in the application they entered, for an
/// administrative view of who holds what. Empty with no application or no membership there.
/// </param>
/// <param name="EffectiveAccesses">
/// The union of those roles' grants, flattened to one level per entity type. The union
/// rather than the roles' own grants, so a client reads one flat answer instead of
/// recomputing the ladder across roles and getting it subtly wrong. Reuses
/// <see cref="RoleAccessDto"/> because an effective grant is the same triple.
/// </param>
/// <param name="ActiveOrganizationId">
/// Where the caller stands now in the application they entered: what the service decided from
/// their session and their memberships, not what the session asked for. <c>null</c> when they
/// have no membership there, in which case every gated request is refused.
/// </param>
/// <param name="ActiveOrganizationName">
/// The name of <paramref name="ActiveOrganizationId"/>, so a client can show where the caller
/// stands without a second read. <c>null</c> exactly when that id is.
/// </param>
/// <param name="Memberships">The caller's memberships in the application they entered.</param>
public record CurrentUserDto(
    Guid Id,
    string FirstName,
    string? LastName,
    string Email,
    IReadOnlyList<RoleDto> Roles,
    IReadOnlyList<RoleAccessDto> EffectiveAccesses,
    Guid? ActiveOrganizationId,
    string? ActiveOrganizationName,
    IReadOnlyList<UserMembershipDto> Memberships);
