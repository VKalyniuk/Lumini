using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Infrastructure.Domain;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Access.Infrastructure.UnitTests.Domain.Organizations;

// Deleting an organization used to fail for EVERY organization — including a childless
// leaf — inside EF's change tracker, before any SQL was sent: the node's depth-0 self row
// points at it through both closure foreign keys, and the ancestor side was mapped
// Restrict, so EF tried to sever a required relationship and null a non-nullable key.
//
// Remove() runs entirely in the change tracker, so these tests exercise the real mapping
// with no database: the provider is configured but never connected to.
public sealed class OrganizationDeleteTests
{
    private static AccessWriteDbContext Context()
    {
        var options = new DbContextOptionsBuilder<AccessWriteDbContext>()
            .UseNpgsql("Host=localhost;Database=none;Username=none;Password=none")
            .Options;

        return new AccessWriteDbContext(options);
    }

    private static Organization AttachedLeaf(AccessWriteDbContext context)
    {
        var leaf = Organization.CreateChild(Organization.CreateRoot(), "Sales");
        context.Attach(leaf);

        return leaf;
    }

    [Fact]
    public void Remove_WhenOrganizationIsALeaf_DoesNotThrow()
    {
        using var context = Context();
        var leaf = AttachedLeaf(context);

        Should.NotThrow(() => context.Organizations.Remove(leaf));
    }

    [Fact]
    public void Remove_WhenOrganizationIsALeaf_MarksTheOrganizationDeleted()
    {
        using var context = Context();
        var leaf = AttachedLeaf(context);

        context.Organizations.Remove(leaf);

        context.Entry(leaf).State.ShouldBe(EntityState.Deleted);
    }

    [Fact]
    public void Remove_WhenOrganizationIsALeaf_CascadesToItsClosureRows()
    {
        // Including the depth-0 self row, which is the one the old mapping choked on.
        using var context = Context();
        var leaf = AttachedLeaf(context);

        context.Organizations.Remove(leaf);

        var closures = context.ChangeTracker.Entries<OrganizationClosure>().ToList();
        closures.ShouldNotBeEmpty();
        closures.ShouldAllBe(entry => entry.State == EntityState.Deleted);
        closures.ShouldContain(entry =>
            entry.Entity.AncestorId == leaf.Id && entry.Entity.DescendantId == leaf.Id);
    }
}
