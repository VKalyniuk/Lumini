using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Applications;

/// <summary>
/// Write-side mapping for the <see cref="Application"/> aggregate. The hardcoded
/// <see cref="ApplicationType"/> is stored as its id, the JSON settings as
/// <c>jsonb</c>, and the owning organization as a restricted foreign key. Seeds the
/// Platform application into the Platform (root) organization, the Quant application
/// into Quant Platform and the LeadGen application into LeadGen Platform.
/// </summary>
internal sealed class ApplicationConfiguration
    : IEntityTypeConfiguration<Kmg.Lumini.Access.Domain.Applications.Application>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<Kmg.Lumini.Access.Domain.Applications.Application> builder)
    {
        builder.ToTable("applications");

        builder.HasKey(application => application.Id);

        builder.Property(application => application.Id)
            .HasConversion(id => id.Value, value => new ApplicationId(value))
            .ValueGeneratedNever();

        builder.Property(application => application.OrganizationId)
            .HasConversion(id => id.Value, value => new OrganizationId(value))
            .HasColumnName("organization_id");

        builder.Property(application => application.Type)
            .HasConversion(type => type.Id, id => ApplicationType.FromId(id)!)
            .HasColumnName("type_id");

        builder.Property(application => application.Name)
            .HasMaxLength(Kmg.Lumini.Access.Domain.Applications.Application.NameMaxLength)
            .IsRequired();

        builder.Property(application => application.Settings)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.HasIndex(application => application.OrganizationId);

        // An application belongs to exactly one organization; restrict organization
        // deletes so an application is never orphaned.
        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(application => application.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        // Seed the Platform application in the Platform (root) organization, the Quant
        // application in Quant Platform with the languages Quant offers (spec Q-058), and
        // the LeadGen application in LeadGen Platform with empty settings (spec LG-001).
        builder.HasData(
            new
            {
                Id = Kmg.Lumini.Access.Domain.Applications.Application.PlatformApplicationId,
                OrganizationId = Organization.RootId,
                Type = ApplicationType.Platform,
                Name = "Platform",
                Settings = Kmg.Lumini.Access.Domain.Applications.Application.EmptySettings
            },
            new
            {
                Id = Kmg.Lumini.Access.Domain.Applications.Application.QuantApplicationId,
                OrganizationId = Organization.QuantPlatformId,
                Type = ApplicationType.Quant,
                Name = "Quant",
                Settings = Kmg.Lumini.Access.Domain.Applications.Application.QuantDefaultSettings
            },
            new
            {
                Id = Kmg.Lumini.Access.Domain.Applications.Application.LeadGenApplicationId,
                OrganizationId = Organization.LeadGenPlatformId,
                Type = ApplicationType.LeadGen,
                Name = "LeadGen",
                Settings = Kmg.Lumini.Access.Domain.Applications.Application.EmptySettings
            });
    }
}
