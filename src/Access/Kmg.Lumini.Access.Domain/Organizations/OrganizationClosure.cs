namespace Kmg.Lumini.Access.Domain.Organizations;

/// <summary>
/// A single ancestor-to-descendant path of the organization closure table: it
/// records that <see cref="AncestorId"/> is an ancestor of <see cref="DescendantId"/>
/// exactly <see cref="Depth"/> levels above it, where depth 0 is a node's reference
/// to itself.
/// </summary>
/// <remarks>
/// A node's closure rows (the rows whose descendant is that node) are owned by that
/// node, so attaching a child only ever inserts rows for the child and never mutates
/// any existing organization. The full set of rows lets a subtree or an ancestor
/// chain be read with a single flat query.
/// </remarks>
public sealed class OrganizationClosure
{
    public OrganizationId AncestorId { get; private set; }

    public OrganizationId DescendantId { get; private set; }

    public int Depth { get; private set; }

    private OrganizationClosure(OrganizationId ancestorId, OrganizationId descendantId, int depth)
    {
        AncestorId = ancestorId;
        DescendantId = descendantId;
        Depth = depth;
    }

    // Required by EF Core to materialize the row before setting its state.
    private OrganizationClosure()
    {
    }

    /// <summary>The depth-0 row that points a node at itself.</summary>
    internal static OrganizationClosure SelfReference(OrganizationId id) => new(id, id, 0);

    /// <summary>An ancestor path row for a descendant at the given depth.</summary>
    internal static OrganizationClosure Link(OrganizationId ancestorId, OrganizationId descendantId, int depth) =>
        new(ancestorId, descendantId, depth);
}
