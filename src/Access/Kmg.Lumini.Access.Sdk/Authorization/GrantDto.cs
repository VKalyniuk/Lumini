using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;

namespace Kmg.Lumini.Access.Sdk.Authorization;

/// <summary>
/// One grant of one role: an access level over an entity type, by the catalog's stable id, and
/// the organization the role was defined in. The id is kept raw, so a service that does not
/// know it can drop it rather than misread it.
/// </summary>
/// <param name="EntityTypeId">The catalog id of the entity type.</param>
/// <param name="Access">The level granted.</param>
/// <param name="RoleOrganizationId">
/// The organization the role was defined in, which decides where the caller has to stand for it
/// to count. Access always sends it; it is optional so that a reader can tell an answer from an
/// older Access, which does not, and count such a grant as it was counted then.
/// </param>
public record GrantDto(int EntityTypeId, AccessType Access, Guid? RoleOrganizationId = null);
