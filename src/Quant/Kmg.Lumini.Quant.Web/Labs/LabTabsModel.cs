namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>One tab of a lab's tab strip (spec Q-042, rule 1): its parameter value and its visible label.</summary>
public sealed record LabTab(string Value, string Label);

/// <summary>
/// The keys and the roving tab order of a lab's tab strip (spec Q-042, rules 3 and 4). A tab
/// carries <c>data-lab-param</c>, so the stage module sends its ArrowLeft, ArrowRight, Home and End
/// to the island as slider keys (<c>KeyboardEvent.key</c>, <c>Repeat+</c> for a held key), and the
/// island answers them here.
/// </summary>
public static class LabTabsModel
{
    /// <summary>
    /// What <paramref name="key"/> does on a strip of <paramref name="count"/> tabs with
    /// <paramref name="active"/> selected: ArrowLeft and ArrowRight move to the previous or next tab,
    /// wrapping at the ends (<see cref="LabControls.NextChoice"/>); Home goes to the first tab and End
    /// to the last; a held repeat of one of those keys is handled without a move (one tab per
    /// press). Every other key - ArrowUp and ArrowDown included - is not handled and keeps its
    /// default.
    /// </summary>
    public static (bool Handled, int? Next) Key(int active, int count, string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);

        var (name, repeat) = LabControls.SplitRepeat(key);
        if (name is not ("ArrowLeft" or "ArrowRight" or "Home" or "End"))
        {
            return (false, null);
        }

        if (repeat)
        {
            return (true, null);
        }

        return name switch
        {
            "Home" => (true, 0),
            "End" => (true, count - 1),
            _ => (true, LabControls.NextChoice(active, count, name)),
        };
    }

    /// <summary>The roving <c>tabindex</c> of the tab at <paramref name="index"/>: 0 for the active tab, -1 for the others.</summary>
    public static int TabIndex(int index, int active) => index == active ? 0 : -1;
}
