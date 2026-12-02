using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Roles;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Sdk.Roles.Commands;
using DomainAccessType = Kmg.Lumini.BuildingBlocks.Domain.Authorization.AccessType;
using SdkAccessType = Kmg.Lumini.BuildingBlocks.Sdk.Authorization.AccessType;

namespace Kmg.Lumini.Access.Application.UnitTests.Roles;

public class UpdateTests
{
    private static readonly OrganizationId AnyOrganization =
        new(new Guid("00000000-0000-0000-0000-000000000001"));

    private static Role ExistingRole()
    {
        var role = Role.Create(AnyOrganization, "Auditor");
        role.GrantAccess(EntityTypeAccess.User, DomainAccessType.Read);
        role.GrantAccess(EntityTypeAccess.Organization, DomainAccessType.Read);
        return role;
    }

    [Fact]
    public async Task Handle_RenamesAndReconcilesGrants_GrantingUpdatingAndRevoking()
    {
        var role = ExistingRole();
        var roles = Substitute.For<IRoleRepository>();
        roles.GetByIdAsync(Arg.Any<RoleId>(), Arg.Any<CancellationToken>()).Returns(role);
        var handler = new Update(roles, CallerScopes.Seeing(Guid.NewGuid()));

        await handler.Handle(
            new UpdateRoleCommand
            {
                Id = role.Id.Value,
                Name = "Reviewer",
                Accesses =
                [
                    // User upgraded Read -> Write, Application newly granted, Organization dropped.
                    new RoleAccessInput { EntityTypeAccessId = EntityTypeAccess.User.Id, Access = SdkAccessType.Write },
                    new RoleAccessInput { EntityTypeAccessId = EntityTypeAccess.Application.Id, Access = SdkAccessType.Read }
                ]
            },
            CancellationToken.None);

        role.Name.ShouldBe("Reviewer");
        role.Accesses
            .Select(access => (access.EntityTypeAccessId, access.Access))
            .ShouldBe(
            [
                (EntityTypeAccess.User.Id, DomainAccessType.Write),
                (EntityTypeAccess.Application.Id, DomainAccessType.Read)
            ], ignoreOrder: true);
    }

    [Fact]
    public async Task Handle_WithEmptyAccesses_RevokesAllGrants()
    {
        var role = ExistingRole();
        var roles = Substitute.For<IRoleRepository>();
        roles.GetByIdAsync(Arg.Any<RoleId>(), Arg.Any<CancellationToken>()).Returns(role);
        var handler = new Update(roles, CallerScopes.Seeing(Guid.NewGuid()));

        await handler.Handle(
            new UpdateRoleCommand { Id = role.Id.Value, Name = "Auditor", Accesses = [] },
            CancellationToken.None);

        role.Accesses.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenRoleNotFound_Throws()
    {
        var roles = Substitute.For<IRoleRepository>();
        roles.GetByIdAsync(Arg.Any<RoleId>(), Arg.Any<CancellationToken>()).Returns((Role?)null);
        var handler = new Update(roles, CallerScopes.Seeing(Guid.NewGuid()));

        await Should.ThrowAsync<NotFoundException>(() => handler.Handle(
            new UpdateRoleCommand { Id = new Guid("33333333-3333-3333-3333-333333333333"), Name = "X" },
            CancellationToken.None));
    }
}
