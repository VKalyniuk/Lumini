namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

/// <summary>
/// Measures what a piece of code allocates on the current thread, robust to the runtime's own
/// one-off allocations. Under a full test run, tiered JIT promotion or on-stack replacement can
/// allocate on the current thread during a measured call even after a warm-up, so the code is run
/// a few times to warm up and then measured over a few attempts, and the minimum is returned. A
/// real per-call allocation shows up on every attempt, so the minimum is above zero; a one-off
/// runtime allocation shows up on one attempt at most, so the minimum stays zero.
/// </summary>
internal static class Allocations
{
    private const int WarmUps = 3;
    private const int Attempts = 5;

    /// <summary>The fewest bytes <paramref name="action"/> allocated over the measured attempts.</summary>
    public static long Minimum(Action action) =>
        Minimum(() =>
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            action();
            return GC.GetAllocatedBytesForCurrentThread() - before;
        });

    /// <summary>
    /// The smallest value <paramref name="measure"/> returned over the measured attempts, for a test
    /// that measures only part of what it runs; <paramref name="measure"/> returns the bytes it saw.
    /// </summary>
    public static long Minimum(Func<long> measure)
    {
        for (var i = 0; i < WarmUps; i++)
        {
            measure();
        }

        var minimum = long.MaxValue;
        for (var i = 0; i < Attempts && minimum > 0; i++)
        {
            minimum = Math.Min(minimum, measure());
        }

        return minimum;
    }
}
