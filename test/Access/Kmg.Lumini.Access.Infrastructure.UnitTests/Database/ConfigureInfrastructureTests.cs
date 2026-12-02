using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.Access.Infrastructure.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kmg.Lumini.Access.Infrastructure.UnitTests.Database;

public sealed class ConfigureInfrastructureTests
{
    [Fact]
    public void AddInfrastructure_WhenRegisteringWriteDbContext_StoresMigrationsHistoryInAccessSchema()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:access"] = "Host=localhost;Port=5433;Database=lumini;Username=lumini;Password=password;Search Path=access",
            ["ConnectionStrings:cache"] = "localhost:6379",
            ["ConnectionStrings:messaging"] = "amqp://guest:guest@localhost:5672"
        });

        builder.AddInfrastructure();
        builder.Services.AddSingleton(Substitute.For<IPublisher>());

        using var host = builder.Build();
        var options = host.Services.GetRequiredService<DbContextOptions<AccessWriteDbContext>>();
        var relationalOptions = options.Extensions.OfType<RelationalOptionsExtension>().SingleOrDefault();

        relationalOptions.ShouldNotBeNull();
        relationalOptions.MigrationsHistoryTableName.ShouldBe("__EFMigrationsHistory");
        relationalOptions.MigrationsHistoryTableSchema.ShouldBe("access");
    }

    [Fact]
    public void AddInfrastructure_RegistersTheRedisCacheService()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:access"] = "Host=localhost;Port=5433;Database=lumini;Username=lumini;Password=password;Search Path=access",
            ["ConnectionStrings:cache"] = "localhost:6379",
            ["ConnectionStrings:messaging"] = "amqp://guest:guest@localhost:5672"
        });

        builder.AddInfrastructure();

        // The shared store from BuildingBlocks, not a cache of Access's own: the throttle and
        // the authorization entries live in the shared cache server, where every service reaches
        // them.
        var cache = builder.Services.Where(descriptor => descriptor.ServiceType == typeof(ICacheService)).ShouldHaveSingleItem();
        cache.ImplementationType.ShouldNotBeNull().Name.ShouldBe("RedisCacheService");
        cache.Lifetime.ShouldBe(ServiceLifetime.Singleton);
    }
}
