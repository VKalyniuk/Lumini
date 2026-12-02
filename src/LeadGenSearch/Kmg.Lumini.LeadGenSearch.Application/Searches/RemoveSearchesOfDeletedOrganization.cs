using Kmg.Lumini.Access.Sdk.Messages;
using Kmg.Lumini.BuildingBlocks.Application.Messaging;
using Kmg.Lumini.LeadGenSearch.Application.Leads;

namespace Kmg.Lumini.LeadGenSearch.Application.Searches;

/// <summary>
/// Access deleted an organization: its leads go with it, then its searches, and their results
/// with them by the database's cascade. Its usage counters stay; they hold no content. The
/// business identities its leads referenced stay too: they are shared and hold no content.
/// </summary>
/// <remarks>
/// A message handler, not a command: no gate runs, because the deletion was authorized in Access,
/// where it happened. It does exactly what the message says - removes that organization's leads
/// and searches, and nothing else. Leads are removed first because each references the search it
/// was saved from (spec LG-008, rule 12). Each lead is marked deleted before it is removed, so its
/// <c>LeadDeletedDomainEvent</c> is raised as on any other deletion. The bus commits the change
/// once, with the inbox record.
/// </remarks>
internal sealed class RemoveSearchesOfDeletedOrganization(
    ILeadRepository leads,
    ISearchRepository searches,
    TimeProvider clock)
    : IMessageHandler<OrganizationDeletedMessage>
{
    public async Task Handle(OrganizationDeletedMessage message, CancellationToken cancellationToken)
    {
        foreach (var lead in await leads.ListByOrganizationAsync(message.OrganizationId, cancellationToken))
        {
            lead.MarkDeleted(clock);
            leads.Remove(lead);
        }

        foreach (var search in await searches.ListByOrganizationAsync(message.OrganizationId, cancellationToken))
        {
            searches.Remove(search);
        }
    }
}
