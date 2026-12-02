namespace Kmg.Lumini.LeadGenSearch.Domain.Leads;

/// <summary>Where an organization stands with a <see cref="Lead"/> (spec LG-008, rule 7).</summary>
/// <remarks>
/// The values are stored and must stay equal to the Sdk's <c>LeadStatus</c> by value and name.
/// Any status may follow any other.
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
