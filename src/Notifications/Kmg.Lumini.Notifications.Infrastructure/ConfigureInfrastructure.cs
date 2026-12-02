using Kmg.Lumini.Access.Sdk.Gate;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Notifications.Application.Database;
using Kmg.Lumini.Notifications.Application.EmailTemplates;
using Kmg.Lumini.Notifications.Application.Emails;
using Kmg.Lumini.Notifications.Infrastructure.Database;
using Kmg.Lumini.Notifications.Infrastructure.Domain;
using Kmg.Lumini.Notifications.Infrastructure.Domain.Emails;
using Kmg.Lumini.Notifications.Infrastructure.Domain.Templates;
using Kmg.Lumini.Notifications.Infrastructure.Emails;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Kmg.Lumini.Notifications.Infrastructure;

public static class ConfigureInfrastructure
{
    /// <summary>
    /// Where Notifications reaches the Access service: its AppHost resource name, which service
    /// discovery resolves - the AppHost's reference locally, <c>Services__accessapi__http__0</c> in k3s.
    /// </summary>
    public const string AccessAddress = "http://accessapi";

    /// <summary>
    /// Wires the Notifications service's infrastructure: the write and read contexts over the
    /// <c>notifications</c> connection and schema, the read context's query surface, the shared
    /// cache, the consumer of the <c>notifications</c> queue, the email templates' repository, the
    /// gate's Access-backed sources, and the email delivery - its repository, its store, the SMTP
    /// sender and the relay that sends what handlers record.
    /// </summary>
    /// <remarks>
    /// The gate reads the caller's context and organization ancestries from the shared cache, whose
    /// schema Access applies, and on a miss asks Access with the token the request arrived with
    /// (spec 026); so the service starts after Access. It queues no invalidation: Access, which
    /// owns the authorization data, is the cache's one writer. <c>Email:From</c> is read here, so
    /// a service without one fails at startup.
    /// </remarks>
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.AddWriteDbContext<NotificationsWriteDbContext>(
            "notifications",
            npgsql => npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, NotificationsSchema.Name));
        builder.AddReadDbContext<NotificationsReadDbContext>("notifications");
        builder.AddRedisCache("cache");

        // Notifications hears what other services report, on a queue of its own, each message once.
        builder.AddMessagingConsumer("notifications");

        var services = builder.Services;
        services.AddSingleton(SmtpOptions.Read(builder.Configuration));
        services.AddSingleton(EmailOptions.Read(builder.Configuration));
        services.TryAddSingleton(TimeProvider.System);

        // The gate's two sources, for a cache miss: Access owns users, roles and the
        // organization tree, so Notifications asks it, and Access writes the cache while answering.
        services.AddAccessGateSources(AccessAddress);

        services.AddScoped<IEmailTemplateRepository, EmailTemplateRepository>();
        services.AddScoped<IReadDb>(sp => sp.GetRequiredService<NotificationsReadDbContext>());
        services.AddScoped<IEmailDeliveryRepository, EmailDeliveryRepository>();
        services.AddScoped<IEmailDeliveryStore, EfEmailDeliveryStore>();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddScoped<EmailDeliveryRelay>();
        services.AddHostedService<EmailDeliveryRelayService>();

        return builder;
    }

    /// <summary>
    /// Creates the <c>notifications</c> schema and applies pending write-side migrations at startup.
    /// </summary>
    /// <remarks>
    /// Same caveat as Access's and Customer's: it runs in every replica, so it belongs in a dedicated
    /// migration service before this is scaled out.
    /// </remarks>
    public static async Task MigrateDatabaseAsync(this IHost app, CancellationToken cancellationToken = default)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NotificationsWriteDbContext>();

        await dbContext.Database.ExecuteSqlRawAsync(NotificationsSchema.CreateIfNotExistsSql, cancellationToken);
        await dbContext.Database.MigrateAsync(cancellationToken);
    }
}
