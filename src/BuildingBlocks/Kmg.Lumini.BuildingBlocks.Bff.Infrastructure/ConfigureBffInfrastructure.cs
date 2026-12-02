using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Kmg.Lumini.BuildingBlocks.Bff.Infrastructure;

/// <summary>
/// Wires the BFF layer's persistence: the <c>bff</c> schema's context, the session store, and
/// Data Protection keys kept in that same schema.
/// </summary>
public static class ConfigureBffInfrastructure
{
    /// <summary>The connection name every application's BFF reads its database from.</summary>
    public const string ConnectionName = "bff";

    public static IHostApplicationBuilder AddBffInfrastructure(this IHostApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString(ConnectionName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionName}' was not found. Reference the database resource from the "
                + "AppHost, or configure the connection string directly.");

        builder.Services.AddDbContext<BffDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(BffDbContext).Assembly.FullName);
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", BffSchema.Name);
                npgsql.EnableRetryOnFailure();
            });
            options.UseSnakeCaseNamingConvention();
        });

        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.AddScoped<ISessionStore, SessionStore>();

        // Nothing of the session depends on these keys any more; they stay for whatever in
        // ASP.NET Core asks for a protector. Kept in the database rather than on disk so what
        // one replica protects another can read, across deployments. Encrypting the keys at
        // rest is a deployment decision and is deliberately not made here.
        builder.Services.AddDataProtection()
            .PersistKeysToDbContext<BffDbContext>()
            .SetApplicationName("Kmg.Lumini");

        return builder;
    }

    /// <summary>
    /// Creates the schema if it is absent and applies any pending migrations.
    /// </summary>
    /// <remarks>
    /// The same shape - and the same caveat - as the Access service's: it runs in every
    /// replica, so it belongs in a dedicated migration service before this is scaled out.
    /// </remarks>
    public static async Task MigrateBffDatabaseAsync(this IHost app, CancellationToken cancellationToken = default)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<BffDbContext>();

        await context.Database.ExecuteSqlRawAsync(BffSchema.CreateIfNotExistsSql, cancellationToken);
        await context.Database.MigrateAsync(cancellationToken);
    }
}

/// <summary>
/// Design-time factory so <c>dotnet ef migrations</c> can build <see cref="BffDbContext"/>
/// without starting the host.
/// </summary>
public sealed class BffDbContextFactory : DesignTimeDbContextFactoryBase<BffDbContext>
{
    protected override string ConnectionName => ConfigureBffInfrastructure.ConnectionName;

    protected override BffDbContext Create(DbContextOptions<BffDbContext> options) => new(options);
}
