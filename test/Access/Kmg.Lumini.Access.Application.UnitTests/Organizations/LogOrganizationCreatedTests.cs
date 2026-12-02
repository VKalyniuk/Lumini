using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.Access.Application.Organizations.Events;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Organizations.Events;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.Access.Application.UnitTests.Organizations;

public class LogOrganizationCreatedTests
{
    [Fact]
    public async Task Handle_LogsTheCreatedOrganizationAtInformation()
    {
        var logger = new CapturingLogger<LogOrganizationCreated>();
        var handler = new LogOrganizationCreated(logger);
        var organizationId = OrganizationId.New();
        var notification = new DomainEventNotification<OrganizationCreatedDomainEvent>(
            new OrganizationCreatedDomainEvent(organizationId, "Sales", Level: 2, ParentId: null));

        await handler.Handle(notification, CancellationToken.None);

        var entry = logger.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Information);
        entry.Message.ShouldContain(organizationId.Value.ToString());
        entry.Message.ShouldContain("Sales");
    }
}
