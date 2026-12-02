using Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Application.Applications;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Invitations;
using Kmg.Lumini.Access.Application.PasswordResets;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Application.Roles;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Infrastructure.Applications;
using Kmg.Lumini.Access.Infrastructure.Database;
using Kmg.Lumini.Access.Infrastructure.Domain;
using Kmg.Lumini.Access.Infrastructure.Domain.Applications;
using Kmg.Lumini.Access.Infrastructure.Domain.Organizations;
using Kmg.Lumini.Access.Infrastructure.Domain.Roles;
using Kmg.Lumini.Access.Infrastructure.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Kmg.Lumini.Access.Domain.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.Access.Infrastructure;

public static class ConfigureInfrastructure
{
    /// <summary>
    /// Wires the Access service's persistence: the write and read DbContexts, the
    /// read context's query surface, the repositories, the password hasher, and the
    /// outbox that publishes its integration messages. Both
    /// contexts bind to the <c>access</c> connection (the same physical database for
    /// now); the read side can be repointed at a replica later without code changes.
    /// </summary>
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.AddWriteDbContext<AccessWriteDbContext>(
            "access",
            npgsql => npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, AccessSchema.Name));
        builder.AddReadDbContext<AccessReadDbContext>("access");
        builder.AddRedisCache("cache");

        // Access reports what it changes to the other services, through an outbox in its schema.
        builder.AddMessagingPublisher();

        builder.Services.AddScoped<IUserRepository, UserRepository>();
        builder.Services.AddScoped<ILocalCredentialRepository, LocalCredentialRepository>();
        builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
        builder.Services.AddScoped<IInvitationRepository, InvitationRepository>();
        builder.Services.AddSingleton<IInvitationTokens, InvitationTokens>();
        builder.Services.AddScoped<IPasswordResetRepository, PasswordResetRepository>();
        builder.Services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        builder.Services.AddScoped<IApplicationRepository, ApplicationRepository>();
        builder.Services.AddScoped<IRoleRepository, RoleRepository>();
        builder.Services.AddScoped<IReadDb>(sp => sp.GetRequiredService<AccessReadDbContext>());

        // Keeps every application's context in the shared cache, for frontends that only read it (spec Q-058).
        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.AddHostedService<ApplicationContextRefreshService>();

        return builder;
    }

    /// <summary>
    /// Applies any pending write-side EF Core migrations at startup.
    /// </summary>
    /// <remarks>
    /// TODO: This is the simplest option, not the production one. It runs inside the
    /// API process on every instance, so it races when the service is scaled to more
    /// than one replica and couples app startup to schema management. Replace with a
    /// dedicated Aspire MigrationService (a one-shot worker that migrates, then exits,
    /// which other services <c>WaitForCompletion</c> on) before running multiple
    /// instances / in production.
    /// </remarks>
    public static async Task MigrateDatabaseAsync(this IHost app, CancellationToken cancellationToken = default)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AccessWriteDbContext>();

        await dbContext.Database.ExecuteSqlRawAsync(AccessSchema.CreateIfNotExistsSql, cancellationToken);
        await dbContext.Database.MigrateAsync(cancellationToken);
    }

    /// <summary>
    /// Gives the seeded administrator the password (and optionally the address) configured
    /// under <c>PlatformAdministrator</c>, but only while it has no usable password of its
    /// own.
    /// </summary>
    /// <remarks>
    /// Runs after <see cref="MigrateDatabaseAsync"/> and inherits its caveat: it is in the
    /// API process, so several replicas run it at once. That is harmless here - the write is
    /// conditional and idempotent, and two instances setting the same configured password
    /// reach the same state - but it belongs in the same migration service when that exists.
    /// </remarks>
    public static async Task SeedAdministratorAsync(this IHost app, CancellationToken cancellationToken = default)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;

        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Kmg.Lumini.Access.AdministratorSeed");
        var configuration = services.GetRequiredService<IConfiguration>().GetSection("PlatformAdministrator");
        var context = services.GetRequiredService<AccessWriteDbContext>();

        var credential = await context.Set<LocalCredential>()
            .FirstOrDefaultAsync(row => row.Id == User.PlatformAdministratorId, cancellationToken);

        if (credential is null)
        {
            logger.LogWarning(
                "The seeded administrator has no credential row; nobody can sign in as the administrator.");
            return;
        }

        var password = configuration["Password"];

        switch (AdministratorSeed.Decide(credential.HasUsablePassword, password))
        {
            case AdministratorSeedAction.None:
                return;

            case AdministratorSeedAction.MissingConfiguration:
                logger.LogWarning(
                    "No PlatformAdministrator:Password is configured and the seeded administrator has no password, "
                    + "so nobody can sign in. Configure one and restart.");
                return;
        }

        credential.SetPassword(services.GetRequiredService<IPasswordHasher>().Hash(password!));

        // The address is replaced under the same condition as the password, so a deployment
        // that configures a real one gets it, and a later change by its owner is never undone
        // by a restart.
        var email = configuration["Email"];
        if (!string.IsNullOrWhiteSpace(email))
        {
            var administrator = await context.Users
                .FirstOrDefaultAsync(row => row.Id == User.PlatformAdministratorId, cancellationToken);

            administrator?.ChangeEmail(email);
        }

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Applied the configured password to the seeded administrator; it must be changed at first sign-in.");
    }
}
