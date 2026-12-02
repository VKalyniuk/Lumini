using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;

namespace Kmg.Lumini.Notifications.Application.EmailTemplates;

/// <summary>
/// Where a template request acts: the caller's active organization, and its path to the root,
/// nearest first (spec 027).
/// </summary>
/// <remarks>
/// The gate resolved both before the handler runs, so this reads them from the same request's
/// memo. With no active organization the gate refuses first; the exception is a guard.
/// </remarks>
internal static class TemplateScope
{
    public static async Task<(Guid Organization, IReadOnlyList<Guid> Path)> OfCallerAsync(
        ICallerContext callerContext,
        IOrganizationAncestry ancestry,
        CancellationToken cancellationToken)
    {
        var active = await callerContext.ActiveOrganizationAsync(cancellationToken)
            ?? throw new ForbiddenException("The caller stands in no organization.");

        return (active, await ancestry.AncestryOfAsync(active, cancellationToken));
    }
}
