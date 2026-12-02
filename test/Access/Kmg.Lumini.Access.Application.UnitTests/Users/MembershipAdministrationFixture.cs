using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Users;
using IApplicationRepository = Kmg.Lumini.Access.Application.Applications.IApplicationRepository;
using IOrganizationRepository = Kmg.Lumini.Access.Application.Organizations.IOrganizationRepository;
using IRoleRepository = Kmg.Lumini.Access.Application.Roles.IRoleRepository;
using DomainApplication = Kmg.Lumini.Access.Domain.Applications.Application;

namespace Kmg.Lumini.Access.Application.UnitTests.Users;

/// <summary>
/// A small tree for the membership commands: Platform -> Acme -> Acme NL and Acme BE, and
/// Platform -> Globex. The administrator sees Acme and below; the Platform and Billing applications are
/// installed in the root, a Globex application in Globex. Dana is a member of the Platform
/// at Acme, and of nothing else.
/// </summary>
internal sealed class MembershipAdministrationFixture
{
    public static readonly DateTimeOffset Now = new(2026, 9, 25, 10, 0, 0, TimeSpan.Zero);

    public Organization Platform { get; } = Organization.CreateRoot();

    public Organization Acme { get; }

    public Organization AcmeNetherlands { get; }

    public Organization AcmeBelgium { get; }

    public Organization Globex { get; }

    public DomainApplication PlatformApp { get; }

    public DomainApplication GlobexApp { get; }

    public DomainApplication BillingApp { get; }

    public User Dana { get; }

    public IUserRepository Users { get; } = Substitute.For<IUserRepository>();

    public IApplicationRepository Applications { get; } = Substitute.For<IApplicationRepository>();

    public IOrganizationRepository Organizations { get; } = Substitute.For<IOrganizationRepository>();

    public IRoleRepository Roles { get; } = Substitute.For<IRoleRepository>();

    public ICallerScope Scope { get; }

    public TimeProvider Clock { get; } = Substitute.For<TimeProvider>();

    public MembershipAdministrationFixture()
    {
        Acme = Organization.CreateChild(Platform, "Acme");
        AcmeNetherlands = Organization.CreateChild(Acme, "Acme Netherlands");
        AcmeBelgium = Organization.CreateChild(Acme, "Acme Belgium");
        Globex = Organization.CreateChild(Platform, "Globex");

        PlatformApp = DomainApplication.Create(Platform.Id, ApplicationType.Platform, "Platform", null);
        GlobexApp = DomainApplication.Create(Globex.Id, ApplicationType.Platform, "Globex app", null);
        BillingApp = DomainApplication.Create(Platform.Id, ApplicationType.Platform, "Billing", null);

        Dana = User.Register(PlatformApp, Acme.Id, Path(Acme), "Dana", null, "dana@example.com", UserIdentity.LocalIssuer, "dana", Now.AddDays(-1));

        Users.GetByIdAsync(Dana.Id, Arg.Any<CancellationToken>()).Returns(Dana);

        foreach (var application in new[] { PlatformApp, GlobexApp, BillingApp })
        {
            Applications.GetByIdAsync(application.Id, Arg.Any<CancellationToken>()).Returns(application);
        }

        foreach (var organization in new[] { Platform, Acme, AcmeNetherlands, AcmeBelgium, Globex })
        {
            Organizations.GetByIdAsync(organization.Id, Arg.Any<CancellationToken>()).Returns(organization);
        }

        Scope = CallerScopes.Seeing(Acme.Id.Value, AcmeNetherlands.Id.Value, AcmeBelgium.Id.Value);
        Clock.GetUtcNow().Returns(Now);
    }

    public static IReadOnlyCollection<OrganizationId> Path(Organization organization) =>
        organization.Ancestors.Select(path => path.AncestorId).ToList();

    public AddMembership AddHandler() => new(Users, Applications, Organizations, Scope, Clock);

    public RemoveMembership RemoveHandler() => new(Users, Applications, Scope);

    public MoveMembership MoveHandler(ICallerScope? scope = null) =>
        new(Users, Applications, Organizations, Roles, scope ?? Scope);

    /// <summary>A role the role repository knows about.</summary>
    public Role RoleIn(Organization organization, string name)
    {
        var role = Role.Create(organization.Id, name);
        Roles.GetByIdAsync(role.Id, Arg.Any<CancellationToken>()).Returns(role);
        return role;
    }

    /// <summary>A second user, a member of the Platform at the given organization.</summary>
    public User MemberAt(Organization organization)
    {
        var user = User.Register(PlatformApp, organization.Id, Path(organization), "Otto", null, "otto@example.com", UserIdentity.LocalIssuer, "otto", Now.AddDays(-1));
        Users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        return user;
    }

    /// <summary>Assigns a role on the user's Platform membership, straight on the aggregate.</summary>
    public void Holds(User user, Role role)
    {
        var membership = user.Memberships.Single(held => held.ApplicationId == PlatformApp.Id);
        var roleOrganization = new[] { Platform, Acme, AcmeNetherlands, AcmeBelgium, Globex }.Single(organization => organization.Id == role.OrganizationId);
        var memberOrganization = new[] { Platform, Acme, AcmeNetherlands, AcmeBelgium, Globex }.Single(organization => organization.Id == membership.OrganizationId);
        user.AssignRole(PlatformApp.Id, role, Path(roleOrganization), Path(memberOrganization));
    }
}
