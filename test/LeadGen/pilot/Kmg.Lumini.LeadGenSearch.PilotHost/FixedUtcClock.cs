namespace Kmg.Lumini.LeadGenSearch.PilotHost;

/// <summary>
/// The service's clock in a boundary phase (spec LG-038, Contracts, *Phases and fixed clock*): the
/// current UTC time is always <see cref="Instant"/>. Only <see cref="GetUtcNow"/> is overridden, so
/// timestamps and timers stay real and a deadline still fires.
/// </summary>
/// <param name="instant">The fixed instant, converted to UTC.</param>
internal sealed class FixedUtcClock(DateTimeOffset instant) : TimeProvider
{
    /// <summary>The instant every read of the current time returns, in UTC.</summary>
    public DateTimeOffset Instant { get; } = instant.ToUniversalTime();

    public override DateTimeOffset GetUtcNow() => Instant;
}
