using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Roles.Commands;
using Kmg.Lumini.Access.Sdk.Users.Commands;
using DomainAccessType = Kmg.Lumini.BuildingBlocks.Domain.Authorization.AccessType;
using IRoleRepository = Kmg.Lumini.Access.Application.Roles.IRoleRepository;
using RolesCreate = Kmg.Lumini.Access.Application.Roles.Create;
using RolesUpdate = Kmg.Lumini.Access.Application.Roles.Update;
using SdkAccessType = Kmg.Lumini.BuildingBlocks.Sdk.Authorization.AccessType;

namespace Kmg.Lumini.Access.Application.UnitTests.Authorization;

// Role / Write used to mean full administration inside a subtree: create a role granting
// everything, assign it to yourself. The guard holds where a role's content is decided -
// creating it and changing its grants. Assigning an existing role is deliberately not
// guarded: an assigner may hand out more than they hold, an escalation accepted knowingly.
public class GrantGuardTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly OrganizationId AcmeId = new(Acme);

    private static IOrganizationRepository OrganizationExists()
    {
        var organizations = Substitute.For<IOrganizationRepository>();
        organizations
            .GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>())
            .Returns(Organization.CreateRoot());

        return organizations;
    }

    private static IRoleRepository Holding(Role role)
    {
        var roles = Substitute.For<IRoleRepository>();
        roles.GetByIdAsync(Arg.Any<RoleId>(), Arg.Any<CancellationToken>()).Returns(role);

        return roles;
    }

    private static List<RoleAccessInput> Granting(int entityTypeAccessId, SdkAccessType access) =>
        [new RoleAccessInput { EntityTypeAccessId = entityTypeAccessId, Access = access }];

    [Fact]
    public async Task CreateRole_WithAGrantTheCallerDoesNotHold_ThrowsForbidden()
    {
        // The caller may read users. They may not create a role that writes them.
        var roles = Substitute.For<IRoleRepository>();
        var caller = CallerScopes.Holding(Acme, (EntityTypeAccess.User.Id, DomainAccessType.Read));
        var handler = new RolesCreate(roles, OrganizationExists(), caller);

        await Should.ThrowAsync<ForbiddenException>(() => handler.Handle(
            new CreateRoleCommand
            {
                OrganizationId = Acme,
                Name = "Escalation",
                Accesses = Granting(EntityTypeAccess.User.Id, SdkAccessType.Write)
            },
            CancellationToken.None));

        await roles.DidNotReceive().AddAsync(Arg.Any<Role>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateRole_WithGrantsTheCallerHolds_Succeeds()
    {
        // Holding Write covers granting Read: the ladder works downwards here too.
        var roles = Substitute.For<IRoleRepository>();
        var caller = CallerScopes.Holding(Acme, (EntityTypeAccess.User.Id, DomainAccessType.Write));
        var handler = new RolesCreate(roles, OrganizationExists(), caller);

        await handler.Handle(
            new CreateRoleCommand
            {
                OrganizationId = Acme,
                Name = "Auditor",
                Accesses = Granting(EntityTypeAccess.User.Id, SdkAccessType.Read)
            },
            CancellationToken.None);

        await roles.Received(1).AddAsync(Arg.Any<Role>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateRole_RaisingAGrantAboveTheCallersOwn_ThrowsForbidden()
    {
        // Guarding creation alone would leave this door open.
        var role = Role.Create(AcmeId, "Auditor");
        var caller = CallerScopes.Holding(Acme, (EntityTypeAccess.User.Id, DomainAccessType.Read));
        var handler = new RolesUpdate(Holding(role), caller);

        await Should.ThrowAsync<ForbiddenException>(() => handler.Handle(
            new UpdateRoleCommand
            {
                Id = role.Id.Value,
                Name = "Auditor",
                Accesses = Granting(EntityTypeAccess.User.Id, SdkAccessType.Write)
            },
            CancellationToken.None));

        role.Accesses.ShouldBeEmpty();
    }
}
