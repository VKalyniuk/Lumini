using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.LeadGenSearch.Domain.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;

namespace Kmg.Lumini.LeadGenSearch.Application.Leads;

/// <summary>
/// Deletes a lead and its note for good; the pipeline commits the change. The business identity
/// it references and the search it was saved from stay (spec LG-008, rule 9).
/// </summary>
/// <remarks>
/// The gate refuses an unknown target before this runs, so not-found here answers only a lead
/// deleted between the gate and the load.
/// </remarks>
internal sealed class DeleteLead(ILeadRepository leads, TimeProvider clock) : ICommandHandler<DeleteLeadCommand>
{
    public async Task Handle(DeleteLeadCommand request, CancellationToken cancellationToken)
    {
        var lead = await leads.GetByIdAsync(new LeadId(request.Id), cancellationToken)
            ?? throw new NotFoundException($"Lead '{request.Id}' was not found.");

        lead.MarkDeleted(clock);
        leads.Remove(lead);
    }
}
