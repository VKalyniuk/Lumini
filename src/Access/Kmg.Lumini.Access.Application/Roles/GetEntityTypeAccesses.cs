using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Sdk.Roles;
using Kmg.Lumini.Access.Sdk.Roles.Queries;

namespace Kmg.Lumini.Access.Application.Roles;

/// <summary>Returns the hardcoded entity-type-access catalog; no database access.</summary>
internal sealed class GetEntityTypeAccesses : IQueryHandler<GetEntityTypeAccessesQuery, List<EntityTypeAccessDto>>
{
    public Task<List<EntityTypeAccessDto>> Handle(GetEntityTypeAccessesQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(EntityTypeAccess.All
            .Select(entityType => new EntityTypeAccessDto(entityType.Id, entityType.Name))
            .ToList());
}
