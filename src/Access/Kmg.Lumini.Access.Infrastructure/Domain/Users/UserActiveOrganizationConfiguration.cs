using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Users;

/// <summary>
/// Write-side mapping for <see cref="UserActiveOrganization"/>, where a user's next sign-in
/// starts. Unlike a membership it holds nothing up: every foreign key cascades, and a user
/// whose remembered organization is gone simply starts at their membership's.
/// </summary>
internal sealed class UserActiveOrganizationConfiguration
    : IEntityTypeConfiguration<UserActiveOrganization>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<UserActiveOrganization> builder)
    {
        builder.ToTable("user_last_active_organizations");

        // One per application: the key is the rule.
        builder.HasKey(active => new { active.UserId, active.ApplicationId });

        builder.Property(active => active.UserId)
            .HasConversion(id => id.Value, value => new UserId(value))
            .HasColumnName("user_id");

        builder.Property(active => active.ApplicationId)
            .HasConversion(id => id.Value, value => new ApplicationId(value))
            .HasColumnName("application_id");

        builder.Property(active => active.OrganizationId)
            .HasConversion(id => id.Value, value => new OrganizationId(value))
            .HasColumnName("organization_id");

        builder.HasOne<Kmg.Lumini.Access.Domain.Applications.Application>()
            .WithMany()
            .HasForeignKey(active => active.ApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(active => active.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
