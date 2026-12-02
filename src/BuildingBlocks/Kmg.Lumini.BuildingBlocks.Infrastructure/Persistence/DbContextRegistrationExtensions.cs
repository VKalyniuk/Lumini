using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// Registration helpers that wire a service's read and write DbContexts for
/// PostgreSQL with the conventions shared across the platform (snake_case naming,
/// connection resiliency, migrations assembly, domain-event dispatch on write).
/// </summary>
/// <remarks>
/// CQRS is expressed at the connection level: pass a distinct write and read
/// connection name. They may resolve to the same physical database today and be
/// split later (e.g. a read replica) without changing application or domain code.
/// </remarks>
public static class DbContextRegistrationExtensions
{
    /// <summary>
    /// Registers the <b>write-side</b> DbContext: change-tracking, the domain-event
    /// dispatch interceptor, retry-on-failure, snake_case naming, and the
    /// migrations assembly. Also wires the <see cref="CommitUnitOfWorkBehavior{TRequest,TResponse}"/>
    /// into the MediatR pipeline so every command commits exactly once, and the queue of cache
    /// entries that commit removes. A service registering a write model must also call
    /// <c>AddRedisCache</c>; without it the service fails to start.
    /// </summary>
    /// <typeparam name="TContext">A <see cref="WriteDbContext"/>-derived context.</typeparam>
    /// <param name="builder">The host application builder.</param>
    /// <param name="connectionName">
    /// The connection-string name (e.g. an Aspire resource name) for the primary
    /// (writable) database.
    /// </param>
    /// <param name="configureProvider">Optional extra Npgsql provider configuration.</param>
    public static IHostApplicationBuilder AddWriteDbContext<TContext>(
        this IHostApplicationBuilder builder,
        string connectionName,
        Action<NpgsqlDbContextOptionsBuilder>? configureProvider = null)
        where TContext : WriteDbContext
    {
        var connectionString = GetRequiredConnectionString(builder, connectionName);

        builder.Services.AddDomainEventDispatch();
        builder.Services.AddDbContext<TContext>((serviceProvider, options) =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(TContext).Assembly.FullName);
                npgsql.EnableRetryOnFailure();
                configureProvider?.Invoke(npgsql);
            });
            options.UseSnakeCaseNamingConvention();
            options.AddInterceptors(serviceProvider.GetRequiredService<DispatchDomainEventsInterceptor>());
        });

        // Expose the write context via the WriteDbContext base so the commit behavior
        // can inject it without knowing the concrete type, then commit each command once.
        builder.Services.AddScoped<WriteDbContext>(sp => sp.GetRequiredService<TContext>());
        builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(CommitUnitOfWorkBehavior<,>));

        // What the commit removes from the cache once a command is stored. The cache itself is
        // AddRedisCache's to register; the check below makes a missing one fail at startup.
        builder.Services.TryAddScoped<CacheInvalidationQueue>();
        builder.Services.TryAddScoped<ICacheInvalidation>(provider => provider.GetRequiredService<CacheInvalidationQueue>());
        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, CacheRegistrationCheck>());

        return builder;
    }

    /// <summary>
    /// Registers the <b>read-side</b> DbContext: no tracking, retry-on-failure, and
    /// snake_case naming. No domain-event interceptor and no commit behavior — the
    /// read context never writes.
    /// </summary>
    /// <typeparam name="TContext">A <see cref="ReadDbContext"/>-derived context.</typeparam>
    /// <param name="builder">The host application builder.</param>
    /// <param name="connectionName">
    /// The connection-string name for reads. May equal the write connection name
    /// today and be repointed at a replica later.
    /// </param>
    /// <param name="configureProvider">Optional extra Npgsql provider configuration.</param>
    public static IHostApplicationBuilder AddReadDbContext<TContext>(
        this IHostApplicationBuilder builder,
        string connectionName,
        Action<NpgsqlDbContextOptionsBuilder>? configureProvider = null)
        where TContext : ReadDbContext
    {
        var connectionString = GetRequiredConnectionString(builder, connectionName);

        builder.Services.AddDbContext<TContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.EnableRetryOnFailure();
                configureProvider?.Invoke(npgsql);
            });
            options.UseSnakeCaseNamingConvention();
            options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
        });

        return builder;
    }

    private static string GetRequiredConnectionString(IHostApplicationBuilder builder, string connectionName) =>
        builder.Configuration.GetConnectionString(connectionName)
        ?? throw new InvalidOperationException(
            $"Connection string '{connectionName}' was not found. " +
            "Ensure the database resource is referenced from the AppHost or the connection string is configured.");
}
