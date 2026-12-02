using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests.TestDoubles;

/// <summary>
/// Minimal <see cref="ILogger{T}"/> that records the level and formatted message of
/// each entry, so tests can assert on logging without mocking the generic
/// <see cref="ILogger.Log{TState}"/> overload.
/// </summary>
internal sealed class CapturingLogger<T> : ILogger<T>
{
    public List<(LogLevel Level, string Message)> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter) =>
        Entries.Add((logLevel, formatter(state, exception)));
}
