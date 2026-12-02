using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Database.Configurations;

/// <summary>Read-side mapping for <see cref="UserActiveOrganizationReadModel"/> (the <c>user_last_active_organizations</c> table).</summary>
internal sealed class UserActiveOrganizationReadModelConfiguration
    : IEntityTypeConfiguration<UserActiveOrganizationReadModel>, IReadModelConfiguration
{
    public void Configure(EntityTypeBuilder<UserActiveOrganizationReadModel> builder)
    {
        builder.ToTable("user_last_active_organizations");

        builder.HasKey(active => new { active.UserId, active.ApplicationId });
    }
}
