using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.LeadGenSearch.Sdk.Leads.Queries;

/// <summary>Fetches a single lead by id, or null when it does not exist.</summary>
[RequiresPermission(EntityType.Lead, AccessType.Read)]
public class GetLeadByIdQuery : IQuery<LeadDto?>, IScopedRequest
{
    public Guid Id { get; set; }

    Guid IScopedRequest.TargetId => Id;
}
