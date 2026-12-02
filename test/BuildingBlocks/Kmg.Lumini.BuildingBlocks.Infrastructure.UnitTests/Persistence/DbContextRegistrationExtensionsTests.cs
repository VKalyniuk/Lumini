using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests.Persistence;

public class DbContextRegistrationExtensionsTests
{
    private sealed class TestWriteDbContext(DbContextOptions<TestWriteDbContext> options) : WriteDbContext(options);

    private static HostApplicationBuilder BuilderWithWriteModel()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:test"] = "Host=localhost;Port=5433;Database=lumini;Username=lumini;Password=password"
        });
        builder.AddWriteDbContext<TestWriteDbContext>("test");
        builder.Services.AddSingleton(Substitute.For<IPublisher>());

        return builder;
    }

    [Fact]
    public void AddWriteDbContext_RegistersOneInvalidationQueuePerScope()
    {
        using var host = BuilderWithWriteModel().Build();

        using var first = host.Services.CreateScope();
        using var second = host.Services.CreateScope();
        var queue = first.ServiceProvider.GetRequiredService<CacheInvalidationQueue>();

        // Handlers queue through the port and the commit flushes the queue: one object.
        first.ServiceProvider.GetRequiredService<ICacheInvalidation>().ShouldBeSameAs(queue);
        second.ServiceProvider.GetRequiredService<CacheInvalidationQueue>().ShouldNotBeSameAs(queue);
    }

    [Fact]
    public async Task AddWriteDbContext_WithoutACacheService_FailsAtStartupNamingAddRedisCache()
    {
        using var host = BuilderWithWriteModel().Build();

        var thrown = await Should.ThrowAsync<InvalidOperationException>(
            () => host.StartAsync(TestContext.Current.CancellationToken));

        thrown.Message.ShouldContain("AddRedisCache");
    }
}
