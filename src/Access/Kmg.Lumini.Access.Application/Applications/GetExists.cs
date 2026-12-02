using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Sdk.Applications.Queries;

namespace Kmg.Lumini.Access.Application.Applications;

/// <summary>
/// Whether an application exists, anywhere. Asks nothing of the caller's scope: the only caller
/// it admits is a service, which reaches nothing and needs to, because the question is about
/// configuration, not about what somebody may see.
/// </summary>
internal sealed class GetExists(IReadDb db) : IQueryHandler<GetApplicationExistsQuery, bool>
{
    public async Task<bool> Handle(GetApplicationExistsQuery request, CancellationToken cancellationToken)
    {
        var page = await db.Applications
            .Where(application => application.Id == request.Id)
            .Select(application => application.Id)
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        return page.Items.Count > 0;
    }
}
