using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands;

/// <summary>
/// Runs a search for businesses matching <see cref="Query"/> in <see cref="Location"/>, stores
/// it in the organization's history and answers with the live results.
/// </summary>
[RequiresPermission(EntityType.Search, AccessType.Write)]
public class RunSearchCommand : ICommand<SearchRunDto>, IOrganizationScopedRequest
{
    /// <summary>
    /// The Access organization the search belongs to, or <c>null</c> for the caller's active
    /// organization. Checked by the gate like any other target.
    /// </summary>
    public Guid? OrganizationId { get; set; }

    /// <summary>What to search for, such as a kind of business.</summary>
    public string Query { get; set; } = string.Empty;

    /// <summary>Where to search, as free text.</summary>
    public string Location { get; set; } = string.Empty;

    Guid? IOrganizationScopedRequest.TargetOrganizationId => OrganizationId;
}
