using Kmg.Lumini.BuildingBlocks.Domain.Authorization;

namespace Kmg.Lumini.BuildingBlocks.Application.Authorization;

/// <summary>
/// One grant a role holds: an access level over an entity type, by its catalog id, and the
/// organization of the role it came from.
/// </summary>
/// <remarks>
/// A record rather than a value tuple because it is serialized: <c>System.Text.Json</c> writes
/// properties and skips fields, and a tuple's <c>Item1</c>/<c>Item2</c> are fields, so every
/// grant would be stored as <c>{}</c> and read back as nothing held.
/// <para>
/// <see cref="RoleOrganizationId"/> is optional so that a grant written before it existed - in a
/// cache entry, or by an older Access - still reads, as <c>null</c>. Such a grant counts wherever
/// the caller stands, as every grant did then; the owner of the authorization data always fills it.
/// </para>
/// </remarks>
/// <param name="EntityTypeId">The catalog id of the entity type.</param>
/// <param name="Access">The level granted.</param>
/// <param name="RoleOrganizationId">
/// The organization the role was defined in; <c>null</c> when the writer did not say.
/// </param>
public sealed record Grant(int EntityTypeId, AccessType Access, Guid? RoleOrganizationId = null);
