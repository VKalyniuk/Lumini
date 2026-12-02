using Kmg.Lumini.BuildingBlocks.Api.Endpoints;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Queries;

namespace Kmg.Lumini.LeadGenSearch.Api.Endpoints;

/// <summary>
/// The leads (spec LG-008): save one from a stored search, list the active organization's, read
/// one by id, set its triage and delete it.
/// </summary>
internal class Leads : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup($"/api/{LeadEndpoints.Resource}");

        group.MediateGet<GetLeadsQuery>(LeadEndpoints.GetList);
        group.MediateGet<GetLeadByIdQuery>(LeadEndpoints.GetById);
        group.MediatePost<SaveLeadCommand>(LeadEndpoints.Save);
        group.MediatePut<UpdateLeadCommand>(LeadEndpoints.Update);
        group.MediateDelete<DeleteLeadCommand>(LeadEndpoints.Delete);
    }
}
