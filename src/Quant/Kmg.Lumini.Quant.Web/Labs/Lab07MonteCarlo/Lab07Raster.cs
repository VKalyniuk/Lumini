using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The square's density past the dots (spec Q-024, *The square*; DEC-165): for the main-run points
/// from <see cref="Lab07ChartModel.DotLimit"/> up to the shown k, the hits and the misses per cell
/// of a <see cref="GridSize"/> x <see cref="GridSize"/> grid over the unit square, at (U1, U2),
/// row-major from the top-left. Drawn only; it never enters a statistic.
/// </summary>
/// <remarks>
/// <para>Its cache key is the seed alone: a point is a pure function of the seed and its index, so
/// an N change keeps the grids (k is clamped to N), a forward k folds only the new points, a
/// backward k restarts from the checkpoint at or below it, and a seed change restarts from empty at
/// <see cref="Lab07ChartModel.DotLimit"/>. Both grids are checkpointed every
/// <see cref="CheckpointInterval"/> points from the dot limit, at most <see cref="MaxCheckpoints"/>
/// (about 8 MB).</para>
/// <para>Points are read through <see cref="ILab07Computation.Point"/>, never from the run directly
/// (R6), within a per-frame budget of point reads the chart model's dot cache shares, dots first:
/// <see cref="Advance"/> spends what the dots left and reports <see cref="IsBehind"/> while it has
/// not reached the shown k. The server prerender passes an unlimited budget.</para>
/// </remarks>
public sealed class Lab07Raster
{
    /// <summary>The cells per side of the grid.</summary>
    public const int GridSize = 100;

    /// <summary>The cells of the grid, <see cref="GridSize"/> squared.</summary>
    public const int CellCount = GridSize * GridSize;

    /// <summary>The points between two checkpoints of both grids.</summary>
    public const int CheckpointInterval = 10_000;

    /// <summary>
    /// The most checkpoints kept: one per <see cref="CheckpointInterval"/> points from the dot limit
    /// to the largest N, 1 000 000.
    /// </summary>
    public const int MaxCheckpoints = (1_000_000 - Lab07ChartModel.DotLimit) / CheckpointInterval;

    private readonly int[] _hits = new int[CellCount];
    private readonly int[] _misses = new int[CellCount];

    // Checkpoint j (1-based) holds both grids and their largest total after the points
    // DotLimit..DotLimit + j * CheckpointInterval - 1; valid while j <= _validCheckpoints. Allocated
    // when first written.
    private readonly int[][] _checkpointHits = new int[MaxCheckpoints + 1][];
    private readonly int[][] _checkpointMisses = new int[MaxCheckpoints + 1][];
    private readonly int[] _checkpointMaxCounts = new int[MaxCheckpoints + 1];
    private int _validCheckpoints;

    private Seed? _seed;

    // The next point to fold: the grids hold the points DotLimit.._next - 1.
    private int _next = Lab07ChartModel.DotLimit;
    private int _target = Lab07ChartModel.DotLimit;

    /// <summary>The hits per cell, row-major from the top-left.</summary>
    public ReadOnlySpan<int> Hits => _hits;

    /// <summary>The misses per cell, row-major from the top-left.</summary>
    public ReadOnlySpan<int> Misses => _misses;

    /// <summary>The largest cell total, hits plus misses; 0 when the grids are empty.</summary>
    public int MaxCount { get; private set; }

    /// <summary>
    /// The k the grids have reached: they hold the points from the dot limit up to this one, or
    /// none at or below the dot limit.
    /// </summary>
    public int Count => _next;

    /// <summary>Whether the grids have not yet reached the k of the last <see cref="Advance"/>.</summary>
    public bool IsBehind => _next < _target;

    /// <summary>
    /// Folds the main-run points of <paramref name="computation"/> for <paramref name="seed"/> up to
    /// <paramref name="k"/>, clamped to N (<see cref="ILabComputation{TParameters, TSnapshot}.Max"/>),
    /// reading at most <paramref name="budget"/> points and taking what it read off it.
    /// </summary>
    /// <param name="computation">The computation the points are read from.</param>
    /// <param name="seed">The seed of <paramref name="computation"/>, the cache key.</param>
    /// <param name="k">The shown number of points.</param>
    /// <param name="budget">The point reads this frame still allows, after the dots; <see cref="int.MaxValue"/> for no cap.</param>
    /// <returns>Whether the grids reached <paramref name="k"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="computation"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is negative.</exception>
    public bool Advance(ILab07Computation computation, Seed seed, int k, ref int budget)
    {
        ArgumentNullException.ThrowIfNull(computation);
        ArgumentOutOfRangeException.ThrowIfNegative(k);

        if (_seed != seed)
        {
            Clear();
            _validCheckpoints = 0;
            _seed = seed;
        }

        var target = Math.Max(Math.Min(k, computation.Max), Lab07ChartModel.DotLimit);
        _target = target;

        // The checkpoint at or below the target; restored when the target is behind the grids or
        // the checkpoint is ahead of them (a scrub back, then forward again).
        var j = Math.Min(_validCheckpoints, (target - Lab07ChartModel.DotLimit) / CheckpointInterval);
        var checkpointEnd = Lab07ChartModel.DotLimit + (j * CheckpointInterval);
        if (target < _next || checkpointEnd > _next)
        {
            Restore(j);
        }

        while (_next < target && budget > 0)
        {
            Fold(computation.Point(_next));
            _next++;
            budget--;
            if ((_next - Lab07ChartModel.DotLimit) % CheckpointInterval == 0)
            {
                Save((_next - Lab07ChartModel.DotLimit) / CheckpointInterval);
            }
        }

        return !IsBehind;
    }

    // Row 0 is the top of the square: U2 in [c / G, (c + 1) / G) lands in row G - 1 - c.
    private void Fold(Lab07Point point)
    {
        var column = Math.Min((int)(point.U1 * GridSize), GridSize - 1);
        var row = GridSize - 1 - Math.Min((int)(point.U2 * GridSize), GridSize - 1);
        var cell = (row * GridSize) + column;
        if (point.Hit)
        {
            _hits[cell]++;
        }
        else
        {
            _misses[cell]++;
        }

        MaxCount = Math.Max(MaxCount, _hits[cell] + _misses[cell]);
    }

    private void Save(int j)
    {
        if (j > MaxCheckpoints || j <= _validCheckpoints)
        {
            return;
        }

        _checkpointHits[j] ??= new int[CellCount];
        _checkpointMisses[j] ??= new int[CellCount];
        _hits.CopyTo(_checkpointHits[j], 0);
        _misses.CopyTo(_checkpointMisses[j], 0);
        _checkpointMaxCounts[j] = MaxCount;
        _validCheckpoints = j;
    }

    private void Restore(int j)
    {
        if (j == 0)
        {
            Clear();
            return;
        }

        _checkpointHits[j].CopyTo(_hits, 0);
        _checkpointMisses[j].CopyTo(_misses, 0);
        MaxCount = _checkpointMaxCounts[j];
        _next = Lab07ChartModel.DotLimit + (j * CheckpointInterval);
    }

    private void Clear()
    {
        Array.Clear(_hits);
        Array.Clear(_misses);
        MaxCount = 0;
        _next = Lab07ChartModel.DotLimit;
    }
}
