using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Organizations;

/// <summary>
/// Write-side mapping for <see cref="OrganizationClosure"/> (the
/// <c>organization_closure</c> table): the closure-table structure that stores every
/// ancestor-to-descendant path. Primary key is (ancestor, descendant); the descendant
/// foreign key is the owning relationship (see <see cref="OrganizationConfiguration"/>),
/// and the ancestor foreign key is added here (restricted) for referential integrity.
/// Seeds the root's depth-0 self row, and Quant Platform's and LeadGen Platform's rows as
/// <see cref="Organization.CreateChild"/> of the root builds them: each itself at depth 0
/// and the root at depth 1.
/// </summary>
internal sealed class OrganizationClosureConfiguration
    : IEntityTypeConfiguration<OrganizationClosure>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<OrganizationClosure> builder)
    {
        builder.ToTable("organization_closure");

        builder.HasKey(closure => new { closure.AncestorId, closure.DescendantId });

        builder.Property(closure => closure.AncestorId)
            .HasConversion(id => id.Value, value => new OrganizationId(value));

        builder.Property(closure => closure.DescendantId)
            .HasConversion(id => id.Value, value => new OrganizationId(value));

        builder.Property(closure => closure.Depth)
            .IsRequired();

        // Speeds up subtree reads (rows for a given ancestor).
        builder.HasIndex(closure => closure.AncestorId);

        // Ancestor-side referential integrity without a navigation, and no second
        // cascade path into organizations at the database level — the descendant side
        // already cascades there.
        //
        // ClientCascade, not Restrict: every node's closure rows include its own depth-0
        // self row, which points at the node through BOTH foreign keys. Under Restrict,
        // deleting the node made EF try to sever that row's ancestor link and null a
        // non-nullable key, so every organization delete failed in the change tracker
        // with "the association ... has been severed" before a single statement ran.
        // ClientCascade lets EF delete the row it already tracks (the descendant side
        // marks the same row deleted). The database-level constraint relaxes from
        // RESTRICT to NO ACTION, which still refuses to orphan untracked subtree rows —
        // it is checked at the end of the statement instead of immediately — so it stays
        // the safety net behind the delete handler's own descendants check.
        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(closure => closure.AncestorId)
            .OnDelete(DeleteBehavior.ClientCascade);

        // Root self-reference (depth 0), and Quant Platform's and LeadGen Platform's paths:
        // each one's self-reference (depth 0) and the root above it (depth 1).
        builder.HasData(
            new
            {
                AncestorId = Organization.RootId,
                DescendantId = Organization.RootId,
                Depth = 0
            },
            new
            {
                AncestorId = Organization.QuantPlatformId,
                DescendantId = Organization.QuantPlatformId,
                Depth = 0
            },
            new
            {
                AncestorId = Organization.RootId,
                DescendantId = Organization.QuantPlatformId,
                Depth = 1
            },
            new
            {
                AncestorId = Organization.LeadGenPlatformId,
                DescendantId = Organization.LeadGenPlatformId,
                Depth = 0
            },
            new
            {
                AncestorId = Organization.RootId,
                DescendantId = Organization.LeadGenPlatformId,
                Depth = 1
            });
    }
}
