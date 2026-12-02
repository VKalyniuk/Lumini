namespace Kmg.Lumini.Access.Sdk.Roles;

/// <summary>
/// A role belonging to one organization, with its set of access grants (at most one
/// per entity type).
/// </summary>
public record RoleDto(Guid Id, Guid OrganizationId, string Name, IReadOnlyList<RoleAccessDto> Accesses);
