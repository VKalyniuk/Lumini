using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Users;

/// <summary>
/// Write-side mapping for <see cref="UserMembership"/>, the memberships a user owns through
/// <see cref="User.Memberships"/>. The application and the organization are restricted
/// foreign keys: neither can be deleted from under a member. The delete handlers check for
/// members first and report a business-rule failure, so these constraints are the net behind
/// that check rather than the mechanism.
/// </summary>
internal sealed class UserMembershipConfiguration : IEntityTypeConfiguration<UserMembership>, IWriteModelConfiguration
{
    /// <summary>When the seeded administrator's membership is recorded as having started.</summary>
    public static readonly DateTimeOffset SeededJoinedAt = new(2026, 9, 25, 0, 0, 0, TimeSpan.Zero);

    public void Configure(EntityTypeBuilder<UserMembership> builder)
    {
        builder.ToTable("user_memberships");

        // One membership per user and application: the key is the invariant, and the
        // organization is an ordinary column, so a membership can move.
        builder.HasKey(membership => new { membership.UserId, membership.ApplicationId });

        builder.Property(membership => membership.UserId)
            .HasConversion(id => id.Value, value => new UserId(value))
            .HasColumnName("user_id");

        builder.Property(membership => membership.ApplicationId)
            .HasConversion(id => id.Value, value => new ApplicationId(value))
            .HasColumnName("application_id");

        builder.Property(membership => membership.OrganizationId)
            .HasConversion(id => id.Value, value => new OrganizationId(value))
            .HasColumnName("organization_id");

        // What the delete guards ask: is anybody a member here?
        builder.HasIndex(membership => membership.ApplicationId);
        builder.HasIndex(membership => membership.OrganizationId);

        builder.HasOne<Kmg.Lumini.Access.Domain.Applications.Application>()
            .WithMany()
            .HasForeignKey(membership => membership.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(membership => membership.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        // The seeded administrator is the member of the Platform at the root, which is
        // what lets them sign in to the Platform at all once sign-in requires a membership.
        builder.HasData(new
        {
            UserId = User.PlatformAdministratorId,
            ApplicationId = Kmg.Lumini.Access.Domain.Applications.Application.PlatformApplicationId,
            OrganizationId = Organization.RootId,
            JoinedAt = SeededJoinedAt
        });
    }
}
