using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Infrastructure.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Kmg.Lumini.Access.Infrastructure.UnitTests.Domain.Roles;

// The Quant Admin role holds Write on the entity types Quant owns and on nothing else - no
// platform type may creep in. The set is empty until Quant brings an entity type, so the
// role has no grants yet. Read from the model's seed data, opening no connection.
public sealed class SeededQuantAdminTests
{
    private static IReadOnlyList<IDictionary<string, object?>> SeedFor<TEntity>()
        where TEntity : class
    {
        var options = new DbContextOptionsBuilder<AccessWriteDbContext>()
            .UseNpgsql("Host=localhost;Database=none;Username=none;Password=none")
            .Options;

        using var context = new AccessWriteDbContext(options);

        // Seed data lives in the design-time model, not the read-optimized runtime one.
        return context.GetService<IDesignTimeModel>().Model
            .FindEntityType(typeof(TEntity))!
            .GetSeedData()
            .ToList();
    }

    [Fact]
    public void Seed_QuantAdmin_IsNamedQuantAdminInQuantPlatform()
    {
        var role = SeedFor<Role>()
            .Where(row => Equals(row[nameof(Role.Id)], Role.QuantAdminId))
            .ShouldHaveSingleItem();

        role[nameof(Role.Name)].ShouldBe(Role.QuantAdminName);
        role[nameof(Role.OrganizationId)].ShouldBe(Organization.QuantPlatformId);
    }

    [Fact]
    public void Seed_QuantAdmin_HoldsWriteOnExactlyTheQuantTypes()
    {
        var grants = SeedFor<RoleAccess>()
            .Where(row => Equals(row[nameof(RoleAccess.RoleId)], Role.QuantAdminId))
            .ToList();

        grants.Select(row => (int)row[nameof(RoleAccess.EntityTypeAccessId)]!)
            .ShouldBe(EntityTypeAccess.QuantTypes.Select(entityType => entityType.Id), ignoreOrder: true);
        grants.ShouldAllBe(row => (AccessType)row[nameof(RoleAccess.Access)]! == AccessType.Write);
    }
}
