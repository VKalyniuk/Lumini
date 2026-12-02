using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The boundary cue of one slider (spec Q-025, F04, DEC-187): why a move stopped at a constraint,
/// shown until the stop no longer holds. <see cref="Stop"/> records the lab's values and the cue
/// message at the stop; <see cref="Text"/> returns the message while the current values and
/// message still equal that stop, so the cue goes as soon as this slider or a coupled parameter
/// moves, however the move came; <see cref="TypedApplied"/> clears it. The slider renders from it,
/// so no clearing call comes from the island.
/// </summary>
public sealed class SliderCue
{
    private ParameterValues? _values;
    private string? _message;

    /// <summary>
    /// Records a stop at <paramref name="values"/> with <paramref name="message"/>; true when the
    /// cue's text is new, false for a stop at the same values with the same message as the one
    /// still shown (a drag pressing on the same boundary), or when there is no message.
    /// </summary>
    public bool Stop(ParameterValues values, string? message)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (message is null)
        {
            Clear();
            return false;
        }

        if (values.Equals(_values) && message == _message)
        {
            return false;
        }

        _values = values;
        _message = message;
        return true;
    }

    /// <summary>
    /// The cue's text for the current <paramref name="values"/> and <paramref name="message"/>: the
    /// message while both equal the stop, else null; once they differ the stop is forgotten, so a
    /// later return to the same values without a stop shows nothing.
    /// </summary>
    public string? Text(ParameterValues values, string? message)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (_values is null)
        {
            return null;
        }

        if (values.Equals(_values) && message == _message)
        {
            return _message;
        }

        Clear();
        return null;
    }

    /// <summary>A typed value applied to this slider: the cue goes.</summary>
    public void TypedApplied() => Clear();

    private void Clear()
    {
        _values = null;
        _message = null;
    }
}
