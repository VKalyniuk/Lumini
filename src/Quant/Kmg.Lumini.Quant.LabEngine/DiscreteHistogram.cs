namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// A histogram of integers with one bar per integer in <c>[lower, upper]</c> (ENG-51). Values
/// outside count in <see cref="Below"/> or <see cref="Above"/>. The width and every index are
/// computed in <c>long</c>, so no <c>int</c> range wraps.
/// </summary>
public sealed class DiscreteHistogram
{
    /// <summary>The largest number of values the engine accepts in the range.</summary>
    private const long MaxWidth = 1_000_000;

    private static readonly Estimate NeedsOne = Estimate.Undefined(new NeedsAtLeastObservations(1));

    private readonly int _lower;
    private readonly int _upper;
    private readonly long[] _counts;
    private long _below;
    private long _above;
    private long _total;

    /// <summary>
    /// Creates an empty histogram over <c>[lower, upper]</c>. <c>lower &lt;= upper</c> and the
    /// width <c>upper - lower + 1</c> at most 1 000 000, else it throws.
    /// </summary>
    public DiscreteHistogram(int lower, int upper)
    {
        if (lower > upper)
        {
            throw new ArgumentException("The lower bound must not exceed the upper bound.", nameof(upper));
        }

        var width = (long)upper - lower + 1;
        if (width > MaxWidth)
        {
            throw new ArgumentException("The range must hold at most 1000000 values.", nameof(upper));
        }

        _lower = lower;
        _upper = upper;
        _counts = new long[width];
    }

    private DiscreteHistogram(DiscreteHistogram source)
    {
        _lower = source._lower;
        _upper = source._upper;
        _counts = (long[])source._counts.Clone();
        _below = source._below;
        _above = source._above;
        _total = source._total;
    }

    /// <summary>The count of each value; index 0 is <c>lower</c>.</summary>
    public ReadOnlySpan<long> Counts => _counts;

    /// <summary>The number of values below <c>lower</c>.</summary>
    public long Below => _below;

    /// <summary>The number of values above <c>upper</c>.</summary>
    public long Above => _above;

    /// <summary>The number of values added: every bar plus <see cref="Below"/> plus <see cref="Above"/>.</summary>
    public long Total => _total;

    /// <summary>The share of values below the range; undefined, needing 1 observation, while <see cref="Total"/> is 0.</summary>
    public Estimate BelowShare => _total == 0 ? NeedsOne : Estimate.Of((double)_below / _total);

    /// <summary>The share of values above the range; undefined, needing 1 observation, while <see cref="Total"/> is 0.</summary>
    public Estimate AboveShare => _total == 0 ? NeedsOne : Estimate.Of((double)_above / _total);

    /// <summary>
    /// <c>count / Total</c> of <paramref name="value"/>, which must be in <c>[lower, upper]</c>;
    /// undefined, needing 1 observation, while <see cref="Total"/> is 0.
    /// </summary>
    public Estimate Mass(int value)
    {
        if (value < _lower || value > _upper)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "The value must be in [lower, upper].");
        }

        return _total == 0 ? NeedsOne : Estimate.Of((double)_counts[(long)value - _lower] / _total);
    }

    /// <summary>Adds one value; a value outside <c>[lower, upper]</c> counts in <see cref="Below"/> or <see cref="Above"/>.</summary>
    public void Add(int x)
    {
        if (x < _lower)
        {
            _below += 1;
        }
        else if (x > _upper)
        {
            _above += 1;
        }
        else
        {
            _counts[(long)x - _lower] += 1;
        }

        _total += 1;
    }

    /// <summary>
    /// An independent copy of the exact state - range, counts, below, above and total; adding to
    /// one does not change the other.
    /// </summary>
    internal DiscreteHistogram Copy() => new(this);
}
