using Kmg.Lumini.Access.Sdk.Gate;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.LeadGenSearch.Application.Businesses;
using Kmg.Lumini.LeadGenSearch.Application.Database;
using Kmg.Lumini.LeadGenSearch.Application.Leads;
using Kmg.Lumini.LeadGenSearch.Application.Searches;
using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using Kmg.Lumini.LeadGenSearch.Infrastructure.Database;
using Kmg.Lumini.LeadGenSearch.Infrastructure.Domain;
using Kmg.Lumini.LeadGenSearch.Infrastructure.Domain.Businesses;
using Kmg.Lumini.LeadGenSearch.Infrastructure.Domain.Leads;
using Kmg.Lumini.LeadGenSearch.Infrastructure.Domain.Searches;
using Kmg.Lumini.LeadGenSearch.Infrastructure.Quota;
using Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Infrastructure.Sources;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Metrics;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure;

public static class ConfigureInfrastructure
{
    /// <summary>
    /// Where LeadGenSearch reaches the Access service: its AppHost resource name, which service
    /// discovery resolves - the AppHost's reference locally, <c>Services__accessapi__http__0</c> in k3s.
    /// </summary>
    public const string AccessAddress = "http://accessapi";

    /// <summary>
    /// Wires the LeadGenSearch service's infrastructure: the write and read contexts over the
    /// <c>leadgensearch</c> connection and schema, the read context's query surface, the shared
    /// cache, the consumer of the <c>leadgensearch</c> queue, the repositories of searches, business
    /// identities and leads, the usage counters, the gate's Access-backed sources, and Google Places
    /// as the search's source (specs LG-005 and LG-008), and social profile discovery, off by
    /// default (spec LG-014).
    /// </summary>
    /// <remarks>
    /// The Places client has no resilience handler: a retried request would be billed twice. A
    /// missing <c>Places:ApiKey</c> does not stop startup; it is warned about, and every search
    /// then fails as its source being unavailable. An invalid <c>Places:MaxResponseBytes</c> does stop
    /// startup, with a message that names the setting and not its value (spec LG-022). The client's
    /// Timeout bounds the headers only; the adapter's own deadline, on the registered
    /// <see cref="TimeProvider"/>, covers the body too.
    /// </remarks>
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.AddWriteDbContext<LeadGenSearchWriteDbContext>(
            "leadgensearch",
            npgsql => npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, LeadGenSearchSchema.Name));
        builder.AddReadDbContext<LeadGenSearchReadDbContext>("leadgensearch");
        builder.AddRedisCache("cache");

        // LeadGenSearch hears what other services report, on a queue of its own, each message once.
        builder.AddMessagingConsumer("leadgensearch");

        var services = builder.Services;
        services.AddScoped<ISearchRepository, SearchRepository>();
        services.AddScoped<IBusinessIdentityRepository, BusinessIdentityRepository>();
        services.AddScoped<ILeadRepository, LeadRepository>();
        services.AddScoped<IReadDb>(sp => sp.GetRequiredService<LeadGenSearchReadDbContext>());
        services.AddScoped<ISearchQuota, EfSearchQuota>();
        services.AddScoped<ISearchAllowanceReader, EfSearchAllowanceReader>();

        // The gate's two sources, for a cache miss: Access owns users, roles and the
        // organization tree, so LeadGenSearch asks it, and Access writes the cache while answering.
        services.AddAccessGateSources(AccessAddress);

        var places = PlacesOptions.Read(builder.Configuration);
        services.AddSingleton(places);
        services.TryAddSingleton(TimeProvider.System);
        services.AddHostedService<PlacesApiKeyCheck>();

        var placesClient = services.AddHttpClient<IBusinessSource, GooglePlacesTextSearch>(
            GooglePlacesTextSearch.HttpClientName,
            client =>
            {
                client.BaseAddress = places.BaseAddress;
                client.Timeout = places.RequestTimeout;
            });

#pragma warning disable EXTEXP0001 // Experimental: the one way to take off the handler ServiceDefaults adds to every client.
        placesClient.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

        AddSocialDiscovery(builder);

        return builder;
    }

    /// <summary>
    /// Wires social profile discovery (spec LG-014): its options, read and validated once, this
    /// instance's admission, and the anonymous website client behind <see cref="IWebsiteSocialDiscovery"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Off by default: <c>SocialDiscovery:Enabled</c> is false and <c>SocialDiscovery:AllowedOrigins</c>
    /// is empty, so nothing is fetched. An operator adds an exact canonical origin, such as
    /// <c>https://example.com</c>, only after recording that its site permits automated access and
    /// that the originating provider's terms permit using its website data. Before enabling, the
    /// deployment's egress is checked on its own network: real DNS and TLS to an allowed origin, and
    /// denial of internal, loopback and metadata addresses, with
    /// <c>SocialDiscovery:InternalNetworks</c> naming the deployment's own ranges. Admission is per
    /// instance, so replicas multiply its bounds.
    /// </para>
    /// <para>
    /// The website client has no resilience handler - a request is never retried - and no
    /// HttpClientFactory logging, which would write the request URL. Its primary handler is
    /// <see cref="SafeWebsiteHttpClient.CreateHandler"/>'s; its timeout is the discovery deadline.
    /// Its HTTP metrics go to <see cref="UnexportedMeterFactory"/>'s meter, which is not exported,
    /// and no DNS lookup exports its host (spec LG-041).
    /// </para>
    /// </remarks>
    private static void AddSocialDiscovery(IHostApplicationBuilder builder)
    {
        var options = SocialDiscoveryOptions.Read(builder.Configuration);
        var services = builder.Services;

        services.AddSingleton(options);
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ISocialDiscoveryAdmission, SocialDiscoveryAdmission>();
        services.AddSingleton<IWebsiteAddressResolver, DnsWebsiteAddressResolver>();
        services.AddSingleton<IWebsiteConnector, SocketWebsiteConnector>();
        services.AddSingleton<PublicAddressPolicy>();
        services.AddSingleton<UnexportedMeterFactory>();
        services.AddTransient<IWebsiteSocialDiscovery, WebsiteSocialDiscovery>();

        // A lookup's host is not exported; the View is service-wide (spec LG-041, rule 2).
        services.ConfigureOpenTelemetryMeterProvider(metrics => metrics.AddView(SocialDiscoveryTelemetry.DnsLookupView));

        var websiteClient = services
            .AddHttpClient<SafeWebsiteHttpClient>(
                SafeWebsiteHttpClient.HttpClientName,
                client => client.Timeout = options.Timeout)
            .ConfigurePrimaryHttpMessageHandler(sp => SafeWebsiteHttpClient.CreateHandler(
                sp.GetRequiredService<IWebsiteAddressResolver>(),
                sp.GetRequiredService<IWebsiteConnector>(),
                sp.GetRequiredService<PublicAddressPolicy>(),
                options,
                sp.GetRequiredService<UnexportedMeterFactory>()))
            .RemoveAllLoggers();

#pragma warning disable EXTEXP0001 // Experimental: the one way to take off the handler ServiceDefaults adds to every client.
        websiteClient.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
    }

    /// <summary>
    /// Creates the <c>leadgensearch</c> schema and applies pending write-side migrations at startup.
    /// </summary>
    /// <remarks>
    /// Same caveat as Access's and Customer's: it runs in every replica, so it belongs in a dedicated
    /// migration service before this is scaled out.
    /// </remarks>
    public static async Task MigrateDatabaseAsync(this IHost app, CancellationToken cancellationToken = default)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LeadGenSearchWriteDbContext>();

        await dbContext.Database.ExecuteSqlRawAsync(LeadGenSearchSchema.CreateIfNotExistsSql, cancellationToken);
        await dbContext.Database.MigrateAsync(cancellationToken);
    }
}
