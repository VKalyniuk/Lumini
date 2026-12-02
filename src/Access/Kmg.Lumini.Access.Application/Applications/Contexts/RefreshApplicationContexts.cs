using Kmg.Lumini.BuildingBlocks.Application.Applications;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.Access.Application.Database;

namespace Kmg.Lumini.Access.Application.Applications.Contexts;

/// <summary>
/// Writes every application's context straight to the cache, from the read side (spec Q-058, R4).
/// </summary>
/// <remarks>
/// <para>
/// It covers what the after-commit replace cannot: an application just created (its event carries
/// no settings), a replace lost after its commit, and a cache that restarted empty. No MediatR
/// request and no unit of work: it has no caller to authorize and stages nothing.
/// </para>
/// <para>
/// Accepted race: a pass that read before a commit can write the old settings after it, until the
/// next pass.
/// </para>
/// </remarks>
internal sealed class RefreshApplicationContexts(IReadDb db, ICacheService cache) : IApplicationContextRefresh
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var applications = await db.Applications
            .Select(application => new { application.Id, application.Settings })
            .ToPaginatedListAsync(skip: 0, take: int.MaxValue, cancellationToken);

        foreach (var application in applications.Items)
        {
            await cache.SetAsync(
                ApplicationCacheKeys.Context(application.Id),
                new ApplicationContext(application.Id, application.Settings),
                lifetime: null,
                cancellationToken);
        }
    }
}
