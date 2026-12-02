using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Organizations.Queries;

namespace Kmg.Lumini.Access.Application.Organizations;

/// <summary>
/// Fetches a single organization by id, resolving its direct parent from the closure
/// table. Returns null when no organization has that id.
/// </summary>
internal sealed class GetById(IReadDb db, ICallerScope scope) : IQueryHandler<GetOrganizationByIdQuery, OrganizationDto?>
{
    public async Task<OrganizationDto?> Handle(GetOrganizationByIdQuery request, CancellationToken cancellationToken)
    {
        // Reuse the paginated helper (take 1) so this is provider-agnostic: it uses
        // EF async materialization against a real context and synchronous evaluation
        // against an in-memory IQueryable in unit tests.
        // Out of scope answers not-found, not forbidden: saying a thing exists but is
        // none of your business is a way of answering the question you refused.
        var visible = await scope.ReachableOrganizationsAsync(cancellationToken);

        var page = await db.Organizations
            .Where(organization => organization.Id == request.Id && visible.Contains(organization.Id))
            .Select(organization => new OrganizationDto(
                organization.Id,
                organization.Name,
                organization.Level,
                db.OrganizationClosures
                    .Where(closure => closure.DescendantId == organization.Id && closure.Depth == 1)
                    .Select(closure => (Guid?)closure.AncestorId)
                    .FirstOrDefault()))
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        return page.Items.FirstOrDefault();
    }
}
