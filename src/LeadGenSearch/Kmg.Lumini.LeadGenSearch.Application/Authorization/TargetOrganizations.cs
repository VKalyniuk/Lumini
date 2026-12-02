using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.LeadGenSearch.Application.Database;

namespace Kmg.Lumini.LeadGenSearch.Application.Authorization;

/// <summary>
/// Which organization a LeadGenSearch entity belongs to, for the gate. Only this service knows
/// where its searches and leads are; the ancestry of the answer comes from the shared cache, or
/// from Access on a miss.
/// </summary>
/// <remarks>
/// Every other entity type resolves to none, which nothing passes: no LeadGenSearch contract
/// names one, and a target of a type this service does not own is not one it can place. An
/// unknown search or lead resolves to none too, so the gate refuses it without saying it does
/// not exist. A search's id asked about as a lead, or the other way round, is unknown.
/// </remarks>
internal sealed class TargetOrganizations(IReadDb db) : ITargetOrganizations
{
    public async Task<IReadOnlyCollection<Guid>> ResolveAsync(
        int entityTypeId,
        Guid targetId,
        CancellationToken cancellationToken = default)
    {
        var owners = (EntityType)entityTypeId switch
        {
            EntityType.Search => db.Searches
                .Where(search => search.Id == targetId)
                .Select(search => search.OrganizationId),
            EntityType.Lead => db.Leads
                .Where(lead => lead.Id == targetId)
                .Select(lead => lead.OrganizationId),
            _ => null,
        };

        if (owners is null)
        {
            return [];
        }

        var page = await owners.ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        return page.Items.Count == 0 ? [] : [page.Items[0]];
    }
}
