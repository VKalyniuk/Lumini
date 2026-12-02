using Kmg.Lumini.Quant.LabEngine;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// What the playback bar shows from its <see cref="Playback"/> and seed (spec Q-012, Playback bar
/// renders on change): the play/pause state, the progress and maximum of the scrubber and its
/// text, the selected speed and the seed. The bar's <c>Refresh</c> renders only when this view
/// differs from the one of its last render.
/// </summary>
public readonly record struct PlaybackBarView(PlaybackState State, int Progress, int Max, double Speed, Seed Seed)
{
    /// <summary>The view of <paramref name="playback"/> with <paramref name="seed"/>.</summary>
    public static PlaybackBarView Of(Playback playback, Seed seed)
    {
        ArgumentNullException.ThrowIfNull(playback);
        return new PlaybackBarView(playback.State, playback.Progress, playback.Max, playback.Speed, seed);
    }
}
