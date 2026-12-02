using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Sdk.Applications;
using Kmg.Lumini.Access.Sdk.Applications.Queries;

namespace Kmg.Lumini.Access.Application.Applications;

/// <summary>Fetches a single application by id, resolving its type name from the catalog.</summary>
internal sealed class GetById(IReadDb db, ICallerScope scope) : IQueryHandler<GetApplicationByIdQuery, ApplicationDto?>
{
    public async Task<ApplicationDto?> Handle(GetApplicationByIdQuery request, CancellationToken cancellationToken)
    {
        // Reuse the paginated helper (take 1) so this is provider-agnostic across a real
        // EF context and an in-memory IQueryable in unit tests.
        // Out of scope answers not-found, not forbidden.
        var visible = await scope.ReachableOrganizationsAsync(cancellationToken);

        var page = await db.Applications
            .Where(application => application.Id == request.Id && visible.Contains(application.OrganizationId))
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        var application = page.Items.FirstOrDefault();
        if (application is null)
        {
            return null;
        }

        return new ApplicationDto(
            application.Id,
            application.OrganizationId,
            application.TypeId,
            ApplicationType.FromId(application.TypeId)?.Name ?? string.Empty,
            application.Name,
            application.Settings);
    }
}
