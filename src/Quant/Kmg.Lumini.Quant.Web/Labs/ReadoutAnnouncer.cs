namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The text of the readouts' polite live region (spec Q-006, Readouts and Accessibility;
/// A11Y-06): final values only, at most once per <see cref="MinIntervalMs"/>, by timestamp.
/// The caller <see cref="Report"/>s the readouts' text built from their final values (the
/// <see cref="ReadoutTween.Target"/>s, never a rolling intermediate) whenever they change, and
/// puts what <see cref="Poll"/> returns into the live region. The first report is the baseline
/// already on the page and is not announced; a text equal to the last announcement is not
/// announced again; when reports come faster than once a second, the newest wins and the ones
/// between are dropped. A one-shot <see cref="Note"/> (spec Q-025, F02; DEC-181) goes out before
/// any pending report, under the same gap.
/// </summary>
public sealed class ReadoutAnnouncer
{
    /// <summary>The shortest time between two announcements.</summary>
    public const double MinIntervalMs = 1000;

    private string? _announced;
    private string? _pending;
    private string? _note;
    private double? _lastAnnouncedMs;
    private bool _hasBaseline;

    /// <summary>
    /// Whether a reported text or a note waits for its announcement, so the caller keeps asking for
    /// frames until <see cref="Poll"/> hands it out.
    /// </summary>
    public bool IsPending => _pending is not null || _note is not null;

    /// <summary>
    /// Records a one-shot <paramref name="text"/> - "Set up: ...." after a Try this (spec Q-025, F02;
    /// DEC-181): <see cref="Poll"/> returns it before any pending report, once, and leaves the
    /// pending report and the last announced readouts as they were; a provisional report never
    /// drops it.
    /// </summary>
    public void Note(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        _note = text;
    }

    /// <summary>Records the readouts' final text <paramref name="text"/>.</summary>
    public void Report(string text) => Report(text, provisional: false);

    /// <summary>
    /// Records the readouts' text <paramref name="text"/> of a snapshot that is
    /// <paramref name="provisional"/> or not (spec Q-009, rule 20; A11Y-06, DEC-45): a provisional
    /// report - any snapshot that is not complete, <c>Lab01Snapshot.IsProvisional</c> - is not
    /// announced, does not become the baseline, and drops a report still waiting, since the view
    /// has moved on from it; the next complete report is announced as usual.
    /// </summary>
    public void Report(string text, bool provisional)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (provisional)
        {
            _pending = null;
            return;
        }

        if (!_hasBaseline)
        {
            _hasBaseline = true;
            _announced = text;
            return;
        }

        _pending = string.Equals(text, _announced, StringComparison.Ordinal) ? null : text;
    }

    /// <summary>
    /// The text to announce at <paramref name="timestampMs"/>, or null when there is nothing new
    /// or the last announcement was less than <see cref="MinIntervalMs"/> ago.
    /// </summary>
    public string? Poll(double timestampMs)
    {
        if (!IsPending || !Playback.IsDue(_lastAnnouncedMs, timestampMs, MinIntervalMs))
        {
            return null;
        }

        if (_note is { } note)
        {
            _note = null;
            _lastAnnouncedMs = timestampMs;
            return note;
        }

        _announced = _pending;
        _pending = null;
        _lastAnnouncedMs = timestampMs;
        return _announced;
    }
}
