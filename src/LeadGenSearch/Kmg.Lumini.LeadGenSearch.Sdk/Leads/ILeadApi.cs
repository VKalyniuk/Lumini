using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Queries;
using Refit;

namespace Kmg.Lumini.LeadGenSearch.Sdk.Leads;

[RestResource(LeadEndpoints.Resource)]
public interface ILeadApi : ILeadGenSearchApi
{
    [Get(LeadEndpoints.GetList)]
    Task<Result<PaginatedList<LeadSummaryDto>>> GetListAsync([Query] GetLeadsQuery query, CancellationToken cancellationToken = default);

    [Get(LeadEndpoints.GetById)]
    Task<Result<LeadDto?>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    [Post(LeadEndpoints.Save)]
    Task<Result<SaveLeadResultDto>> SaveAsync([Body] SaveLeadCommand command, CancellationToken cancellationToken = default);

    [Put(LeadEndpoints.Update)]
    Task<Result> UpdateAsync(Guid id, [Body] UpdateLeadCommand command, CancellationToken cancellationToken = default);

    [Delete(LeadEndpoints.Delete)]
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public static class LeadEndpoints
{
    public const string Resource = "leads";

    public const string GetList = "";

    public const string GetById = "/{id}";

    public const string Save = "";

    public const string Update = "/{id}";

    public const string Delete = "/{id}";
}
