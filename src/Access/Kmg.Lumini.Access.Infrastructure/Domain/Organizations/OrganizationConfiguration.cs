using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Organizations;

/// <summary>
/// Write-side mapping for the <see cref="Organization"/> aggregate. The aggregate
/// owns its closure ancestor rows (the rows whose descendant is this node), mapped
/// as the <see cref="Organization.Ancestors"/> collection. Seeds the hardcoded root
/// ("Platform", level 1), the built-in Quant Platform ("Quant Platform", level 2) and the
/// built-in LeadGen Platform ("LeadGen Platform", level 2), children of the root; their
/// closure rows are seeded by
/// <see cref="OrganizationClosureConfiguration"/>.
/// </summary>
internal sealed class OrganizationConfiguration : IEntityTypeConfiguration<Organization>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable("organizations");

        builder.HasKey(organization => organization.Id);

        builder.Property(organization => organization.Id)
            .HasConversion(id => id.Value, value => new OrganizationId(value))
            .ValueGeneratedNever();

        builder.Property(organization => organization.Name)
            .HasMaxLength(Organization.NameMaxLength)
            .IsRequired();

        builder.Property(organization => organization.Level)
            .IsRequired();

        // The node owns its ancestor closure rows via the descendant foreign key;
        // deleting the node removes its own ancestor paths.
        builder.HasMany(organization => organization.Ancestors)
            .WithOne()
            .HasForeignKey(closure => closure.DescendantId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(organization => organization.Ancestors)
            .HasField("_ancestors")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Hardcoded top organization, and Quant Platform and LeadGen Platform as its built-in
        // children.
        builder.HasData(
            new
            {
                Id = Organization.RootId,
                Name = Organization.RootName,
                Level = Organization.RootLevel
            },
            new
            {
                Id = Organization.QuantPlatformId,
                Name = Organization.QuantPlatformName,
                Level = Organization.RootLevel + 1
            },
            new
            {
                Id = Organization.LeadGenPlatformId,
                Name = Organization.LeadGenPlatformName,
                Level = Organization.RootLevel + 1
            });
    }
}
