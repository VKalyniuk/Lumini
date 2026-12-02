using Kmg.Lumini.BuildingBlocks.Domain.Entities;
using Kmg.Lumini.LeadGenSearch.Domain.Businesses;
using Kmg.Lumini.LeadGenSearch.Domain.Searches;

namespace Kmg.Lumini.LeadGenSearch.Domain.Leads;

/// <summary>
/// A business an organization saved from a search, and the organization's triage of it: a
/// status and an optional note (spec LG-008, rules 1 and 7-9).
/// </summary>
/// <remarks>
/// A lead references a <see cref="BusinessIdentity"/> and holds no provider content. Its
/// organization, business, source search and creation time are fixed when it is saved; only
/// <see cref="UpdateTriage"/> changes it afterwards. Deleting it removes it for good.
/// </remarks>
public sealed class Lead : AggregateRoot<LeadId>
{
    /// <summary>Maximum length of <see cref="Note"/>, after trimming.</summary>
    public const int NoteMaxLength = 4000;

    /// <summary>The organization the lead belongs to.</summary>
    public Guid OrganizationId { get; private set; }

    /// <summary>The business the lead is about.</summary>
    public BusinessId BusinessId { get; private set; }

    /// <summary>The search the lead was saved from.</summary>
    public SearchId SourceSearchId { get; private set; }

    public LeadStatus Status { get; private set; }

    /// <summary>The organization's own plain-text note, trimmed; <c>null</c> when there is none.</summary>
    public string? Note { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>When the status or the note last changed; the creation time until then.</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    private Lead(LeadId id, Guid organizationId, BusinessId businessId, SearchId sourceSearchId, DateTimeOffset now)
        : base(id)
    {
        OrganizationId = organizationId;
        BusinessId = businessId;
        SourceSearchId = sourceSearchId;
        Status = LeadStatus.New;
        CreatedAt = now;
        UpdatedAt = now;
    }

    // Required by EF Core to materialize the aggregate before setting its state.
    private Lead()
    {
    }

    /// <summary>
    /// Saves <paramref name="businessId"/> as a lead of <paramref name="organizationId"/>, found by
    /// <paramref name="sourceSearchId"/>. The lead starts <see cref="LeadStatus.New"/> with no note.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="clock"/> is null.</exception>
    public static Lead Create(Guid organizationId, BusinessId businessId, SearchId sourceSearchId, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);

        var lead = new Lead(LeadId.New(), organizationId, businessId, sourceSearchId, clock.GetUtcNow());
        lead.RaiseDomainEvent(new LeadCreatedDomainEvent(lead.Id, organizationId, businessId, lead.CreatedAt));
        return lead;
    }

    /// <summary>
    /// Sets the status and the note. The note is trimmed, and a blank one is no note. Nothing
    /// changes, and no event is raised, when both equal what the lead already holds.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// The status is not defined, or the trimmed note is longer than <see cref="NoteMaxLength"/>.
    /// The exception names no parameter, so its message reaches the caller as written.
    /// </exception>
    /// <exception cref="ArgumentNullException"><paramref name="clock"/> is null.</exception>
    public void UpdateTriage(LeadStatus status, string? note, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);

        if (!Enum.IsDefined(status))
        {
            throw new ArgumentException("Choose a defined status.");
        }

        var normalizedNote = NormalizeNote(note);
        if (status == Status && normalizedNote == Note)
        {
            return;
        }

        Status = status;
        Note = normalizedNote;
        UpdatedAt = clock.GetUtcNow();
        RaiseDomainEvent(new LeadTriageChangedDomainEvent(Id, OrganizationId, UpdatedAt));
    }

    /// <summary>
    /// Records that the lead is being deleted, so the deletion is raised as a domain event
    /// within the same unit of work.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="clock"/> is null.</exception>
    public void MarkDeleted(TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);

        RaiseDomainEvent(new LeadDeletedDomainEvent(Id, OrganizationId, BusinessId, clock.GetUtcNow()));
    }

    private static string? NormalizeNote(string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            return null;
        }

        var trimmed = note.Trim();
        if (trimmed.Length > NoteMaxLength)
        {
            throw new ArgumentException($"Note must be {NoteMaxLength} characters or fewer.");
        }

        return trimmed;
    }
}
