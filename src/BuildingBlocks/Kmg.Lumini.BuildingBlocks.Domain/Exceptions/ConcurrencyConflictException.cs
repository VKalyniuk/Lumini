namespace Kmg.Lumini.BuildingBlocks.Domain.Exceptions;

/// <summary>
/// Somebody else changed the same thing between this request reading it and committing it,
/// and the commit lost. Expected under optimistic concurrency, and the caller can act on it
/// by reloading and trying again, so it is answered as a conflict with its message.
/// </summary>
/// <remarks>
/// Raised by the unit of work, not by an aggregate: an aggregate only ever sees its own
/// copy, and the race is visible only at the moment the database refuses the write.
/// </remarks>
public sealed class ConcurrencyConflictException(string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    /// <summary>What a caller is told when their change lost a race.</summary>
    public const string DefaultMessage =
        "It was changed by somebody else at the same time; reload and try again.";

    public ConcurrencyConflictException(Exception innerException)
        : this(DefaultMessage, innerException)
    {
    }
}
