using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Roles.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Database.Configurations;

/// <summary>Read-side mapping for <see cref="RoleAccessReadModel"/> (the <c>role_access</c> table).</summary>
internal sealed class RoleAccessReadModelConfiguration
    : IEntityTypeConfiguration<RoleAccessReadModel>, IReadModelConfiguration
{
    public void Configure(EntityTypeBuilder<RoleAccessReadModel> builder)
    {
        builder.ToTable("role_access");

        builder.HasKey(access => new { access.RoleId, access.EntityTypeAccessId });
        builder.Property(access => access.Access)
            .HasConversion<int>()
            .HasColumnName("access_type");
    }
}
