namespace Kmg.Lumini.Access.Sdk.Organizations;

/// <summary>
/// A node of the organization hierarchy. <paramref name="ParentId"/> is null for the
/// root ("Platform") and the direct parent's id otherwise, derived from the closure
/// table (the depth-1 ancestor).
/// </summary>
public record OrganizationDto(Guid Id, string Name, int Level, Guid? ParentId);
