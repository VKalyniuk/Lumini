namespace Kmg.Lumini.LeadGenSearch.Sdk.Leads;

/// <summary>Where an organization stands with a lead.</summary>
/// <remarks>
/// Mirrors the LeadGenSearch domain's own status by value and name. Any status may follow any
/// other.
/// </remarks>
public enum LeadStatus
{
    /// <summary>Just saved; every lead starts here.</summary>
    New = 0,

    /// <summary>Someone is looking into the lead.</summary>
    Reviewing = 1,

    /// <summary>The lead is worth pursuing.</summary>
    Qualified = 2,

    /// <summary>The lead is not worth pursuing.</summary>
    NotInterested = 3,
}
