namespace Kmg.Lumini.LeadGenSearch.Sdk.Leads;

/// <summary>The order the Leads list page is cut from; every order then sorts by id.</summary>
/// <remarks>
/// Zero is the default, so a caller that names no order keeps the newest-saved-first list
/// (spec LG-032, R1).
/// </remarks>
public enum LeadSortOrder
{
    /// <summary>The most recently saved leads first.</summary>
    CreatedNewest = 0,

    /// <summary>The earliest saved leads first.</summary>
    CreatedOldest = 1,

    /// <summary>The most recently updated leads first.</summary>
    UpdatedNewest = 2,
}
