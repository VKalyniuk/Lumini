using Kmg.Lumini.LeadGenSearch.Infrastructure.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.Database.Migrations;

// Spec LG-008, rules 1 and 12. The migration's operations are read, not run: that it applies to
// empty and existing databases waits for the integration tier.
public sealed class LeadSchemaMigrationTests
{
    [Fact]
    public void LeadSchemaMigration_ExistingSearchShape_IsUnchangedWithoutLeadBackfill()
    {
        var options = new DbContextOptionsBuilder<LeadGenSearchWriteDbContext>()
            .UseNpgsql("Host=no-such-host.invalid;Database=none")
            .UseSnakeCaseNamingConvention()
            .Options;
        using var context = new LeadGenSearchWriteDbContext(options);
        var assembly = context.GetService<IMigrationsAssembly>();

        var migrationIds = assembly.Migrations.Keys.Order().ToArray();
        migrationIds.Length.ShouldBe(2);
        migrationIds[0].ShouldEndWith("_Initial");
        migrationIds[1].ShouldEndWith("_Leads");

        var migration = assembly.CreateMigration(assembly.Migrations[migrationIds[1]], context.Database.ProviderName!);

        // Up only creates the two new tables and their indexes: no existing table is altered, and
        // no row is written, so no search is backfilled into a lead.
        var up = migration.UpOperations;
        up.ShouldAllBe(operation => operation is CreateTableOperation || operation is CreateIndexOperation);
        up.OfType<CreateTableOperation>().Select(table => table.Name)
            .ShouldBe(["business_identities", "leads"], ignoreOrder: true);
        up.OfType<CreateIndexOperation>().Select(index => index.Table).Distinct()
            .ShouldBe(["business_identities", "leads"], ignoreOrder: true);

        // Down removes the leads before the identities they reference, and nothing else.
        migration.DownOperations.ShouldAllBe(operation => operation is DropTableOperation);
        migration.DownOperations.Cast<DropTableOperation>().Select(table => table.Name)
            .ShouldBe(["leads", "business_identities"]);
    }
}
