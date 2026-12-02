using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.LeadGenSearch.Application.Businesses;
using Kmg.Lumini.LeadGenSearch.Application.Database;
using Kmg.Lumini.LeadGenSearch.Domain.Businesses;
using Kmg.Lumini.LeadGenSearch.Domain.Leads;
using Kmg.Lumini.LeadGenSearch.Domain.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;

namespace Kmg.Lumini.LeadGenSearch.Application.Leads;

/// <summary>
/// Saves the business at a rank of a stored search as a lead of the organization the request
/// names, or of the caller's active organization when it names none (spec LG-008, rules 2 to 6
/// and 13).
/// </summary>
/// <remarks>
/// <para>
/// The gate has already checked Lead Write over the target. Before anything about the source is
/// read, the caller must also be allowed to read that search, asked of the same gate as a
/// <see cref="GetSearchByIdQuery"/>: Lead Write grants no Search Read, and a refusal says nothing
/// about whether the search exists. The source and place id are then taken from the stored
/// result at the rank, never from the browser, and no source is called.
/// </para>
/// <para>
/// A lead the organization already holds for the business is answered as already saved and left
/// as it is. Otherwise the identity, when new, and the lead are staged together, and the command's
/// one commit stores both. A concurrent save that commits first fails that commit with a
/// conflict, which goes to the caller as it is: nothing here catches or repeats it.
/// </para>
/// </remarks>
internal sealed class SaveLead(
    IRequestAuthorizer authorizer,
    IReadDb db,
    IBusinessIdentityRepository identities,
    ILeadRepository leads,
    ICallerContext callerContext,
    TimeProvider clock) : ICommandHandler<SaveLeadCommand, SaveLeadResultDto>
{
    public async Task<SaveLeadResultDto> Handle(SaveLeadCommand request, CancellationToken cancellationToken)
    {
        if (request.SourceSearchId == Guid.Empty)
        {
            throw new ArgumentException("Choose the search the business was found in.");
        }

        if (request.Rank < 1)
        {
            throw new ArgumentException("Choose a business by its rank in the search, starting at 1.");
        }

        // The same per-request context the gate resolved null from, so both mean one organization.
        var organizationId = request.OrganizationId
            ?? await callerContext.ActiveOrganizationAsync(cancellationToken)
            ?? throw new ForbiddenException("The caller has no membership in this application.");

        // Asked before the search is read, so a caller who may not read it learns nothing of it.
        await authorizer.AuthorizeAsync(new GetSearchByIdQuery { Id = request.SourceSearchId }, cancellationToken);

        var searches = await db.Searches
            .Where(search => search.Id == request.SourceSearchId)
            .Select(search => search.OrganizationId)
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        // The gate found the search, so a missing one was deleted after it looked.
        if (searches.Items.Count == 0)
        {
            throw new NotFoundException("The search is no longer available.");
        }

        if (searches.Items[0] != organizationId)
        {
            throw new ForbiddenException("A lead can only be saved from a search of the same organization.");
        }

        var results = await db.SearchResults
            .Where(result => result.SearchId == request.SourceSearchId && result.Rank == request.Rank)
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        if (results.Items.Count == 0)
        {
            throw new NotFoundException($"The search has no business at rank {request.Rank}.");
        }

        var found = results.Items[0];
        var identity = await identities.FindBySourcePlaceAsync(found.Source, found.SourcePlaceId, cancellationToken);
        if (identity is null)
        {
            identity = BusinessIdentity.Create(found.Source, found.SourcePlaceId);
            await identities.AddAsync(identity, cancellationToken);
        }
        else if (await leads.FindByOrganizationAndBusinessAsync(organizationId, identity.Id, cancellationToken) is { } existing)
        {
            // A normal duplicate: nothing is staged, so the commit stores nothing.
            return new SaveLeadResultDto(existing.Id.Value, SaveLeadOutcome.AlreadySaved);
        }

        var lead = Lead.Create(organizationId, identity.Id, new SearchId(request.SourceSearchId), clock);
        await leads.AddAsync(lead, cancellationToken);

        return new SaveLeadResultDto(lead.Id.Value, SaveLeadOutcome.Added);
    }
}
