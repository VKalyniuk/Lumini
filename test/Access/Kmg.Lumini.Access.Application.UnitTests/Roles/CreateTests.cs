using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Application.Roles;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Sdk.Roles.Commands;
using DomainAccessType = Kmg.Lumini.BuildingBlocks.Domain.Authorization.AccessType;
using SdkAccessType = Kmg.Lumini.BuildingBlocks.Sdk.Authorization.AccessType;
using Create = Kmg.Lumini.Access.Application.Roles.Create;

namespace Kmg.Lumini.Access.Application.UnitTests.Roles;

public class CreateTests
{
    private static readonly Guid AnyOrganization = new("0a000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task Handle_WithNoOrganization_CreatesTheRoleInTheActiveOrganization()
    {
        // The command names nothing, so the only place the organization can come from is the
        // scope: the caller stands in the root.
        var organization = Organization.CreateRoot();
        Role? added = null;
        var roles = Substitute.For<IRoleRepository>();
        var organizations = Substitute.For<IOrganizationRepository>();
        organizations.GetByIdAsync(organization.Id, Arg.Any<CancellationToken>()).Returns(organization);
        await roles.AddAsync(Arg.Do<Role>(role => added = role), Arg.Any<CancellationToken>());
        var handler = new Create(roles, organizations, CallerScopes.Seeing(organization.Id.Value));

        await handler.Handle(new CreateRoleCommand { OrganizationId = null, Name = "Auditor" }, CancellationToken.None);

        added.ShouldNotBeNull().OrganizationId.ShouldBe(organization.Id);
    }

    [Fact]
    public async Task Handle_WithNoOrganizationAndNoActiveOrganization_ThrowsForbiddenAndStagesNothing()
    {
        var roles = Substitute.For<IRoleRepository>();
        var organizations = Substitute.For<IOrganizationRepository>();
        var scope = CallerScopes.Seeing(AnyOrganization);
        scope.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns((OrganizationId?)null);
        var handler = new Create(roles, organizations, scope);

        await Should.ThrowAsync<ForbiddenException>(() => handler.Handle(
            new CreateRoleCommand { OrganizationId = null, Name = "Auditor" },
            CancellationToken.None));

        await roles.DidNotReceive().AddAsync(Arg.Any<Role>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_CreatesRoleInOrganizationWithAccesses_AndReturnsId()
    {
        var organization = Organization.CreateRoot();
        Role? added = null;
        var roles = Substitute.For<IRoleRepository>();
        var organizations = Substitute.For<IOrganizationRepository>();
        organizations.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(organization);
        await roles.AddAsync(Arg.Do<Role>(role => added = role), Arg.Any<CancellationToken>());
        var handler = new Create(roles, organizations, CallerScopes.Seeing(Guid.NewGuid()));

        var id = await handler.Handle(
            new CreateRoleCommand
            {
                OrganizationId = organization.Id.Value,
                Name = "Auditor",
                Accesses =
                [
                    new RoleAccessInput { EntityTypeAccessId = EntityTypeAccess.User.Id, Access = SdkAccessType.Read },
                    new RoleAccessInput { EntityTypeAccessId = EntityTypeAccess.Role.Id, Access = SdkAccessType.Write }
                ]
            },
            CancellationToken.None);

        added.ShouldNotBeNull();
        added.Name.ShouldBe("Auditor");
        added.OrganizationId.ShouldBe(organization.Id);
        id.ShouldBe(added.Id.Value);

        added.Accesses
            .Select(access => (access.EntityTypeAccessId, access.Access))
            .ShouldBe(
            [
                (EntityTypeAccess.User.Id, DomainAccessType.Read),
                (EntityTypeAccess.Role.Id, DomainAccessType.Write)
            ], ignoreOrder: true);
    }

    [Fact]
    public async Task Handle_WhenOrganizationNotFound_ThrowsAndStagesNothing()
    {
        var roles = Substitute.For<IRoleRepository>();
        var organizations = Substitute.For<IOrganizationRepository>();
        organizations.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns((Organization?)null);
        var handler = new Create(roles, organizations, CallerScopes.Seeing(Guid.NewGuid()));

        await Should.ThrowAsync<NotFoundException>(() => handler.Handle(
            new CreateRoleCommand { OrganizationId = new Guid("22222222-2222-2222-2222-222222222222"), Name = "Auditor" },
            CancellationToken.None));

        await roles.DidNotReceive().AddAsync(Arg.Any<Role>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithUnknownEntityTypeAccess_ThrowsAndStagesNothing()
    {
        var organization = Organization.CreateRoot();
        var roles = Substitute.For<IRoleRepository>();
        var organizations = Substitute.For<IOrganizationRepository>();
        organizations.GetByIdAsync(Arg.Any<OrganizationId>(), Arg.Any<CancellationToken>()).Returns(organization);
        var handler = new Create(roles, organizations, CallerScopes.Seeing(Guid.NewGuid()));

        await Should.ThrowAsync<NotFoundException>(() => handler.Handle(
            new CreateRoleCommand
            {
                OrganizationId = organization.Id.Value,
                Name = "Auditor",
                Accesses = [new RoleAccessInput { EntityTypeAccessId = 999, Access = SdkAccessType.Read }]
            },
            CancellationToken.None));

        await roles.DidNotReceive().AddAsync(Arg.Any<Role>(), Arg.Any<CancellationToken>());
    }
}
