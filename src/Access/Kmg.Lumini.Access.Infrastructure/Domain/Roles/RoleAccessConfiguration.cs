using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Domain.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Access.Infrastructure.Domain.Roles;

/// <summary>
/// Write-side mapping for <see cref="RoleAccess"/> (the <c>role_access</c> table): a
/// role's access grants. Primary key is (role, entity type), so a role holds at most one
/// grant per entity type. The entity type is stored as its hardcoded integer id (no
/// table) and the access level as an integer. Seeds the Platform Admin role's grants:
/// every entity type at <see cref="AccessType.Write"/>; the Quant Admin role's grants:
/// every entity type in <see cref="EntityTypeAccess.QuantTypes"/> at
/// <see cref="AccessType.Write"/>; and the LeadGen Admin role's grants: every entity type
/// in <see cref="EntityTypeAccess.LeadGenTypes"/> at <see cref="AccessType.Write"/>.
/// </summary>
internal sealed class RoleAccessConfiguration : IEntityTypeConfiguration<RoleAccess>, IWriteModelConfiguration
{
    public void Configure(EntityTypeBuilder<RoleAccess> builder)
    {
        builder.ToTable("role_access");

        builder.HasKey(access => new { access.RoleId, access.EntityTypeAccessId });

        builder.Property(access => access.RoleId)
            .HasConversion(id => id.Value, value => new RoleId(value));

        builder.Property(access => access.EntityTypeAccessId);

        builder.Property(access => access.Access)
            .HasConversion<int>()
            .HasColumnName("access_type");

        // Seed the Platform Admin role's grants: all entity types with Write access.
        builder.HasData(EntityTypeAccess.All.Select(entityType => new
        {
            RoleId = Role.PlatformAdminId,
            EntityTypeAccessId = entityType.Id,
            Access = AccessType.Write
        }));

        // Seed the Quant Admin role's grants: the entity types Quant owns with Write access.
        builder.HasData(EntityTypeAccess.QuantTypes.Select(entityType => new
        {
            RoleId = Role.QuantAdminId,
            EntityTypeAccessId = entityType.Id,
            Access = AccessType.Write
        }));

        // Seed the LeadGen Admin role's grants: the entity types LeadGen owns with Write
        // access.
        builder.HasData(EntityTypeAccess.LeadGenTypes.Select(entityType => new
        {
            RoleId = Role.LeadGenAdminId,
            EntityTypeAccessId = entityType.Id,
            Access = AccessType.Write
        }));
    }
}
