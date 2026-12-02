using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Infrastructure.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using AccessApplication = Kmg.Lumini.Access.Domain.Applications.Application;

namespace Kmg.Lumini.Access.Infrastructure.UnitTests.Domain.Applications;

// The LeadGen application is the only one of its single-instance type: no create ever builds
// it, so its seeded row is checked here. Read from the model's seed data, opening no
// connection.
public sealed class SeededLeadGenApplicationTests
{
    [Fact]
    public void Seed_LeadGenApplication_IsLeadGenOfTypeLeadGenInLeadGenPlatformWithEmptySettings()
    {
        var options = new DbContextOptionsBuilder<AccessWriteDbContext>()
            .UseNpgsql("Host=localhost;Database=none;Username=none;Password=none")
            .Options;

        using var context = new AccessWriteDbContext(options);

        // Seed data lives in the design-time model, not the read-optimized runtime one.
        var application = context.GetService<IDesignTimeModel>().Model
            .FindEntityType(typeof(AccessApplication))!
            .GetSeedData()
            .Where(row => Equals(row[nameof(AccessApplication.Id)], AccessApplication.LeadGenApplicationId))
            .ShouldHaveSingleItem();

        application[nameof(AccessApplication.Name)].ShouldBe("LeadGen");
        application[nameof(AccessApplication.Type)].ShouldBe(ApplicationType.LeadGen);
        application[nameof(AccessApplication.OrganizationId)].ShouldBe(Organization.LeadGenPlatformId);
        application[nameof(AccessApplication.Settings)].ShouldBe(AccessApplication.EmptySettings);
    }
}
