using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.Customer.Infrastructure.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kmg.Lumini.Customer.Infrastructure.UnitTests.Database;

public sealed class ConfigureInfrastructureTests
{
    private static HostApplicationBuilder Builder()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:customer"] = "Host=localhost;Port=5433;Database=lumini;Username=lumini;Password=password;Search Path=customer",
            ["ConnectionStrings:cache"] = "localhost:6379",
            ["ConnectionStrings:messaging"] = "amqp://guest:guest@localhost:5672"
        });

        builder.AddInfrastructure();

        return builder;
    }

    [Fact]
    public void AddInfrastructure_WhenRegisteringWriteDbContext_StoresMigrationsHistoryInCustomerSchema()
    {
        var builder = Builder();
        builder.Services.AddSingleton(Substitute.For<IPublisher>());

        using var host = builder.Build();
        var options = host.Services.GetRequiredService<DbContextOptions<CustomerWriteDbContext>>();
        var relational = options.Extensions.OfType<RelationalOptionsExtension>().ShouldHaveSingleItem();

        relational.MigrationsHistoryTableName.ShouldBe("__EFMigrationsHistory");
        relational.MigrationsHistoryTableSchema.ShouldBe("customer");
    }

    [Fact]
    public void AddInfrastructure_RegistersTheRedisCacheService()
    {
        // The shared store, which a write model requires: the commit removes the keys a change
        // makes stale through it. Customer queues none of the authorization keys; Access writes
        // and removes those.
        var cache = Builder().Services
            .Where(descriptor => descriptor.ServiceType == typeof(ICacheService))
            .ShouldHaveSingleItem();

        cache.ImplementationType.ShouldNotBeNull().Name.ShouldBe("RedisCacheService");
        cache.Lifetime.ShouldBe(ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddInfrastructure_RegistersTheAccessGateSources()
    {
        // The gate asks Access on a cache miss, through the shared Access.Sdk.Gate sources.
        var services = Builder().Services;

        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(IUserContextSource));
        services.ShouldContain(descriptor => descriptor.ServiceType == typeof(IOrganizationAncestrySource));
    }
}
