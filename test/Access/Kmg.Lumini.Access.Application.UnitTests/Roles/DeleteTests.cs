using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Roles;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Roles.Events;
using Kmg.Lumini.Access.Sdk.Roles.Commands;

namespace Kmg.Lumini.Access.Application.UnitTests.Roles;

public class DeleteTests
{
    private static readonly OrganizationId AnyOrganization =
        new(new Guid("00000000-0000-0000-0000-000000000001"));

    private static IRoleRepository Holding(Role? role)
    {
        var roles = Substitute.For<IRoleRepository>();
        roles.GetByIdAsync(Arg.Any<RoleId>(), Arg.Any<CancellationToken>()).Returns(role);

        return roles;
    }

    private static IUserRepository UsersHoldingTheRole(bool held)
    {
        var users = Substitute.For<IUserRepository>();
        users.AnyHoldingRoleAsync(Arg.Any<RoleId>(), Arg.Any<CancellationToken>()).Returns(held);

        return users;
    }

    [Fact]
    public async Task DeleteRole_WhenHeldByNobody_StagesRemoval()
    {
        var role = Role.Create(AnyOrganization, "Auditor");
        var roles = Holding(role);
        var handler = new Delete(roles, UsersHoldingTheRole(held: false));

        await handler.Handle(new DeleteRoleCommand { Id = role.Id.Value }, CancellationToken.None);

        role.DomainEvents.OfType<RoleDeletedDomainEvent>().ShouldHaveSingleItem();
        roles.Received(1).Remove(role);
    }

    [Fact]
    public async Task DeleteRole_WhenAssignedToAUser_ThrowsBusinessRule()
    {
        // user_roles restricts role deletes. Without this check the delete reaches the
        // database and the caller is told only that something went wrong — the same defect
        // organizations had before their owned applications were checked in the handler.
        var role = Role.Create(AnyOrganization, "Auditor");
        var roles = Holding(role);
        var handler = new Delete(roles, UsersHoldingTheRole(held: true));

        await Should.ThrowAsync<BusinessRuleException>(
            () => handler.Handle(new DeleteRoleCommand { Id = role.Id.Value }, CancellationToken.None));

        roles.DidNotReceive().Remove(Arg.Any<Role>());
        role.DomainEvents.OfType<RoleDeletedDomainEvent>().ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenRoleNotFound_ThrowsAndRemovesNothing()
    {
        var roles = Holding(null);
        var handler = new Delete(roles, UsersHoldingTheRole(held: false));

        await Should.ThrowAsync<NotFoundException>(() => handler.Handle(
            new DeleteRoleCommand { Id = new Guid("44444444-4444-4444-4444-444444444444") },
            CancellationToken.None));

        roles.DidNotReceive().Remove(Arg.Any<Role>());
    }

    [Fact]
    public async Task Handle_WhenRoleIsQuantAdmin_ThrowsAndRemovesNothing()
    {
        // Somebody holds the role as well, so only a built-in refusal that comes first
        // produces this message.
        var role = Role.Create(AnyOrganization, "Quant Admin");
        var roles = Holding(role);
        var handler = new Delete(roles, UsersHoldingTheRole(held: true));

        var thrown = await Should.ThrowAsync<BusinessRuleException>(() => handler.Handle(
            new DeleteRoleCommand { Id = Role.QuantAdminId.Value },
            CancellationToken.None));

        thrown.Message.ShouldBe("Quant Admin is built in and cannot be deleted.");
        roles.DidNotReceive().Remove(Arg.Any<Role>());
        role.DomainEvents.OfType<RoleDeletedDomainEvent>().ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenRoleIsLeadGenAdmin_ThrowsAndRemovesNothing()
    {
        // Somebody holds the role as well, so only a built-in refusal that comes first
        // produces this message.
        var role = Role.Create(AnyOrganization, "LeadGen Admin");
        var roles = Holding(role);
        var handler = new Delete(roles, UsersHoldingTheRole(held: true));

        var thrown = await Should.ThrowAsync<BusinessRuleException>(() => handler.Handle(
            new DeleteRoleCommand { Id = Role.LeadGenAdminId.Value },
            CancellationToken.None));

        thrown.Message.ShouldBe("LeadGen Admin is built in and cannot be deleted.");
        roles.DidNotReceive().Remove(Arg.Any<Role>());
        role.DomainEvents.OfType<RoleDeletedDomainEvent>().ShouldBeEmpty();
    }
}
