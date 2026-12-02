namespace Kmg.Lumini.BuildingBlocks.Application.Caching;

/// <summary>
/// Queues cache entries a change makes stale, to be removed - or replaced - once that change is
/// stored.
/// </summary>
/// <remarks>
/// <para>
/// Domain-event handlers call this while the unit of work is saving, which is before the
/// transaction commits. Removing an entry there would let a request refill it from the old
/// rows before the commit lands; queuing it and removing it after the commit closes that gap
/// for everything but a request racing the commit itself.
/// </para>
/// <para>
/// A command that fails to commit removes nothing: its change never happened. A removal that
/// fails after a successful commit is logged and does not fail the command; the entry then
/// lives until its own lifetime ends.
/// </para>
/// <para>
/// A replace is for an entry no reader can refill on a miss, such as an application's context,
/// which its frontend reads but never rebuilds (spec Q-058): removing it would leave the reader
/// with nothing. It is written after the commit like a removal, and fails the same way. One key
/// holds one pending operation; the last one queued wins.
/// </para>
/// </remarks>
public interface ICacheInvalidation
{
    /// <summary>Queues <paramref name="key"/> for removal after the current command commits.</summary>
    void Remove(string key);

    /// <summary>
    /// Queues <paramref name="value"/> to be written under <paramref name="key"/> after the
    /// current command commits, for <paramref name="lifetime"/> (<c>null</c>: until removed).
    /// </summary>
    void Replace<T>(string key, T value, TimeSpan? lifetime);
}
