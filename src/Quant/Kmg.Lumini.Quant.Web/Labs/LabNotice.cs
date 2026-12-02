using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>What a lab notice reports (spec Q-006, Notices; ENG-42; ENG-04 since spec Q-054).</summary>
public enum LabNoticeKind
{
    /// <summary>The link was made with another engine version.</summary>
    Version,

    /// <summary>Some values in the link were not valid and took their defaults.</summary>
    Rejected,

    /// <summary>The interactive stage could not start.</summary>
    StartFailure,

    /// <summary>A computation failed; the last complete view stays on show (ENG-04, DEC-268).</summary>
    Partial,

    /// <summary>A computation failed before any complete view (DEC-430).</summary>
    NoResult,

    /// <summary>The stage stopped after its frame callback threw (DEC-429).</summary>
    StageStopped,
}

/// <summary>
/// One inline notice above the stage: <c>role="status"</c>, an icon, the text and, when
/// <see cref="Dismissible"/>, a "Dismiss notice" button; no timeout (spec Q-006, Notices; spec Q-054).
/// </summary>
public sealed record LabNotice(LabNoticeKind Kind, string Text)
{
    /// <summary>The notice when the island could not start its stage, in <paramref name="text"/>'s language.</summary>
    public static LabNotice StartFailure(LabText text) => new(LabNoticeKind.StartFailure, Words(text).StartFailureNotice);

    /// <summary>The notice while a failed computation leaves the last complete view on show (spec Q-054, rule 1).</summary>
    public static LabNotice Partial(LabText text) => new(LabNoticeKind.Partial, Words(text).PartialNotice);

    /// <summary>The notice after a failed computation with no complete view (spec Q-054, rule 2).</summary>
    public static LabNotice NoResult(LabText text) => new(LabNoticeKind.NoResult, Words(text).NoResultNotice);

    /// <summary>The notice after the stage stopped (spec Q-054, rule 6).</summary>
    public static LabNotice StageStopped(LabText text) => new(LabNoticeKind.StageStopped, Words(text).StageStoppedNotice);

    /// <summary>True when the notice has a Dismiss button: false for the failure kinds (spec Q-054, rule 7).</summary>
    public bool Dismissible => Kind is not (LabNoticeKind.Partial or LabNoticeKind.NoResult or LabNoticeKind.StageStopped);

    /// <summary>
    /// The label of a rejected link key that every lab shares (ENG-42; spec Q-060, R2): <c>s</c>
    /// "Seed", <c>t</c> "Progress", <c>v</c> "Engine version", from <paramref name="text"/>; null for
    /// a parameter key, which the lab's own text labels.
    /// </summary>
    public static string? SharedKeyLabel(string key, LabText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return key switch
        {
            "s" => text.Seed,
            "t" => text.ProgressKeyLabel,
            "v" => text.EngineVersionKeyLabel,
            _ => null,
        };
    }

    /// <summary>
    /// The notices a page shows (spec Q-054, rule 4): the link notices in session order, then
    /// <see cref="StartFailure"/> when <paramref name="startFailed"/>, then one failure notice -
    /// <see cref="StageStopped"/>, else <see cref="Partial"/>, else <see cref="NoResult"/> (rule 5),
    /// each in <paramref name="text"/>'s language. With nothing to add, <paramref name="link"/> itself.
    /// </summary>
    public static IReadOnlyList<LabNotice> Shown(
        IReadOnlyList<LabNotice> link, bool startFailed, bool stageStopped, bool partial, bool noResult, LabText text)
    {
        ArgumentNullException.ThrowIfNull(link);
        ArgumentNullException.ThrowIfNull(text);
        var failure = stageStopped ? StageStopped(text) : partial ? Partial(text) : noResult ? NoResult(text) : null;
        if (!startFailed && failure is null)
        {
            return link;
        }

        List<LabNotice> shown = [.. link];
        if (startFailed)
        {
            shown.Add(StartFailure(text));
        }

        if (failure is not null)
        {
            shown.Add(failure);
        }

        return shown;
    }

    /// <summary>True for the same list or element-wise equal lists (spec Q-054, rule 10).</summary>
    public static bool SameSequence(IReadOnlyList<LabNotice> a, IReadOnlyList<LabNotice> b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return ReferenceEquals(a, b) || a.SequenceEqual(b);
    }

    /// <summary>
    /// The notice whose Dismiss gets focus after <paramref name="dismissed"/> goes (spec Q-054,
    /// rule 9; amends Q-025 F10): the next dismissible notice after it, else the nearest dismissible
    /// one before it; null when none is left, for the lab's h1.
    /// </summary>
    public static LabNotice? FocusAfterDismiss(IReadOnlyList<LabNotice> shown, LabNotice dismissed)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(dismissed);
        var index = shown.ToList().IndexOf(dismissed);
        for (var i = index + 1; i < shown.Count; i++)
        {
            if (shown[i].Dismissible && shown[i] != dismissed)
            {
                return shown[i];
            }
        }

        for (var i = index - 1; i >= 0; i--)
        {
            if (shown[i].Dismissible && shown[i] != dismissed)
            {
                return shown[i];
            }
        }

        return null;
    }

    private static LabText Words(LabText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text;
    }
}
