using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Kmg.Lumini.BuildingBlocks.Bff.UnitTests.Sessions;

public class PersistenceModelTests
{
    private static BffDbContext Create()
    {
        // Builds the model only; nothing connects.
        var options = new DbContextOptionsBuilder<BffDbContext>()
            .UseNpgsql("Host=localhost;Database=unused", npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(BffDbContext).Assembly.FullName);
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", BffSchema.Name);
            })
            .UseSnakeCaseNamingConvention()
            .Options;
        return new BffDbContext(options);
    }

    [Fact]
    public void PersistenceModel_ExtractedOwner_PreservesSchemaAndMigrationIdentifiers()
    {
        using var context = Create();

        BffSchema.Name.ShouldBe("bff");
        context.Model.GetDefaultSchema().ShouldBe("bff");

        var sessions = context.Model.GetEntityTypes().Single(e => e.GetTableName() == "sessions");
        sessions.GetSchema().ShouldBe("bff");

        var migrations = context.GetService<IMigrationsAssembly>().Migrations.Keys.Order().ToArray();
        migrations.ShouldBe(
        [
            "20260921213022_InitialCreate",
            "20260924092638_SessionTokenHash",
            "20260924213140_SessionActiveOrganization",
        ]);
    }
}
