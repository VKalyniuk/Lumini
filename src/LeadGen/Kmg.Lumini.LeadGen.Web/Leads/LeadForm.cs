using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;

namespace Kmg.Lumini.LeadGen.Web.Leads;

/// <summary>
/// The edit mode's draft of a lead's triage: its status and its optional note, validated here
/// before anything is sent (spec LG-009, R8).
/// </summary>
/// <remarks>
/// Only what a lead lets change is here: its organization, business and source never do. The
/// note is normalized and counted by <see cref="LeadNoteFeedback"/>, as LG-008 does it - trimmed,
/// blank clears it, at most <see cref="NoteMaxLength"/> UTF-16 code units - so a value the
/// service would refuse is not sent. The note is kept as typed, never cut (spec LG-034, R2). An
/// input that is not valid issues no update; the errors say why.
/// </remarks>
public sealed class LeadForm
{
    /// <summary>The service's own limit on a trimmed note.</summary>
    public const int NoteMaxLength = LeadNoteFeedback.MaxLength;

    private string note;

    public LeadForm(LeadStatus status, string? note)
    {
        Status = status;
        this.note = note ?? string.Empty;
        NoteFeedback = new LeadNoteFeedback(this.note);
    }

    /// <summary>The statuses offered: the defined ones, and only those.</summary>
    public static IReadOnlyList<LeadStatus> Statuses { get; } = Enum.GetValues<LeadStatus>();

    public LeadStatus Status { get; set; }

    /// <summary>The note as typed, pasted excess included; every change updates <see cref="NoteFeedback"/>.</summary>
    public string Note
    {
        get => note;
        set
        {
            note = value ?? string.Empty;
            NoteFeedback.Observe(note);
        }
    }

    /// <summary>This draft's note count, validity and announcement; it goes when the draft does.</summary>
    public LeadNoteFeedback NoteFeedback { get; }

    /// <summary>Why the status was not accepted on the last attempt, or <c>null</c>.</summary>
    public string? StatusError { get; private set; }

    /// <summary>Why the note cannot be saved as it stands, or <c>null</c>.</summary>
    public string? NoteError => NoteFeedback.Valid ? null : LeadMessages.NoteTooLong(NoteMaxLength);

    /// <summary>A draft of <paramref name="lead"/>'s current triage.</summary>
    public static LeadForm From(LeadDto lead)
    {
        ArgumentNullException.ThrowIfNull(lead);

        return new LeadForm(lead.Status, lead.Note);
    }

    /// <summary>
    /// The update to send for lead <paramref name="id"/>, or <c>null</c> when the input is not
    /// valid - then the errors say why, and nothing is sent.
    /// </summary>
    public UpdateLeadCommand? ToCommand(Guid id)
    {
        StatusError = Enum.IsDefined(Status) ? null : LeadMessages.StatusInvalid;

        if (StatusError is not null || NoteError is not null)
        {
            return null;
        }

        return new UpdateLeadCommand { Id = id, Status = Status, Note = Normalize(Note) };
    }

    /// <summary>The note as the service keeps it: trimmed, and <c>null</c> when blank.</summary>
    public static string? Normalize(string? note) => LeadNoteFeedback.Normalize(note);
}
