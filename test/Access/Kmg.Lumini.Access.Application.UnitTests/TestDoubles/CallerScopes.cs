using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;

namespace Kmg.Lumini.Access.Application.UnitTests.TestDoubles;

/// <summary>
/// Caller scopes for tests that are about something other than scoping.
/// </summary>
internal static class CallerScopes
{
    /// <summary>
    /// A caller who reaches exactly these organizations, the first being their membership's:
    /// where they stand, and where their rights apply.
    /// </summary>
    public static ICallerScope Seeing(params Guid[] organizations)
    {
        var scope = Substitute.For<ICallerScope>();
        scope.ReachableOrganizationsAsync(Arg.Any<CancellationToken>()).Returns(organizations.AsQueryable());
        scope.ActiveOrganizationAsync(Arg.Any<CancellationToken>())
            .Returns((OrganizationId?)new OrganizationId(organizations.FirstOrDefault()));

        WithPermissions(scope, new OrganizationId(organizations.FirstOrDefault()), Holding(AccessType.Write));

        return scope;
    }

    /// <summary>A caller holding <paramref name="level"/> over every known entity type.</summary>
    public static IEnumerable<(int EntityTypeAccessId, AccessType Access)> Holding(AccessType level) =>
        EntityTypeAccess.All.Select(entityType => (entityType.Id, level));

    /// <summary>A caller holding exactly these grants, and nothing else.</summary>
    public static ICallerScope Holding(Guid organization, params (int EntityTypeAccessId, AccessType Access)[] grants)
    {
        var scope = Seeing(organization);
        WithPermissions(scope, new OrganizationId(organization), grants);

        return scope;
    }

    private static void WithPermissions(
        ICallerScope scope,
        OrganizationId membership,
        IEnumerable<(int EntityTypeAccessId, AccessType Access)> grants)
    {
        scope.PermissionsAsync(Arg.Any<CancellationToken>())
            .Returns(EffectivePermissions.From(membership.Value, grants));
    }
}
