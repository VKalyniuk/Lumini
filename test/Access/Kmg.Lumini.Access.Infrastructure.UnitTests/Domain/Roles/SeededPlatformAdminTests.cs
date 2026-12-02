using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Infrastructure.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Kmg.Lumini.Access.Infrastructure.UnitTests.Domain.Roles;

// The Platform Admin role is how a fresh environment is administered at all, so it holds Write
// over every entity type the catalog knows - including one a later service brings, such as
// Subscription. Read from the model's seed data, so an entry added to the catalog without its
// grant is caught here rather than by an administrator who cannot reach the new pages.
public sealed class SeededPlatformAdminTests
{
    [Fact]
    public void Seed_PlatformAdmin_HoldsWriteOnEveryCatalogType()
    {
        var options = new DbContextOptionsBuilder<AccessWriteDbContext>()
            .UseNpgsql("Host=localhost;Database=none;Username=none;Password=none")
            .Options;

        using var context = new AccessWriteDbContext(options);

        // Seed data lives in the design-time model, not the read-optimized runtime one.
        var grants = context.GetService<IDesignTimeModel>().Model
            .FindEntityType(typeof(RoleAccess))!
            .GetSeedData()
            .Where(row => Equals(row[nameof(RoleAccess.RoleId)], Role.PlatformAdminId))
            .ToList();

        grants.Select(row => (int)row[nameof(RoleAccess.EntityTypeAccessId)]!)
            .ShouldBe(EntityTypeAccess.All.Select(entityType => entityType.Id), ignoreOrder: true);
        grants.ShouldAllBe(row => (AccessType)row[nameof(RoleAccess.Access)]! == AccessType.Write);
    }
}
