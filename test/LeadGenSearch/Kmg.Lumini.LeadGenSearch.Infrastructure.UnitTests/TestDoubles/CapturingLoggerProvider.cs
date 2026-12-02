using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.TestDoubles;

/// <summary>
/// A logger provider that records every entry, from any category - its level, event, formatted
/// message, structured state, the scopes open when it was logged and the exception attached - so
/// tests can assert on logging without mocking the generic <see cref="ILogger.Log{TState}"/>
/// overload. Also usable as a single <see cref="ILogger{T}"/>.
/// </summary>
internal sealed class CapturingLoggerProvider : ILoggerProvider
{
    private readonly List<object?> _openScopes = [];

    public List<Entry> Entries { get; } = [];

    /// <summary>Every scope ever begun, open or closed, in order.</summary>
    public List<object?> Scopes { get; } = [];

    public ILogger CreateLogger(string categoryName) => new Logger<object>(this);

    public ILogger<T> CreateLogger<T>() => new Logger<T>(this);

    public void Dispose()
    {
    }

    /// <summary>One logged entry; <see cref="State"/> holds the structured values, the template included as <c>{OriginalFormat}</c>.</summary>
    public sealed record Entry(
        LogLevel Level,
        EventId EventId,
        string Message,
        IReadOnlyList<KeyValuePair<string, object?>> State,
        IReadOnlyList<object?> Scopes,
        Exception? Exception)
    {
        /// <summary>The template the entry was logged with, or null when its state has none.</summary>
        public string? Template => State.FirstOrDefault(pair => pair.Key == "{OriginalFormat}").Value as string;

        public void Deconstruct(out LogLevel level, out string message)
        {
            level = Level;
            message = Message;
        }
    }

    private sealed class Logger<T>(CapturingLoggerProvider provider) : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            lock (provider.Entries)
            {
                provider._openScopes.Add(state);
                provider.Scopes.Add(state);
            }

            return new Scope(provider, state);
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var values = state is IEnumerable<KeyValuePair<string, object?>> pairs ? pairs.ToList() : [];

            lock (provider.Entries)
            {
                provider.Entries.Add(new Entry(logLevel, eventId, formatter(state, exception), values, provider._openScopes.ToList(), exception));
            }
        }
    }

    private sealed class Scope(CapturingLoggerProvider provider, object state) : IDisposable
    {
        public void Dispose()
        {
            lock (provider.Entries)
            {
                provider._openScopes.Remove(state);
            }
        }
    }
}
