using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Users;

/// <summary>
/// Write-side mapping for <see cref="UserRole"/>, the assignments a user owns through
/// <see cref="User.Roles"/>, each on one membership. The membership side cascades: an
/// assignment lives on its membership and goes with it. The role side is a restricted
/// foreign key: a role somebody holds cannot be deleted out from under them. The handler
/// checks for assignments first and reports a business-rule failure, so this constraint is
/// the net behind that check rather than the mechanism - reaching it would surface as a
/// concurrency conflict that names the wrong reason.
/// </summary>
internal sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("user_roles");

        builder.HasKey(assignment => new { assignment.UserId, assignment.ApplicationId, assignment.RoleId });

        builder.Property(assignment => assignment.UserId)
            .HasConversion(id => id.Value, value => new UserId(value))
            .HasColumnName("user_id");

        builder.Property(assignment => assignment.ApplicationId)
            .HasConversion(id => id.Value, value => new ApplicationId(value))
            .HasColumnName("application_id");

        builder.Property(assignment => assignment.RoleId)
            .HasConversion(id => id.Value, value => new RoleId(value))
            .HasColumnName("role_id");

        builder.HasIndex(assignment => assignment.RoleId);

        builder.HasOne<Role>()
            .WithMany()
            .HasForeignKey(assignment => assignment.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<UserMembership>()
            .WithMany()
            .HasForeignKey(assignment => new { assignment.UserId, assignment.ApplicationId })
            .OnDelete(DeleteBehavior.Cascade);

        // The seeded administrator holds the seeded Platform Admin role on their Platform
        // membership. Without this row the role exists and nobody can use it, which is the
        // state the platform was in when the role was added.
        builder.HasData(new
        {
            UserId = User.PlatformAdministratorId,
            ApplicationId = Kmg.Lumini.Access.Domain.Applications.Application.PlatformApplicationId,
            RoleId = Role.PlatformAdminId
        });
    }
}
