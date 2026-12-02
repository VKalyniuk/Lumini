namespace Kmg.Lumini.LeadGen.Web.Leads;

/// <summary>
/// The note field's feedback while a lead's triage is edited: the note as the service keeps it,
/// its length against the limit, whether it may be saved, and what to announce when that changes
/// (spec LG-034, R1-R3).
/// </summary>
/// <remarks>
/// <para>
/// It counts exactly what LG-008's <c>Lead.UpdateTriage</c> counts: the .NET UTF-16 code units of
/// the trimmed note, and zero for a blank one, which is sent as <c>null</c>. Interior whitespace
/// and newlines stay as typed; nothing is rewritten, normalized or counted by grapheme.
/// </para>
/// <para>
/// The raw draft is never cut: a note over the limit stays as typed so it can be corrected, and
/// only blocks the save. A validity change is announced once, not every keystroke. One instance
/// belongs to one draft, so a discarded draft takes its feedback with it.
/// </para>
/// </remarks>
public sealed class LeadNoteFeedback
{
    /// <summary>
    /// The service's limit on a trimmed note: <c>Lead.NoteMaxLength</c> in LeadGenSearch's domain,
    /// mirrored here because the client does not reference the domain.
    /// </summary>
    public const int MaxLength = 4000;

    private bool valid;

    public LeadNoteFeedback(string? note)
    {
        valid = IsValid(note);
    }

    /// <summary>Whether the note last observed may be saved.</summary>
    public bool Valid => valid;

    /// <summary>
    /// What the polite status region says: the last validity change, or <c>null</c> before any.
    /// </summary>
    public string? Announcement { get; private set; }

    /// <summary>
    /// Takes the draft's current note. Returns the announcement when its validity changed, and
    /// <c>null</c> when it did not - then <see cref="Announcement"/> stays as it was, so nothing is
    /// said again.
    /// </summary>
    public string? Observe(string? note)
    {
        var now = IsValid(note);
        if (now == valid)
        {
            return null;
        }

        valid = now;
        Announcement = now ? LeadMessages.NoteWithinLimit(MaxLength) : LeadMessages.NoteOverLimit(MaxLength);
        return Announcement;
    }

    /// <summary>The note as the service keeps it: trimmed, and <c>null</c> when blank.</summary>
    public static string? Normalize(string? note) =>
        string.IsNullOrWhiteSpace(note) ? null : note.Trim();

    /// <summary>The length the service checks: UTF-16 code units of the normalized note.</summary>
    public static int Count(string? note) => Normalize(note)?.Length ?? 0;

    /// <summary>Whether the service would accept the note's length; exactly the limit is accepted.</summary>
    public static bool IsValid(string? note) => Count(note) <= MaxLength;

    /// <summary>The visible counter for the note.</summary>
    public static string CountText(string? note) => LeadMessages.NoteCount(Count(note), MaxLength);
}
