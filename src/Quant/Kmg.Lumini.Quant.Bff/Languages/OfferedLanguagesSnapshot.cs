using Kmg.Lumini.BuildingBlocks.Application.Applications;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.Quant.Web.Localisation;
using Microsoft.Extensions.Options;

namespace Kmg.Lumini.Quant.Bff.Languages;

/// <summary>
/// The languages Quant offers, as last read from its application's context in the shared cache
/// (spec Q-058, R8; DEC-441). A request reads the held list and never touches the cache.
/// </summary>
/// <remarks>
/// <para>
/// The first read runs in <see cref="StartAsync"/>, bounded by <see cref="ReadBound"/>, so it is done
/// before the server listens. Until a read has found an entry it offers English only and reads
/// again every <see cref="RetryInterval"/>; after that, every <see cref="ReadInterval"/>.
/// </para>
/// <para>
/// A read that finds no entry, throws or runs past the bound keeps the last list: a cache that
/// restarted empty or is away does not take the languages away. Access writes the entry back
/// within a minute (its refresh).
/// </para>
/// </remarks>
public sealed class OfferedLanguagesSnapshot(
    IServiceProvider services,
    IOptions<QuantBffOptions> options,
    TimeProvider time,
    ILogger<OfferedLanguagesSnapshot> logger) : BackgroundService, IOfferedLanguages
{
    /// <summary>How long one read may take.</summary>
    public static readonly TimeSpan ReadBound = TimeSpan.FromSeconds(2);

    /// <summary>How often it reads until a read has found an entry.</summary>
    public static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(5);

    /// <summary>How often it reads once a read has found an entry.</summary>
    public static readonly TimeSpan ReadInterval = TimeSpan.FromSeconds(30);

    private volatile IReadOnlyList<QuantLanguage> _offered = [QuantLanguage.En];
    private bool _found;
    private string? _lastSettings;

    public IReadOnlyList<QuantLanguage> Offered => _offered;

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        await ReadAsync(cancellationToken);
        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(_found ? ReadInterval : RetryInterval, time, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            await ReadAsync(stoppingToken);
        }
    }

    private async Task ReadAsync(CancellationToken cancellationToken)
    {
        var key = ApplicationCacheKeys.Context(options.Value.ApplicationId);

        ApplicationContext? context;
        try
        {
            // The reader is resolved inside the bounded read: its first resolve connects to the
            // cache synchronously, for longer than the bound when the cache is away.
            context = await Task
                .Run(() => services.GetRequiredService<ICacheReader>().GetAsync<ApplicationContext>(key, cancellationToken), cancellationToken)
                .WaitAsync(ReadBound, time, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "The application context {CacheKey} could not be read; Quant keeps the languages it offers.", key);
            return;
        }

        if (context is null)
        {
            logger.LogWarning("The application context {CacheKey} is not in the cache; Quant keeps the languages it offers.", key);
            return;
        }

        var parse = QuantLanguagesParser.Parse(context.Settings);
        _offered = parse.Offered;
        _found = true;

        // Once per settings change, not on every read of the same settings.
        if (parse.Ignored.Count > 0 && !string.Equals(context.Settings, _lastSettings, StringComparison.Ordinal))
        {
            logger.LogWarning(
                "The Quant application's settings list languages Quant does not have, ignored: {Ignored}.",
                string.Join(", ", parse.Ignored));
        }

        _lastSettings = context.Settings;
    }
}
