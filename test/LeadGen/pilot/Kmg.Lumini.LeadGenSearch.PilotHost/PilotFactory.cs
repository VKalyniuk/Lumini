using System.Net;
using System.Reflection;
using System.Text.Json;
using Kmg.Lumini.LeadGenSearch.Api;
using Kmg.Lumini.LeadGenSearch.Application.Searches;
using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Kmg.Lumini.LeadGenSearch.PilotHost;

/// <summary>Creates the pilot host over the production service's actual entry point.</summary>
internal static class PilotFactory
{
    /// <summary>The file whose presence marks the production content root.</summary>
    private const string ContentRootMarker = "appsettings.json";

    /// <summary>The map of referenced web projects to their directories that the MVC testing build writes.</summary>
    private const string TestManifest = "MvcTestingAppManifest.json";

    /// <summary>
    /// A <see cref="PilotFactory{TEntryPoint}"/> of the LeadGenSearch service's top-level
    /// <c>Program</c>, found as its assembly's entry point because the type is internal.
    /// </summary>
    /// <exception cref="InvalidOperationException">The entry point or the production content root cannot be found.</exception>
    public static IPilotHost Create(PilotHostSettings settings)
    {
        var apiAssembly = typeof(ConfigureApi).Assembly;
        var entryPoint = apiAssembly.EntryPoint?.DeclaringType
            ?? throw new InvalidOperationException($"{apiAssembly.GetName().Name} has no entry point.");

        var factoryType = typeof(PilotFactory<>).MakeGenericType(entryPoint);
        return (IPilotHost)Activator.CreateInstance(factoryType, settings, ContentRootOf(apiAssembly))!;
    }

    /// <summary>
    /// The production project's directory, as the MVC testing build recorded it for
    /// <paramref name="apiAssembly"/> in <see cref="TestManifest"/>; it holds the service's own
    /// <c>appsettings.json</c>.
    /// </summary>
    private static string ContentRootOf(Assembly apiAssembly)
    {
        var manifestPath = Path.Combine(AppContext.BaseDirectory, TestManifest);
        string? contentRoot = null;
        if (File.Exists(manifestPath))
        {
            var manifest = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(manifestPath));
            manifest?.TryGetValue(apiAssembly.FullName!, out contentRoot);
        }

        if (string.IsNullOrEmpty(contentRoot)
            || !Path.IsPathFullyQualified(contentRoot)
            || !File.Exists(Path.Combine(contentRoot, ContentRootMarker)))
        {
            throw new InvalidOperationException(
                $"The production content root of {apiAssembly.GetName().Name} was not recorded by the build or has no {ContentRootMarker}.");
        }

        return Path.GetFullPath(contentRoot);
    }
}

/// <summary>
/// The production LeadGenSearch service under <see cref="WebApplicationFactory{TEntryPoint}"/>, on
/// Kestrel at a loopback port, in the <see cref="PilotHostSettings.EnvironmentName"/> environment and
/// the production content root, with only its external source ports replaced (spec LG-020, Contracts).
/// </summary>
/// <remarks>
/// Its middleware, registrations, migrations and configuration are the entry assembly's own; nothing
/// is copied from it and no production switch selects the scripted ports. Constructed only through
/// <see cref="PilotFactory.Create"/>, by reflection, so its constructor is public.
/// </remarks>
internal sealed class PilotFactory<TEntryPoint> : WebApplicationFactory<TEntryPoint>, IPilotHost
    where TEntryPoint : class
{
    private readonly PilotHostSettings settings;

    private readonly string contentRoot;

    private readonly PilotCallObserver observer;

    public PilotFactory(PilotHostSettings settings, string contentRoot)
    {
        this.settings = settings;
        this.contentRoot = contentRoot;
        observer = new PilotCallObserver(settings.PhaseRun);

        // Before the factory initializes, or it would serve on an in-memory TestServer the BFF
        // cannot reach.
        UseKestrel(options => options.Listen(IPAddress.Loopback, settings.Port));
    }

    public Uri Address => settings.Address;

    public void Start()
    {
        StartServer();
        VerifyComposition(Services);

        // Only a service that checked out gets a summary, so the runner never reads one of another composition.
        observer.Publish();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder
            .UseEnvironment(PilotHostSettings.EnvironmentName)
            .UseContentRoot(contentRoot)
            .ConfigureTestServices(services =>
            {
                PilotServices.ReplaceExternalSourcePorts(services, observer);
                FixClock(services);
            });
    }

    /// <summary>
    /// In a boundary phase (spec LG-038, Contracts, *Phases and fixed clock*), the service's clock is
    /// fixed at the phase's instant, while token validation keeps the real clock: the BFF mints the
    /// service token now, and a fixed instant would make it not yet, or no longer, valid.
    /// </summary>
    private void FixClock(IServiceCollection services)
    {
        if (settings.PhaseRun?.Phase.FixedInstant is not { } instant)
        {
            return;
        }

        services.RemoveAll<TimeProvider>();
        services.AddSingleton<TimeProvider>(new FixedUtcClock(instant));
        services.PostConfigureAll<JwtBearerOptions>(options => options.TimeProvider = TimeProvider.System);
    }

    private void VerifyComposition(IServiceProvider services)
    {
        var environment = services.GetRequiredService<IHostEnvironment>();
        if (!string.Equals(environment.EnvironmentName, PilotHostSettings.EnvironmentName, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"The service runs in '{environment.EnvironmentName}', not {PilotHostSettings.EnvironmentName}.");
        }

        if (!string.Equals(
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(environment.ContentRootPath)),
                Path.TrimEndingDirectorySeparator(contentRoot),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The service did not start in the production content root.");
        }

        RequireOnly<IBusinessSource, ScriptedBusinessSource>(services);
        RequireOnly<IWebsiteSocialDiscovery, ScriptedWebsiteSocialDiscovery>(services);

        PilotScenarioConfiguration.Verify(
            settings.Scenario,
            services.GetRequiredService<SourceUsageOptions>(),
            services.GetRequiredService<SocialDiscoveryOptions>());

        // A phase's allowances, and the one observer the scripted source reports to.
        if (settings.PhaseRun is { } phaseRun)
        {
            PilotPhases.Verify(phaseRun.Phase, services.GetRequiredService<SearchOptions>());
        }

        VerifyClock(services, settings.PhaseRun?.Phase.FixedInstant);

        var observers = services.GetServices<PilotCallObserver>().ToList();
        if (observers.Count != 1 || !ReferenceEquals(observers[0], observer))
        {
            throw new InvalidOperationException($"{nameof(PilotCallObserver)} must resolve to this host's observer alone.");
        }
    }

    /// <summary>
    /// The service's clock is a <see cref="FixedUtcClock"/> at <paramref name="instant"/> exactly when
    /// the phase fixes one, and then the bearer scheme validates tokens on the real clock.
    /// </summary>
    private static void VerifyClock(IServiceProvider services, DateTimeOffset? instant)
    {
        var clocks = services.GetServices<TimeProvider>().ToList();
        if (instant is null)
        {
            if (clocks.Any(clock => clock is FixedUtcClock))
            {
                throw new InvalidOperationException($"The service's clock is a {nameof(FixedUtcClock)} in a run that fixes none.");
            }

            return;
        }

        if (clocks.Count != 1 || clocks[0] is not FixedUtcClock fixedClock || fixedClock.Instant != instant.Value.ToUniversalTime())
        {
            throw new InvalidOperationException($"{nameof(TimeProvider)} must resolve to one {nameof(FixedUtcClock)} at the phase's instant.");
        }

        var bearer = services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);
        if (!ReferenceEquals(bearer.TimeProvider, TimeProvider.System))
        {
            throw new InvalidOperationException("The bearer scheme does not validate tokens on the real clock.");
        }
    }

    private static void RequireOnly<TPort, TScripted>(IServiceProvider services)
        where TPort : class
    {
        var registered = services.GetServices<TPort>().ToList();
        if (registered.Count != 1 || registered[0] is not TScripted)
        {
            throw new InvalidOperationException(
                $"{typeof(TPort).Name} must resolve to {typeof(TScripted).Name} alone.");
        }
    }
}
