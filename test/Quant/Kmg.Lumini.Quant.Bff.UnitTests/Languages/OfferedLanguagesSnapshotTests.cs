using Kmg.Lumini.BuildingBlocks.Application.Applications;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.Quant.Bff.Languages;
using Kmg.Lumini.Quant.Web.Localisation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Kmg.Lumini.Quant.Bff.UnitTests.Languages;

// Quant serves with the cache away (spec Q-058, R8; DEC-441): the snapshot offers English until a
// read finds the application's context, then keeps the last list it read whatever happens next.
public sealed class OfferedLanguagesSnapshotTests
{
    private static readonly Guid Quant = new("a2000000-0000-0000-0000-000000000002");
    private static readonly string Key = ApplicationCacheKeys.Context(Quant);
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);
    private const string EnglishAndUkrainian = """{"languages":["en","uk"]}""";

    private sealed class RecordingLogger : ILogger<OfferedLanguagesSnapshot>
    {
        private readonly List<(LogLevel Level, string Message)> _entries = [];

        public IReadOnlyList<(LogLevel Level, string Message)> Entries
        {
            get { lock (_entries) { return [.. _entries]; } }
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            lock (_entries)
            {
                _entries.Add((logLevel, formatter(state, exception)));
            }
        }
    }

    // A reader whose answers the test scripts one read at a time, and that tells the test when a
    // read has been answered.
    private sealed class ScriptedReader : ICacheReader
    {
        private readonly Queue<Func<Task<ApplicationContext?>>> _answers = new();
        private Func<Task<ApplicationContext?>> _otherwise = () => Task.FromResult<ApplicationContext?>(null);
        private TaskCompletionSource _read = New();

        public int Reads { get; private set; }

        public Task NextRead => Volatile.Read(ref _read).Task;

        public ScriptedReader Then(Func<Task<ApplicationContext?>> answer)
        {
            _answers.Enqueue(answer);
            return this;
        }

        public ScriptedReader Then(string? settings) =>
            Then(() => Task.FromResult(settings is null ? null : new ApplicationContext(Quant, settings)));

        public ScriptedReader Otherwise(string? settings)
        {
            _otherwise = () => Task.FromResult(settings is null ? null : new ApplicationContext(Quant, settings));
            return this;
        }

        public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
        {
            key.ShouldBe(Key);
            Reads++;
            var answer = _answers.Count > 0 ? _answers.Dequeue() : _otherwise;
            try
            {
                return (T?)(object?)await answer();
            }
            finally
            {
                Interlocked.Exchange(ref _read, New()).TrySetResult();
            }
        }

        private static TaskCompletionSource New() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private static OfferedLanguagesSnapshot Snapshot(ICacheReader reader, TimeProvider time, ILogger<OfferedLanguagesSnapshot>? logger = null)
    {
        var services = new ServiceCollection().AddSingleton(reader).BuildServiceProvider();

        return new OfferedLanguagesSnapshot(
            services,
            Options.Create(new QuantBffOptions { ApplicationId = Quant }),
            time,
            logger ?? new RecordingLogger());
    }

    // Moves the fake clock on in small steps until the read shows up: the loop registers its
    // delay only after the previous read returns.
    private static async Task AdvanceUntil(FakeTimeProvider time, Task read, TimeSpan step)
    {
        var deadline = DateTime.UtcNow + Wait;
        while (!read.IsCompleted && DateTime.UtcNow < deadline)
        {
            time.Advance(step);
            await Task.WhenAny(read, Task.Delay(20));
        }

        await read.WaitAsync(Wait);
    }

    [Fact]
    public async Task StartAsync_EntryPresent_OffersParsedLanguagesBeforeServing()
    {
        var reader = new ScriptedReader().Otherwise(EnglishAndUkrainian);
        using var snapshot = Snapshot(reader, new FakeTimeProvider());

        await snapshot.StartAsync(CancellationToken.None);

        snapshot.Offered.ShouldBe([QuantLanguage.En, QuantLanguage.Uk]);
        await snapshot.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartAsync_ReaderSlowerThanTwoSeconds_OffersEnglishOnly()
    {
        var never = new TaskCompletionSource<ApplicationContext?>();
        var reader = new ScriptedReader().Then(() => never.Task);
        var time = new FakeTimeProvider();
        using var snapshot = Snapshot(reader, time);

        var start = snapshot.StartAsync(CancellationToken.None);
        await AdvanceUntil(time, start, TimeSpan.FromMilliseconds(500));

        time.GetUtcNow().ShouldBeLessThan(new FakeTimeProvider().GetUtcNow() + TimeSpan.FromSeconds(3));
        snapshot.Offered.ShouldBe([QuantLanguage.En]);
        await snapshot.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ExecuteAsync_NeverRead_RetriesEveryFiveSeconds()
    {
        var reader = new ScriptedReader().Then((string?)null).Then((string?)null).Otherwise(EnglishAndUkrainian);
        var time = new FakeTimeProvider();
        using var snapshot = Snapshot(reader, time);

        await snapshot.StartAsync(CancellationToken.None);
        var started = time.GetUtcNow();
        var second = reader.NextRead;
        await AdvanceUntil(time, second, TimeSpan.FromSeconds(1));
        var third = reader.NextRead;
        await AdvanceUntil(time, third, TimeSpan.FromSeconds(1));

        await Task.Delay(50, TestContext.Current.CancellationToken);

        // Two retries five seconds apart; a step may land after a delay is registered.
        (time.GetUtcNow() - started).ShouldBeInRange(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(12));
        snapshot.Offered.ShouldBe([QuantLanguage.En, QuantLanguage.Uk]);
        await snapshot.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ExecuteAsync_AfterFirstSuccess_ReadsEveryThirtySeconds()
    {
        var reader = new ScriptedReader().Otherwise(EnglishAndUkrainian);
        var time = new FakeTimeProvider();
        using var snapshot = Snapshot(reader, time);

        await snapshot.StartAsync(CancellationToken.None);
        var started = time.GetUtcNow();
        var second = reader.NextRead;
        await AdvanceUntil(time, second, TimeSpan.FromSeconds(1));

        (time.GetUtcNow() - started).ShouldBeInRange(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(31));
        reader.Reads.ShouldBe(2);
        await snapshot.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ExecuteAsync_EntryRemovedAfterSuccess_KeepsLastList()
    {
        var reader = new ScriptedReader().Then(EnglishAndUkrainian).Otherwise(null);
        var time = new FakeTimeProvider();
        using var snapshot = Snapshot(reader, time);

        await snapshot.StartAsync(CancellationToken.None);
        var second = reader.NextRead;
        await AdvanceUntil(time, second, TimeSpan.FromSeconds(5));

        snapshot.Offered.ShouldBe([QuantLanguage.En, QuantLanguage.Uk]);
        await snapshot.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ExecuteAsync_ReaderThrowsAfterSuccess_KeepsLastList()
    {
        var reader = new ScriptedReader()
            .Then(EnglishAndUkrainian)
            .Then(() => Task.FromException<ApplicationContext?>(new InvalidOperationException("cache away")));
        var time = new FakeTimeProvider();
        var logger = new RecordingLogger();
        using var snapshot = Snapshot(reader, time, logger);

        await snapshot.StartAsync(CancellationToken.None);
        var second = reader.NextRead;
        await AdvanceUntil(time, second, TimeSpan.FromSeconds(5));
        await Task.Delay(50, TestContext.Current.CancellationToken);

        snapshot.Offered.ShouldBe([QuantLanguage.En, QuantLanguage.Uk]);
        logger.Entries.ShouldContain(entry => entry.Level == LogLevel.Warning && entry.Message.Contains(Key));
        await snapshot.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ExecuteAsync_EntryWithoutLanguages_OffersEnglishOnly()
    {
        var reader = new ScriptedReader().Then(EnglishAndUkrainian).Otherwise("""{"theme":"dark"}""");
        var time = new FakeTimeProvider();
        using var snapshot = Snapshot(reader, time);

        await snapshot.StartAsync(CancellationToken.None);
        var second = reader.NextRead;
        await AdvanceUntil(time, second, TimeSpan.FromSeconds(5));
        await Task.Delay(50, TestContext.Current.CancellationToken);

        snapshot.Offered.ShouldBe([QuantLanguage.En]);
        await snapshot.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ExecuteAsync_SameSettingsTwice_LogsUnknownCodeOnce()
    {
        var reader = new ScriptedReader().Otherwise("""{"languages":["en","fr"]}""");
        var time = new FakeTimeProvider();
        var logger = new RecordingLogger();
        using var snapshot = Snapshot(reader, time, logger);

        await snapshot.StartAsync(CancellationToken.None);
        var second = reader.NextRead;
        await AdvanceUntil(time, second, TimeSpan.FromSeconds(5));
        await Task.Delay(50, TestContext.Current.CancellationToken);

        reader.Reads.ShouldBe(2);
        logger.Entries.Count(entry => entry.Message.Contains("fr")).ShouldBe(1);
        await snapshot.StopAsync(CancellationToken.None);
    }
}
