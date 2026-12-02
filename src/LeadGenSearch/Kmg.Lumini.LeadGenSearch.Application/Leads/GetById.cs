using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.LeadGenSearch.Application.Database;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Queries;

namespace Kmg.Lumini.LeadGenSearch.Application.Leads;

/// <summary>
/// Fetches a saved lead by id: its references, its triage and a Maps link, or null when it is
/// gone (spec LG-008, rules 10 and 14).
/// </summary>
/// <remarks>
/// Not a list page: the gate has already checked this lead's organization against the caller's
/// reach, and refused an unknown id, so null covers only a lead deleted between the gate and
/// this read. Lead Read is enough: nothing of the source search is read beyond its id, and the
/// business identity is reached only through this lead, never looked up on its own.
/// </remarks>
internal sealed class GetById(IReadDb db) : IQueryHandler<GetLeadByIdQuery, LeadDto?>
{
    public async Task<LeadDto?> Handle(GetLeadByIdQuery request, CancellationToken cancellationToken)
    {
        // The paginated helper keeps this provider-agnostic across a real EF context and an
        // in-memory IQueryable in unit tests.
        var found = await db.Leads
            .Where(lead => lead.Id == request.Id)
            .Join(
                db.BusinessIdentities,
                lead => lead.BusinessId,
                business => business.Id,
                (lead, business) => new { Lead = lead, business.Source, business.SourcePlaceId })
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        if (found.Items.Count == 0)
        {
            return null;
        }

        var row = found.Items[0];
        var lead = row.Lead;

        return new LeadDto(
            lead.Id,
            lead.OrganizationId,
            lead.BusinessId,
            row.Source,
            row.SourcePlaceId,
            LeadMapsLink.For(row.SourcePlaceId),
            (LeadStatus)(int)lead.Status,
            lead.CreatedAt,
            lead.UpdatedAt,
            lead.SourceSearchId,
            lead.Note);
    }
}
