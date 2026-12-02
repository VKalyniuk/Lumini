namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// A histogram of real values over <c>[lower, upper]</c> in <c>n</c> equal-width bins (ENG-51,
/// ENG-52, DEC-22). The edges are <c>e_0 = lower</c> and <c>e_n = upper</c> exactly, and
/// <c>e_i = lower + (upper - lower) * i / n</c> in between. Bins are <c>[e_i, e_(i+1))</c>
/// except the last, which is <c>[e_(n-1), e_n]</c>: a value on an inner edge goes to the upper
/// bin and <c>upper</c> itself to the last bin. Values outside count in <see cref="Below"/> or
/// <see cref="Above"/>.
/// </summary>
public sealed class ContinuousHistogram
{
    /// <summary>The largest bin count the engine accepts.</summary>
    private const int MaxBinCount = 10_000;

    private static readonly Estimate NeedsOne = Estimate.Undefined(new NeedsAtLeastObservations(1));

    private readonly double _lower;
    private readonly double _upper;
    private readonly double _binWidth;
    private readonly double[] _edges;
    private readonly long[] _counts;
    private long _below;
    private long _above;
    private long _total;

    /// <summary>
    /// Creates an empty histogram. <paramref name="lower"/>, <paramref name="upper"/> and
    /// <c>upper - lower</c> must be finite with <c>lower &lt; upper</c>;
    /// <paramref name="binCount"/> must be 1..10 000; every edge must be strictly greater than
    /// the one before. Otherwise it throws.
    /// </summary>
    public ContinuousHistogram(double lower, double upper, int binCount)
    {
        if (!double.IsFinite(lower))
        {
            throw new ArgumentOutOfRangeException(nameof(lower), lower, "The lower bound must be finite.");
        }

        if (!double.IsFinite(upper))
        {
            throw new ArgumentOutOfRangeException(nameof(upper), upper, "The upper bound must be finite.");
        }

        if (!(lower < upper))
        {
            throw new ArgumentException("The lower bound must be less than the upper bound.", nameof(upper));
        }

        var range = upper - lower;
        if (!double.IsFinite(range))
        {
            throw new ArgumentException("The width of the range must be finite.", nameof(upper));
        }

        if (binCount < 1 || binCount > MaxBinCount)
        {
            throw new ArgumentOutOfRangeException(nameof(binCount), binCount, "The bin count must be 1..10000.");
        }

        var edges = new double[binCount + 1];
        edges[0] = lower;
        for (var i = 1; i < binCount; i++)
        {
            edges[i] = lower + range * i / binCount;
        }

        edges[binCount] = upper;

        for (var i = 0; i < binCount; i++)
        {
            if (!(edges[i + 1] > edges[i]))
            {
                throw new ArgumentException(
                    $"The bin edges are not strictly increasing at edge {i + 1}; use fewer bins or a wider range.",
                    nameof(binCount));
            }
        }

        _lower = lower;
        _upper = upper;
        _binWidth = range / binCount;
        _edges = edges;
        _counts = new long[binCount];
    }

    private ContinuousHistogram(ContinuousHistogram source)
    {
        _lower = source._lower;
        _upper = source._upper;
        _binWidth = source._binWidth;

        // The edges are never written after construction, so the copy shares them.
        _edges = source._edges;
        _counts = (long[])source._counts.Clone();
        _below = source._below;
        _above = source._above;
        _total = source._total;
    }

    /// <summary>The count of each bin; index <c>i</c> is the bin <c>[e_i, e_(i+1))</c>.</summary>
    public ReadOnlySpan<long> Counts => _counts;

    /// <summary>The number of values below <c>lower</c>, including -infinity.</summary>
    public long Below => _below;

    /// <summary>The number of values above <c>upper</c>, including +infinity.</summary>
    public long Above => _above;

    /// <summary>The number of values added: every bin plus <see cref="Below"/> plus <see cref="Above"/>.</summary>
    public long Total => _total;

    /// <summary>The share of values below the range; undefined, needing 1 observation, while <see cref="Total"/> is 0.</summary>
    public Estimate BelowShare => _total == 0 ? NeedsOne : Estimate.Of((double)_below / _total);

    /// <summary>The share of values above the range; undefined, needing 1 observation, while <see cref="Total"/> is 0.</summary>
    public Estimate AboveShare => _total == 0 ? NeedsOne : Estimate.Of((double)_above / _total);

    /// <summary>Edge <paramref name="i"/>, for <c>i</c> in 0..binCount; edge 0 is <c>lower</c>, the last is <c>upper</c>.</summary>
    public double Edge(int i)
    {
        if (i < 0 || i >= _edges.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(i), i, "The edge index must be 0..binCount.");
        }

        return _edges[i];
    }

    /// <summary>
    /// <c>count / Total</c> of <paramref name="bin"/>, for <c>bin</c> in 0..binCount-1; undefined,
    /// needing 1 observation, while <see cref="Total"/> is 0.
    /// </summary>
    public Estimate Frequency(int bin)
    {
        CheckBin(bin);
        return _total == 0 ? NeedsOne : Estimate.Of((double)_counts[bin] / _total);
    }

    /// <summary>
    /// <c>count / (Total * (e_(bin+1) - e_bin))</c>, for <c>bin</c> in 0..binCount-1; undefined,
    /// needing 1 observation, while <see cref="Total"/> is 0.
    /// </summary>
    public Estimate Density(int bin)
    {
        CheckBin(bin);
        return _total == 0
            ? NeedsOne
            : Estimate.Of(_counts[bin] / (_total * (_edges[bin + 1] - _edges[bin])));
    }

    /// <summary>
    /// Adds one value. NaN throws; a value below <c>lower</c> (including -infinity) counts in
    /// <see cref="Below"/>, above <c>upper</c> (including +infinity) in <see cref="Above"/>.
    /// </summary>
    public void Add(double x)
    {
        if (double.IsNaN(x))
        {
            throw new ArgumentOutOfRangeException(nameof(x), x, "A value must not be NaN.");
        }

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
            _counts[BinOf(x)] += 1;
        }

        _total += 1;
    }

    /// <summary>
    /// Where <see cref="Add"/> would count <paramref name="x"/>, counting nothing: -1 below
    /// <c>lower</c>, the bin <c>0..n-1</c> by the same edge rule (DEC-22), <c>n</c> above
    /// <c>upper</c> (spec Q-028). NaN throws, as it does in <see cref="Add"/>.
    /// </summary>
    internal int IndexOf(double x)
    {
        if (double.IsNaN(x))
        {
            throw new ArgumentOutOfRangeException(nameof(x), x, "A value must not be NaN.");
        }

        if (x < _lower)
        {
            return -1;
        }

        return x > _upper ? _counts.Length : BinOf(x);
    }

    /// <summary>
    /// An independent copy of the exact state - range, edges, bin width, counts, below, above and
    /// total; adding to one does not change the other.
    /// </summary>
    internal ContinuousHistogram Copy() => new(this);

    private int BinOf(double x)
    {
        var last = _counts.Length - 1;
        var estimate = Math.Floor((x - _lower) / _binWidth);
        var bin = estimate <= 0 ? 0 : estimate >= last ? last : (int)estimate;

        // Correct the estimate against the stored edges: bin i holds [e_i, e_(i+1)), and the
        // last bin also holds e_n.
        while (bin < last && x >= _edges[bin + 1])
        {
            bin += 1;
        }

        while (bin > 0 && x < _edges[bin])
        {
            bin -= 1;
        }

        return bin;
    }

    private void CheckBin(int bin)
    {
        if (bin < 0 || bin >= _counts.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(bin), bin, "The bin index must be 0..binCount-1.");
        }
    }
}
