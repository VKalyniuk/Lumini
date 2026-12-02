using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Access.Sdk.Organizations.Commands;
using Kmg.Lumini.Access.Sdk.Organizations.Queries;
using Kmg.Lumini.Access.Sdk.Organizations;
using Refit;

namespace Kmg.Lumini.Access.Sdk;

[RestResource(OrganizationEndpoints.Resource)]
public interface IOrganizationApi : IAccessApi
{
    [Get(OrganizationEndpoints.GetList)]
    Task<Result<PaginatedList<OrganizationNodeDto>>> GetListAsync([Query] GetOrganizationsQuery query, CancellationToken cancellationToken = default);

    [Get(OrganizationEndpoints.GetById)]
    Task<Result<OrganizationDto?>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    [Post(OrganizationEndpoints.Create)]
    Task<Result<Guid>> CreateAsync([Body] CreateOrganizationCommand command, CancellationToken cancellationToken = default);

    [Put(OrganizationEndpoints.Update)]
    Task<Result> UpdateAsync(Guid id, [Body] UpdateOrganizationCommand command, CancellationToken cancellationToken = default);

    [Delete(OrganizationEndpoints.Delete)]
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public static class OrganizationEndpoints
{
    public const string Resource = "organizations";

    public const string GetList = "";

    public const string GetById = "/{id}";

    public const string Create = "";

    public const string Update = "/{id}";

    public const string Delete = "/{id}";
}
