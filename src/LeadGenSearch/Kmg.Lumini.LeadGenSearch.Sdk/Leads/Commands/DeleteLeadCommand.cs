using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;

/// <summary>Deletes a lead and its note for good. The search history it came from stays.</summary>
[RequiresPermission(EntityType.Lead, AccessType.Write)]
public class DeleteLeadCommand : ICommand, IScopedRequest
{
    public Guid Id { get; set; }

    Guid IScopedRequest.TargetId => Id;
}
