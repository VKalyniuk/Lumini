using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Access.Application.Applications.ReadModels;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Sdk.Applications;
using Kmg.Lumini.Access.Sdk.Applications.Queries;

namespace Kmg.Lumini.Access.Application.Applications;

/// <summary>
/// The Applications list page: the applications of the caller's active organization itself,
/// not of the organizations below it, ordered by name. The type name is resolved from the
/// hardcoded catalog after materialization (it is not a stored column), so the projection
/// happens in memory over the fetched page.
/// </summary>
/// <remarks>
/// The active organization always lies within the caller's reach, so this only ever narrows
/// what the caller sees. With no active organization the page is empty; the gate refuses
/// such a caller before this runs, so that is a guard rather than a path.
/// </remarks>
internal sealed class Get(IReadDb db, ICallerScope scope) : IPaginatedQueryHandler<GetApplicationsQuery, ApplicationDto>
{
    public async Task<PaginatedList<ApplicationDto>> Handle(GetApplicationsQuery request, CancellationToken cancellationToken)
    {
        var active = (await scope.ActiveOrganizationAsync(cancellationToken))?.Value;

        var page = await db.Applications
            .Where(application => active != null && application.OrganizationId == active)
            .OrderBy(application => application.Name)
            .ToPaginatedListAsync(request.Skip, request.Take, cancellationToken);

        var items = page.Items.Select(ToDto).ToList();
        return PaginatedList<ApplicationDto>.Create(items, page.Skip, page.Take, page.TotalCount);
    }

    private static ApplicationDto ToDto(ApplicationReadModel application) =>
        new(
            application.Id,
            application.OrganizationId,
            application.TypeId,
            ApplicationType.FromId(application.TypeId)?.Name ?? string.Empty,
            application.Name,
            application.Settings);
}
