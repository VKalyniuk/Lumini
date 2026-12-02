namespace Kmg.Lumini.Access.Application.Organizations.ReadModels;

/// <summary>
/// Read-side projection of a closure-table row (<c>organization_closure</c>). Read
/// handlers join these to resolve hierarchy — e.g. a node's direct parent is its
/// depth-1 ancestor.
/// </summary>
public sealed class OrganizationClosureReadModel
{
    public Guid AncestorId { get; init; }

    public Guid DescendantId { get; init; }

    public int Depth { get; init; }
}
