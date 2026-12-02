namespace Kmg.Lumini.Access.Sdk.Organizations;

/// <summary>
/// One node of the caller's reach, shaped for a tree that loads its children on demand.
/// </summary>
/// <param name="ParentId">
/// The direct parent while it is itself within reach, otherwise <c>null</c>: a node at the edge
/// of reach is a root of the tree, and no id outside reach is named.
/// </param>
/// <param name="HasChildren">
/// Whether the node has any child. Every child of a reached organization is reached too - reach
/// is a set of whole subtrees - so a client may offer to expand it.
/// </param>
public record OrganizationNodeDto(Guid Id, string Name, int Level, Guid? ParentId, bool HasChildren);
