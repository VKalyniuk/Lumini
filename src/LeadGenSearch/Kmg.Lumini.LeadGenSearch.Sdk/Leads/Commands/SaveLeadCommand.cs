using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;

/// <summary>
/// Saves the business at <see cref="Rank"/> of the stored search <see cref="SourceSearchId"/> as
/// a lead of the organization. Answers with the lead's id and whether it was added or already
/// saved.
/// </summary>
/// <remarks>
/// It carries no business content, status or note: the reference is derived from the stored
/// search, and the caller must also be allowed to read that search.
/// </remarks>
[RequiresPermission(EntityType.Lead, AccessType.Write)]
public class SaveLeadCommand : ICommand<SaveLeadResultDto>, IOrganizationScopedRequest
{
    /// <summary>The stored search the business was found in.</summary>
    public Guid SourceSearchId { get; set; }

    /// <summary>The business's rank in that search's results.</summary>
    public int Rank { get; set; }

    /// <summary>
    /// The Access organization the lead belongs to, or <c>null</c> for the caller's active
    /// organization. Checked by the gate like any other target.
    /// </summary>
    public Guid? OrganizationId { get; set; }

    Guid? IOrganizationScopedRequest.TargetOrganizationId => OrganizationId;
}
