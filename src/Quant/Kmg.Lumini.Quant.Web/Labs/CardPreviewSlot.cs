namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The one slot a playing card preview holds (spec Q-007, Preview island; DEC-33): never more
/// than one card plays at a time. A card that starts playing claims the slot by its stage id and
/// invalidates the previous owner, which on its next frame finds it no longer
/// <see cref="Owns"/> the slot, draws its still and idles; a card releases the slot when it
/// stops and when it is disposed. Plain C#; the browser uses <see cref="Shared"/>, touched only
/// when interactive (all islands on a page share one WebAssembly runtime, so static state is
/// shared between them).
/// </summary>
public sealed class CardPreviewSlot
{
    private int? _owner;

    /// <summary>The slot every card preview on the page shares.</summary>
    public static CardPreviewSlot Shared { get; } = new();

    /// <summary>
    /// Makes stage <paramref name="stageId"/> the owner and returns the previous owner, which the
    /// caller invalidates; null when the slot was free or already owned by
    /// <paramref name="stageId"/>.
    /// </summary>
    public int? Claim(int stageId)
    {
        var previous = _owner == stageId ? null : _owner;
        _owner = stageId;
        return previous;
    }

    /// <summary>Frees the slot if stage <paramref name="stageId"/> owns it; otherwise a no-op.</summary>
    public void Release(int stageId)
    {
        if (_owner == stageId)
        {
            _owner = null;
        }
    }

    /// <summary>Whether stage <paramref name="stageId"/> owns the slot.</summary>
    public bool Owns(int stageId) => _owner == stageId;
}
