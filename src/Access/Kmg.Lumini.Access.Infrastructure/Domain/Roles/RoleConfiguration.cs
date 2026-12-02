using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Roles;

/// <summary>
/// Write-side mapping for the <see cref="Role"/> aggregate. The aggregate owns its
/// access grants, mapped as the <see cref="Role.Accesses"/> collection. The owning
/// organization is a restricted foreign key so a role is never orphaned. Seeds the
/// Platform Admin role into the Platform (root) organization, the Quant Admin role into
/// Quant Platform and the LeadGen Admin role into LeadGen Platform; their grants are seeded
/// by <see cref="RoleAccessConfiguration"/>.
/// </summary>
internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles");

        builder.HasKey(role => role.Id);

        builder.Property(role => role.Id)
            .HasConversion(id => id.Value, value => new RoleId(value))
            .ValueGeneratedNever();

        builder.Property(role => role.OrganizationId)
            .HasConversion(id => id.Value, value => new OrganizationId(value))
            .HasColumnName("organization_id");

        builder.Property(role => role.Name)
            .HasMaxLength(Role.NameMaxLength)
            .IsRequired();

        builder.HasIndex(role => role.OrganizationId);

        // A role belongs to exactly one organization; restrict organization deletes so a
        // role is never orphaned.
        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(role => role.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        // The role owns its access grants via the role foreign key; deleting the role
        // removes its grants.
        builder.HasMany(role => role.Accesses)
            .WithOne()
            .HasForeignKey(access => access.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(role => role.Accesses)
            .HasField("_accesses")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Seed the Platform Admin role in the Platform (root) organization, the Quant Admin
        // role in Quant Platform, and the LeadGen Admin role in LeadGen Platform.
        builder.HasData(
            new
            {
                Id = Role.PlatformAdminId,
                OrganizationId = Organization.RootId,
                Name = Role.PlatformAdminName
            },
            new
            {
                Id = Role.QuantAdminId,
                OrganizationId = Organization.QuantPlatformId,
                Name = Role.QuantAdminName
            },
            new
            {
                Id = Role.LeadGenAdminId,
                OrganizationId = Organization.LeadGenPlatformId,
                Name = Role.LeadGenAdminName
            });
    }
}
