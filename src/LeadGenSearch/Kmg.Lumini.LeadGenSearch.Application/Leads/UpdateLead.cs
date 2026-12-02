using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.LeadGenSearch.Domain.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;

namespace Kmg.Lumini.LeadGenSearch.Application.Leads;

/// <summary>
/// Sets a lead's triage - its status and note - and nothing else; the pipeline commits the
/// change (spec LG-008, rules 7 and 8).
/// </summary>
/// <remarks>
/// The gate refuses an unknown target before this runs, so not-found here answers only a lead
/// deleted between the gate and the load. The lead normalizes the note and ignores a change to
/// what it already holds.
/// </remarks>
internal sealed class UpdateLead(ILeadRepository leads, TimeProvider clock) : ICommandHandler<UpdateLeadCommand>
{
    public async Task Handle(UpdateLeadCommand request, CancellationToken cancellationToken)
    {
        var lead = await leads.GetByIdAsync(new LeadId(request.Id), cancellationToken)
            ?? throw new NotFoundException($"Lead '{request.Id}' was not found.");

        // The Sdk status mirrors the domain's by value; an undefined one is refused by the lead.
        lead.UpdateTriage((LeadStatus)(int)request.Status, request.Note, clock);
    }
}
