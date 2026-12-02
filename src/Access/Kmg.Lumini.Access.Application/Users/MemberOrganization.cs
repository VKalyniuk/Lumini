using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Domain.Organizations;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// The organization a membership command names, answered only when it lies within the
/// caller's reach. One rule for every membership command, so none of them can hand a user
/// reach into - or take it out of - a branch the caller cannot reach themselves.
/// </summary>
internal static class MemberOrganization
{
    /// <summary>Whether the caller can see the organization.</summary>
    /// <exception cref="NotFoundException">
    /// The caller cannot see it: answered like one that does not exist.
    /// </exception>
    public static Task EnsureVisibleAsync(
        ICallerScope callerScope,
        Guid organizationId,
        CancellationToken cancellationToken) =>
        EnsureVisibleAsync(callerScope, organizationId, $"Organization '{organizationId}' was not found.", cancellationToken);

    /// <summary>
    /// Whether the caller can see the organization, answering <paramref name="notFound"/>
    /// when not - for a command whose not-found must read the same as its other not-founds.
    /// </summary>
    /// <exception cref="NotFoundException">The caller cannot see it.</exception>
    public static async Task EnsureVisibleAsync(
        ICallerScope callerScope,
        Guid organizationId,
        string notFound,
        CancellationToken cancellationToken)
    {
        var visible = await callerScope.ReachableOrganizationsAsync(cancellationToken);

        if (!await visible.Where(id => id == organizationId).AnyAsync(cancellationToken))
        {
            throw new NotFoundException(notFound);
        }
    }

    /// <summary>The organization, with its ancestry, once the caller is known to see it.</summary>
    /// <exception cref="NotFoundException">The caller cannot see it, or it does not exist.</exception>
    public static async Task<Organization> VisibleAsync(
        ICallerScope callerScope,
        IOrganizationRepository organizations,
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        await EnsureVisibleAsync(callerScope, organizationId, cancellationToken);

        return await organizations.GetByIdAsync(new OrganizationId(organizationId), cancellationToken)
            ?? throw new NotFoundException($"Organization '{organizationId}' was not found.");
    }
}
