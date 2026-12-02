using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Kmg.Lumini.Access.Application.Roles.ReadModels;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Users;

namespace Kmg.Lumini.Access.Application.UnitTests.Users;

/// <summary>
/// A tree deep enough to have an edge of reach, a membership nested inside another, and
/// organizations outside reach, for the reads that draw the organization switcher.
/// </summary>
/// <remarks>
/// <code>
/// Platform
///   Acme
///     Acme Belgium
///     Acme Netherlands
///       Amsterdam
///   Globex
///     Globex Labs
///   Initech
/// </code>
/// Dana is owned by Globex and holds no role. The closure table is derived from the parents,
/// so it cannot disagree with them.
/// </remarks>
internal static class ReachFixture
{
    public static readonly Guid Platform = new("00000000-0000-0000-0000-000000000001");
    public static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    public static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    public static readonly Guid AcmeBelgium = new("0a000000-0000-0000-0000-000000000003");
    public static readonly Guid Amsterdam = new("0a000000-0000-0000-0000-000000000004");
    public static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");
    public static readonly Guid GlobexLabs = new("0b000000-0000-0000-0000-000000000002");
    public static readonly Guid Initech = new("0c000000-0000-0000-0000-000000000001");
    public static readonly Guid Unknown = new("0f000000-0000-0000-0000-000000000001");
    public static readonly Guid DanaId = new("0d000000-0000-0000-0000-000000000001");
    public static readonly Guid PlatformApp = new("a2000000-0000-0000-0000-000000000001");
    public static readonly Guid BillingApp = new("a2000000-0000-0000-0000-000000000002");

    private static readonly (Guid Id, string Name, Guid? Parent)[] Organizations =
    [
        (Platform, "Platform", null),
        (Acme, "Acme", Platform),
        (AcmeNetherlands, "Acme Netherlands", Acme),
        (AcmeBelgium, "Acme Belgium", Acme),
        (Amsterdam, "Amsterdam", AcmeNetherlands),
        (Globex, "Globex", Platform),
        (GlobexLabs, "Globex Labs", Globex),
        (Initech, "Initech", Platform)
    ];

    public static UserMembershipReadModel Member(Guid organization, Guid? application = null) =>
        new() { UserId = DanaId, ApplicationId = application ?? PlatformApp, OrganizationId = organization };

    /// <summary>The tree above with the given memberships, plus any extra organizations.</summary>
    public static IReadDb Tree(UserMembershipReadModel[] memberships, params (Guid Id, string Name, Guid Parent)[] extra)
    {
        var all = Organizations
            .Concat(extra.Select(organization => (organization.Id, organization.Name, Parent: (Guid?)organization.Parent)))
            .ToList();
        var parentOf = all.ToDictionary(organization => organization.Id, organization => organization.Parent);

        var closures = new List<OrganizationClosureReadModel>();
        var organizations = new List<OrganizationReadModel>();
        foreach (var (id, name, _) in all)
        {
            var depth = 0;
            for (Guid? ancestor = id; ancestor is { } current; ancestor = parentOf[current])
            {
                closures.Add(new OrganizationClosureReadModel { AncestorId = current, DescendantId = id, Depth = depth });
                depth++;
            }

            organizations.Add(new OrganizationReadModel { Id = id, Name = name, Level = depth });
        }

        var db = Substitute.For<IReadDb>();
        db.Users.Returns(new[] { new UserReadModel { Id = DanaId, FirstName = "Dana" } }.AsQueryable());
        db.UserIdentities.Returns(new[]
        {
            new UserIdentityReadModel { UserId = DanaId, Issuer = UserIdentity.LocalIssuer, Subject = "dana" }
        }.AsQueryable());
        db.UserMemberships.Returns(memberships.AsQueryable());
        db.UserRoles.Returns(Array.Empty<UserRoleReadModel>().AsQueryable());
        db.RoleAccesses.Returns(Array.Empty<RoleAccessReadModel>().AsQueryable());
        db.Organizations.Returns(organizations.AsQueryable());
        db.OrganizationClosures.Returns(closures.AsQueryable());

        return db;
    }

    public static IReadDb Tree(params UserMembershipReadModel[] memberships) => Tree(memberships, []);

    public static CallerScope Scope(IReadDb db) => TestDoubles.SharedGate.Scope(Dana(), db);

    /// <summary>
    /// A scope reaching the subtree of every one of <paramref name="roots"/>, as several
    /// memberships in one application would. The domain allows one membership per application,
    /// so only a double can stand for this; the handlers' several-roots logic is tested
    /// against it, scoping itself in CallerScopeTests.
    /// </summary>
    public static ICallerScope Reaching(IReadDb db, params Guid[] roots)
    {
        var scope = Substitute.For<ICallerScope>();
        scope.ReachableOrganizationsAsync(Arg.Any<CancellationToken>()).Returns(_ =>
            db.OrganizationClosures
                .Where(closure => roots.Contains(closure.AncestorId))
                .Select(closure => closure.DescendantId)
                .Distinct());

        return scope;
    }

    public static RequestAuthorizer Authorizer(IReadDb db) => TestDoubles.SharedGate.Authorizer(Dana(), db);

    private static ICallerIdentity Dana()
    {
        var identity = Substitute.For<ICallerIdentity>();
        identity.Current.Returns(new Caller(UserIdentity.LocalIssuer, "dana", PlatformApp));

        return identity;
    }
}
