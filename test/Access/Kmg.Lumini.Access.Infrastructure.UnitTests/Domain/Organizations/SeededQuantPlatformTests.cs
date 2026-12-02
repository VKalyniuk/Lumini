using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Infrastructure.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Kmg.Lumini.Access.Infrastructure.UnitTests.Domain.Organizations;

// Quant Platform is seeded rather than created, so nothing but these tests checks that its
// rows are what Organization.CreateChild of the root would have built. Read from the model's
// seed data, opening no connection.
public sealed class SeededQuantPlatformTests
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

    private static List<IDictionary<string, object?>> QuantPlatformClosure() =>
        SeedFor<OrganizationClosure>()
            .Where(row => Equals(row[nameof(OrganizationClosure.DescendantId)], Organization.QuantPlatformId))
            .ToList();

    [Fact]
    public void Seed_QuantPlatform_IsNamedQuantPlatformAtLevelTwo()
    {
        var organization = SeedFor<Organization>()
            .Where(row => Equals(row[nameof(Organization.Id)], Organization.QuantPlatformId))
            .ShouldHaveSingleItem();

        organization[nameof(Organization.Name)].ShouldBe(Organization.QuantPlatformName);
        organization[nameof(Organization.Level)].ShouldBe(2);
    }

    [Fact]
    public void Seed_QuantPlatformClosure_HoldsItselfAtDepthZeroAndTheRootAtDepthOne()
    {
        var paths = QuantPlatformClosure()
            .Select(row => ((OrganizationId)row[nameof(OrganizationClosure.AncestorId)]!,
                (int)row[nameof(OrganizationClosure.Depth)]!))
            .ToList();

        paths.ShouldBe(
            new[] { (Organization.QuantPlatformId, 0), (Organization.RootId, 1) },
            ignoreOrder: true);
    }

    [Fact]
    public void Seed_QuantPlatformClosure_MatchesWhatCreateChildOfRootBuilds()
    {
        var child = Organization.CreateChild(Organization.CreateRoot(), "Child");
        var built = child.Ancestors
            .Select(path => (AncestorIsSelf: path.AncestorId == child.Id,
                AncestorIsRoot: path.AncestorId == Organization.RootId,
                path.Depth))
            .ToList();

        var seeded = QuantPlatformClosure()
            .Select(row => ((OrganizationId)row[nameof(OrganizationClosure.AncestorId)]!,
                (int)row[nameof(OrganizationClosure.Depth)]!))
            .Select(path => (AncestorIsSelf: path.Item1 == Organization.QuantPlatformId,
                AncestorIsRoot: path.Item1 == Organization.RootId,
                Depth: path.Item2))
            .ToList();

        seeded.ShouldBe(built, ignoreOrder: true);
    }
}
