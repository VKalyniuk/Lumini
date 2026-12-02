using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.Access.Application.Roles.Events;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Roles.Events;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.Access.Application.UnitTests.Roles;

public class LogRoleCreatedTests
{
    [Fact]
    public async Task Handle_LogsTheCreatedRoleAtInformation()
    {
        var logger = new CapturingLogger<LogRoleCreated>();
        var handler = new LogRoleCreated(logger);
        var roleId = RoleId.New();
        var organizationId = new OrganizationId(new Guid("00000000-0000-0000-0000-000000000001"));
        var notification = new DomainEventNotification<RoleCreatedDomainEvent>(
            new RoleCreatedDomainEvent(roleId, organizationId, "Auditor"));

        await handler.Handle(notification, CancellationToken.None);

        var entry = logger.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Information);
        entry.Message.ShouldContain(roleId.Value.ToString());
        entry.Message.ShouldContain("Auditor");
    }
}
