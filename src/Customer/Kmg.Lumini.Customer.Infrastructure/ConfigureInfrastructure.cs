using Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Customer.Application.Database;
using Kmg.Lumini.Customer.Application.Subscriptions;
using Kmg.Lumini.Customer.Infrastructure.Database;
using Kmg.Lumini.Customer.Infrastructure.Domain;
using Kmg.Lumini.Customer.Infrastructure.Domain.Subscriptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Kmg.Lumini.Access.Sdk.Gate;
using Microsoft.Extensions.Hosting;

namespace Kmg.Lumini.Customer.Infrastructure;

public static class ConfigureInfrastructure
{
    /// <summary>
    /// Where Customer reaches the Access service: its AppHost resource name, which service
    /// discovery resolves - the AppHost's reference locally, <c>Services__accessapi__http__0</c> in k3s.
    /// </summary>
    public const string AccessAddress = "http://accessapi";

    /// <summary>
    /// Wires the Customer service's persistence - the write and read DbContexts over the
    /// <c>customer</c> connection and schema, the read context's query surface, the repository,
    /// and the shared cache, which a write model requires - the consumer of the <c>customer</c>
    /// queue, and the Access sources the gate asks on a cache miss.
    /// </summary>
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.AddWriteDbContext<CustomerWriteDbContext>(
            "customer",
            npgsql => npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, CustomerSchema.Name));
        builder.AddReadDbContext<CustomerReadDbContext>("customer");
        builder.AddRedisCache("cache");

        // Customer hears what other services report, on a queue of its own, each message once.
        builder.AddMessagingConsumer("customer");

        builder.Services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
        builder.Services.AddScoped<IReadDb>(sp => sp.GetRequiredService<CustomerReadDbContext>());

        // The gate's two sources, for a cache miss: Access owns users, roles and the
        // organization tree, so Customer asks it - with the token the request arrived with -
        // and Access writes the cache while answering.
        builder.Services.AddAccessGateSources(AccessAddress);

        return builder;
    }

    /// <summary>
    /// Creates the <c>customer</c> schema and applies pending write-side migrations at startup.
    /// </summary>
    /// <remarks>
    /// It does not migrate the shared cache: Access owns that schema's shape and applies it, and
    /// Customer starts after Access. Same caveat as Access's: it runs in every replica, so it
    /// belongs in a dedicated migration service before this is scaled out.
    /// </remarks>
    public static async Task MigrateDatabaseAsync(this IHost app, CancellationToken cancellationToken = default)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CustomerWriteDbContext>();

        await dbContext.Database.ExecuteSqlRawAsync(CustomerSchema.CreateIfNotExistsSql, cancellationToken);
        await dbContext.Database.MigrateAsync(cancellationToken);
    }
}
