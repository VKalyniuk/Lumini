using Kmg.Lumini.LeadGenSearch.Sdk.Leads;

namespace Kmg.Lumini.LeadGen.Web.Leads;

/// <summary>
/// The Leads list page's sort: the order being chosen, kept apart from the order the list was
/// last asked for.
/// </summary>
/// <remarks>
/// Choosing <see cref="Order"/> changes nothing the list shows; the order moves only with the
/// filters it sits beside - <see cref="LeadReferenceFilterState.Apply"/> applies it,
/// <see cref="LeadReferenceFilterState.Clear"/> and a change of context put it back to
/// <see cref="LeadSortOrder.CreatedNewest"/>, the server's default - so the list keeps one fetch
/// path and paging or a retry keeps the order it was applied with. The server orders every page;
/// the page never reorders rows itself (spec LG-032, R3, R4).
/// </remarks>
public sealed class LeadSortState
{
    /// <summary>The orders the page offers, in the order the select lists them.</summary>
    public static IReadOnlyList<LeadSortOrder> Options { get; } =
        [LeadSortOrder.CreatedNewest, LeadSortOrder.CreatedOldest, LeadSortOrder.UpdatedNewest];

    /// <summary>The order being chosen.</summary>
    public LeadSortOrder Order { get; set; } = LeadSortOrder.CreatedNewest;

    /// <summary>The order the list was last asked for.</summary>
    public LeadSortOrder AppliedOrder { get; private set; } = LeadSortOrder.CreatedNewest;

    /// <summary>Makes the chosen order the applied one; an order the server does not know is not sent.</summary>
    public void Apply()
    {
        AppliedOrder = Enum.IsDefined(Order) ? Order : LeadSortOrder.CreatedNewest;
        Order = AppliedOrder;
    }

    /// <summary>Puts both the chosen and the applied order back to the default.</summary>
    public void Clear()
    {
        Order = LeadSortOrder.CreatedNewest;
        AppliedOrder = LeadSortOrder.CreatedNewest;
    }
}
