using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Database.Configurations;

/// <summary>Read-side mapping for <see cref="UserMembershipReadModel"/> (the <c>user_memberships</c> table).</summary>
internal sealed class UserMembershipReadModelConfiguration
    : IEntityTypeConfiguration<UserMembershipReadModel>, IReadModelConfiguration
{
    public void Configure(EntityTypeBuilder<UserMembershipReadModel> builder)
    {
        builder.ToTable("user_memberships");

        builder.HasKey(membership => new { membership.UserId, membership.ApplicationId });
    }
}
