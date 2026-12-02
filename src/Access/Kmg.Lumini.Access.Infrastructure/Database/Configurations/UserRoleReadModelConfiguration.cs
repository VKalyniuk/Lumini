using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Database.Configurations;

/// <summary>Read-side mapping for <see cref="UserRoleReadModel"/> (the <c>user_roles</c> table).</summary>
internal sealed class UserRoleReadModelConfiguration
    : IEntityTypeConfiguration<UserRoleReadModel>, IReadModelConfiguration
{
    public void Configure(EntityTypeBuilder<UserRoleReadModel> builder)
    {
        builder.ToTable("user_roles");

        builder.HasKey(assignment => new { assignment.UserId, assignment.ApplicationId, assignment.RoleId });
    }
}
