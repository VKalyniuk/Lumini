using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Queries;

namespace Kmg.Lumini.LeadGen.Web.Leads;

/// <summary>
/// The Leads list page's filters: the status and saved reference being edited, kept apart from
/// what the list was last asked for.
/// </summary>
/// <remarks>
/// Editing <see cref="Status"/> or <see cref="Reference"/> changes nothing the list shows; only
/// <see cref="Apply"/>, <see cref="Clear"/> or <see cref="Reset"/> moves the applied intent, and
/// every request the list sends is built from the applied intent, so paging keeps the filters it
/// was applied with. The reference is a literal saved reference: trimmed, blank meaning none, and
/// never longer than <see cref="ReferenceMaxLength"/> - the server's query bound. The filters are
/// never kept in the browser's storage (spec LG-031, R1, R2, R4, R5); only the applied intent rides
/// the list address, read and written by <see cref="LeadListLocation"/> (spec LG-033). The <see cref="Sort"/> order rides the same Apply,
/// Clear and Reset, so it is sent with every request and never asked for on its own (spec LG-032, R3, R4).
/// </remarks>
public sealed class LeadReferenceFilterState
{
    /// <summary>The longest reference the list may be asked for, in UTF-16 code units (spec LG-031, R2).</summary>
    public const int ReferenceMaxLength = 256;

    /// <summary>The status being edited; <c>null</c> for every status.</summary>
    public LeadStatus? Status { get; set; }

    /// <summary>The reference being edited, as typed.</summary>
    public string Reference { get; set; } = string.Empty;

    /// <summary>The status the list was last asked for.</summary>
    public LeadStatus? AppliedStatus { get; private set; }

    /// <summary>The trimmed reference the list was last asked for, or <c>null</c> for none.</summary>
    public string? AppliedReference { get; private set; }

    /// <summary>The order being chosen and the order the list was last asked for.</summary>
    public LeadSortState Sort { get; } = new();

    /// <summary>Why the last <see cref="Apply"/> was refused; <c>null</c> when it was not.</summary>
    public string? ReferenceError { get; private set; }

    /// <summary>Whether the list was last asked for anything narrower than every lead; an order narrows nothing.</summary>
    public bool IsApplied => AppliedStatus is not null || AppliedReference is not null;

    /// <summary>
    /// Makes the edited values and order the applied intent, unless the reference is too long: then nothing
    /// is applied, <see cref="ReferenceError"/> says why, and <c>false</c> is returned.
    /// </summary>
    public bool Apply()
    {
        var reference = string.IsNullOrWhiteSpace(Reference) ? null : Reference.Trim();

        if (reference is { Length: > ReferenceMaxLength })
        {
            ReferenceError = LeadMessages.ReferenceFilterTooLong;
            return false;
        }

        ReferenceError = null;
        AppliedStatus = Status;
        AppliedReference = reference;
        Sort.Apply();
        return true;
    }

    /// <summary>Puts both the edited values and the applied intent back to every lead, newest saved first.</summary>
    public void Clear()
    {
        Status = null;
        Reference = string.Empty;
        ReferenceError = null;
        AppliedStatus = null;
        AppliedReference = null;
        Sort.Clear();
    }

    /// <summary>
    /// Drops everything when the list's context changes - another organization, or the caller
    /// signed out or lost Read - so no intent outlives the context it was chosen in.
    /// </summary>
    public void Reset() => Clear();

    /// <summary>The list request for one page under the applied intent.</summary>
    public GetLeadsQuery QueryFor(int skip, int take) => new()
    {
        Skip = skip,
        Take = take,
        Status = AppliedStatus,
        SourcePlaceId = AppliedReference,
        SortOrder = Sort.AppliedOrder
    };
}
