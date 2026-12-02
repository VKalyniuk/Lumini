using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.HttpClient;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Access.Sdk.Roles.Commands;
using Kmg.Lumini.Access.Sdk.Roles.Queries;
using Kmg.Lumini.Access.Sdk.Roles;
using Refit;

namespace Kmg.Lumini.Access.Sdk;

[RestResource(RoleEndpoints.Resource)]
public interface IRoleApi : IAccessApi
{
    [Get(RoleEndpoints.GetEntityTypeAccesses)]
    Task<Result<List<EntityTypeAccessDto>>> GetEntityTypeAccessesAsync(CancellationToken cancellationToken = default);

    [Get(RoleEndpoints.GetList)]
    Task<Result<PaginatedList<RoleDto>>> GetListAsync([Query] GetRolesQuery query, CancellationToken cancellationToken = default);

    [Get(RoleEndpoints.GetById)]
    Task<Result<RoleDto?>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    [Post(RoleEndpoints.Create)]
    Task<Result<Guid>> CreateAsync([Body] CreateRoleCommand command, CancellationToken cancellationToken = default);

    [Put(RoleEndpoints.Update)]
    Task<Result> UpdateAsync(Guid id, [Body] UpdateRoleCommand command, CancellationToken cancellationToken = default);

    [Delete(RoleEndpoints.Delete)]
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public static class RoleEndpoints
{
    public const string Resource = "roles";

    public const string GetEntityTypeAccesses = "/entity-type-accesses";

    public const string GetList = "";

    public const string GetById = "/{id}";

    public const string Create = "";

    public const string Update = "/{id}";

    public const string Delete = "/{id}";
}
