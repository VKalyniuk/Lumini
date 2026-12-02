using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Access.Sdk.Applications.Commands;
using Kmg.Lumini.Access.Sdk.Applications.Queries;
using Kmg.Lumini.Access.Sdk.Applications;
using Refit;

namespace Kmg.Lumini.Access.Sdk;

[RestResource(ApplicationEndpoints.Resource)]
public interface IApplicationApi : IAccessApi
{
    [Get(ApplicationEndpoints.GetTypes)]
    Task<Result<List<ApplicationTypeDto>>> GetTypesAsync(CancellationToken cancellationToken = default);

    [Get(ApplicationEndpoints.GetList)]
    Task<Result<PaginatedList<ApplicationDto>>> GetListAsync([Query] GetApplicationsQuery query, CancellationToken cancellationToken = default);

    [Get(ApplicationEndpoints.GetById)]
    Task<Result<ApplicationDto?>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    [Get(ApplicationEndpoints.Exists)]
    Task<Result<bool>> ExistsAsync(Guid id, CancellationToken cancellationToken = default);

    [Post(ApplicationEndpoints.Create)]
    Task<Result<Guid>> CreateAsync([Body] CreateApplicationCommand command, CancellationToken cancellationToken = default);

    [Put(ApplicationEndpoints.Update)]
    Task<Result> UpdateAsync(Guid id, [Body] UpdateApplicationCommand command, CancellationToken cancellationToken = default);

    [Delete(ApplicationEndpoints.Delete)]
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public static class ApplicationEndpoints
{
    public const string Resource = "applications";

    public const string GetTypes = "/types";

    public const string GetList = "";

    public const string GetById = "/{id}";

    public const string Exists = "/{id}/exists";

    public const string Create = "";

    public const string Update = "/{id}";

    public const string Delete = "/{id}";
}
