using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;

/// <summary>
/// Sets a lead's triage: its status and its optional note. Its organization, business and source
/// never change.
/// </summary>
[RequiresPermission(EntityType.Lead, AccessType.Write)]
public class UpdateLeadCommand : IUpdateCommand, IScopedRequest
{
    public Guid Id { get; set; }

    public LeadStatus Status { get; set; }

    /// <summary>Plain text of at most 4,000 characters after trimming; blank clears it.</summary>
    public string? Note { get; set; }

    Guid IScopedRequest.TargetId => Id;
}
