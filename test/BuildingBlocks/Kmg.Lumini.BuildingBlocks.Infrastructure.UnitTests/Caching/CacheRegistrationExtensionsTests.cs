using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using StackExchange.Redis;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests.Caching;

public class CacheRegistrationExtensionsTests
{
    private static HostApplicationBuilder BuilderWithConnection()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:cache"] = "cache:6379,user=access,password=secret,abortConnect=false"
        });

        return builder;
    }

    // Registered after the cache, so it wins: no test opens a socket.
    private static void ReplaceTheConnection(HostApplicationBuilder builder) =>
        builder.Services.AddSingleton(Substitute.For<IConnectionMultiplexer>());

    [Fact]
    public void AddRedisCache_MissingConnectionString_Throws()
    {
        var builder = Host.CreateApplicationBuilder();

        var thrown = Should.Throw<InvalidOperationException>(() => builder.AddRedisCache("cache"));

        thrown.Message.ShouldContain("'cache'");
    }

    [Fact]
    public void AddRedisCache_ReaderAndService_AreOneSingleton()
    {
        var builder = BuilderWithConnection();
        builder.AddRedisCache("cache");
        ReplaceTheConnection(builder);

        using var host = builder.Build();
        using var first = host.Services.CreateScope();
        using var second = host.Services.CreateScope();
        var once = first.ServiceProvider.GetRequiredService<ICacheService>();

        once.ShouldBeOfType<RedisCacheService>();
        second.ServiceProvider.GetRequiredService<ICacheService>().ShouldBeSameAs(once);
        first.ServiceProvider.GetRequiredService<ICacheReader>().ShouldBeSameAs(once);
        second.ServiceProvider.GetRequiredService<ICacheReader>().ShouldBeSameAs(once);
    }

    [Fact]
    public void AddRedisCache_Options_DisableChannelTieBreakerAndRefusedCommands()
    {
        var builder = BuilderWithConnection();
        builder.AddRedisCache("cache");

        using var host = builder.Build();
        var options = host.Services.GetRequiredService<RedisCacheConnection>().Options;

        options.User.ShouldBe("access");
        options.Password.ShouldBe("secret");
        options.AbortOnConnectFail.ShouldBeFalse();
        options.ConfigurationChannel.ShouldBe("");
        options.TieBreaker.ShouldBe("");
        options.ConnectTimeout.ShouldBe(5000);
        options.SyncTimeout.ShouldBe(5000);
        options.AsyncTimeout.ShouldBe(5000);

        // The client states a disabled command as "$NAME=" in its configuration string.
        var settings = options.ToString().Split(',');
        settings.ShouldContain("$SUBSCRIBE=");
        settings.ShouldContain("$CONFIG=");
        settings.ShouldContain("$CLUSTER=");
        settings.ShouldContain("$SENTINEL=");
    }

    [Fact]
    public void AddRedisCacheReader_RegistersReaderOnly()
    {
        var builder = BuilderWithConnection();
        builder.AddRedisCacheReader("cache");
        ReplaceTheConnection(builder);

        using var host = builder.Build();

        host.Services.GetRequiredService<ICacheReader>().ShouldBeOfType<RedisCacheService>();
        host.Services.GetService<ICacheService>().ShouldBeNull();
    }
}
