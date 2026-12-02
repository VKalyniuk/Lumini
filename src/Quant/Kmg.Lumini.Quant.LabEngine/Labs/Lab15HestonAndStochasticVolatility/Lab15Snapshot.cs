namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB15 shows at a progress on the active tab (spec Q-067, *Types*, R2 and R4): the theory on
/// every tab and at every progress; on Smile the smile and term structure from progress 40 and the
/// surface at 41; on Paths the paths snapshot at every progress (spec Q-068). The snapshot and its
/// paths snapshot are fresh; the theory is the run's instance for the current theory key (the model
/// at the actual spot, T and K*), shared by every snapshot while that key is unchanged, with its
/// costly members computed on first read (spec Q-071 rules 10 and 11); the smile and the surface
/// are immutable and shared by every snapshot while their key is unchanged. A Smile item in progress
/// is never shown: the smile and the surface appear whole.
/// </summary>
public sealed class Lab15Snapshot
{
    internal Lab15Snapshot(
        Lab15Tab tab,
        int progress,
        int prefix,
        Lab15Theory theory,
        Lab15Smile? smile,
        Lab15Surface? surface,
        Lab15PathsSnapshot? paths)
    {
        Tab = tab;
        Progress = progress;
        Prefix = prefix;
        Theory = theory;
        Smile = smile;
        Surface = surface;
        Paths = paths;
    }

    /// <summary>The active tab.</summary>
    public Lab15Tab Tab { get; }

    /// <summary>The progress shown, in the active tab's unit: on Smile the work items, 0..41; on Paths the paths.</summary>
    public int Progress { get; }

    /// <summary>
    /// The computed prefix every value is taken at: <see cref="Progress"/> in a final snapshot,
    /// <c>min(progress, Ready)</c> in a provisional one.
    /// </summary>
    public int Prefix { get; }

    /// <summary><c>true</c> when the values are taken at a smaller prefix than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>
    /// The theory for the current parameters, on every tab and at every progress: the same instance
    /// while the run's theory key is unchanged, a new one when it changes.
    /// </summary>
    public Lab15Theory Theory { get; }

    /// <summary>The smile and term structure on Smile once the prefix is at least 40; <c>null</c> before and on Paths.</summary>
    public Lab15Smile? Smile { get; }

    /// <summary>The surface on Smile once the prefix is 41; <c>null</c> before and on Paths.</summary>
    public Lab15Surface? Surface { get; }

    /// <summary>
    /// The paths, the check and the histogram on Paths at every progress, taken at
    /// <see cref="Prefix"/> paths (an empty prefix at 0); <c>null</c> on Smile.
    /// </summary>
    public Lab15PathsSnapshot? Paths { get; }
}
