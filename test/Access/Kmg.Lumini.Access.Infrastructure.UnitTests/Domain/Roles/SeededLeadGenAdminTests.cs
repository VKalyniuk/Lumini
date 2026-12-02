using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Infrastructure.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Kmg.Lumini.Access.Infrastructure.UnitTests.Domain.Roles;

// The LeadGen Admin role holds Write on the entity types LeadGen owns and on nothing else - no
// platform type may creep in. Read from the model's seed data, opening no connection.
public sealed class SeededLeadGenAdminTests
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
    public void Seed_LeadGenAdmin_IsNamedLeadGenAdminInLeadGenPlatform()
    {
        var role = SeedFor<Role>()
            .Where(row => Equals(row[nameof(Role.Id)], Role.LeadGenAdminId))
            .ShouldHaveSingleItem();

        role[nameof(Role.Name)].ShouldBe(Role.LeadGenAdminName);
        role[nameof(Role.OrganizationId)].ShouldBe(Organization.LeadGenPlatformId);
    }

    [Fact]
    public void Seed_LeadGenAdmin_HoldsWriteOnExactlyTheLeadGenTypes()
    {
        var grants = SeedFor<RoleAccess>()
            .Where(row => Equals(row[nameof(RoleAccess.RoleId)], Role.LeadGenAdminId))
            .ToList();

        grants.Select(row => (int)row[nameof(RoleAccess.EntityTypeAccessId)]!)
            .ShouldBe(EntityTypeAccess.LeadGenTypes.Select(entityType => entityType.Id), ignoreOrder: true);
        grants.ShouldAllBe(row => (AccessType)row[nameof(RoleAccess.Access)]! == AccessType.Write);
    }

    // Lead Write is seeded for the two admin roles only; the Quant Admin role and every
    // custom role gain nothing.
    [Fact]
    public void SeededRoles_LeadWrite_AddedOnlyToPlatformAndLeadGenAdmins()
    {
        var grants = SeedFor<RoleAccess>()
            .Where(row => (int)row[nameof(RoleAccess.EntityTypeAccessId)]! == EntityTypeAccess.Lead.Id)
            .ToList();

        grants.Select(row => row[nameof(RoleAccess.RoleId)])
            .ShouldBe([Role.PlatformAdminId, Role.LeadGenAdminId], ignoreOrder: true);
        grants.ShouldAllBe(row => (AccessType)row[nameof(RoleAccess.Access)]! == AccessType.Write);
    }
}
