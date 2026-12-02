using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Roles.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Database.Configurations;

/// <summary>Read-side mapping for <see cref="RoleReadModel"/> (the <c>roles</c> table).</summary>
internal sealed class RoleReadModelConfiguration
    : IEntityTypeConfiguration<RoleReadModel>, IReadModelConfiguration
{
    public void Configure(EntityTypeBuilder<RoleReadModel> builder)
    {
        builder.ToTable("roles");

        builder.HasKey(role => role.Id);
        builder.Property(role => role.Id).ValueGeneratedNever();
        builder.Property(role => role.Name).IsRequired();
    }
}
