using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Sdk.Applications;
using Kmg.Lumini.Access.Sdk.Applications.Queries;

namespace Kmg.Lumini.Access.Application.Applications;

/// <summary>
/// Returns the application types an application can be created with: the hardcoded catalog
/// minus single-instance types. No database access.
/// </summary>
internal sealed class GetTypes : IQueryHandler<GetApplicationTypesQuery, List<ApplicationTypeDto>>
{
    public Task<List<ApplicationTypeDto>> Handle(GetApplicationTypesQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(ApplicationType.All
            .Where(type => !type.IsSingleInstance)
            .Select(type => new ApplicationTypeDto(type.Id, type.Name))
            .ToList());
}
