using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.Access.Application.Applications.Events;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Applications.Events;
using Kmg.Lumini.Access.Domain.Organizations;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.Access.Application.UnitTests.Applications;

public class LogApplicationCreatedTests
{
    [Fact]
    public async Task Handle_LogsTheCreatedApplicationAtInformation()
    {
        var logger = new CapturingLogger<LogApplicationCreated>();
        var handler = new LogApplicationCreated(logger);
        var applicationId = ApplicationId.New();
        var organizationId = new OrganizationId(new Guid("00000000-0000-0000-0000-000000000001"));
        var notification = new DomainEventNotification<ApplicationCreatedDomainEvent>(
            new ApplicationCreatedDomainEvent(applicationId, organizationId, ApplicationType.Platform.Id, "Billing"));

        await handler.Handle(notification, CancellationToken.None);

        var entry = logger.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Information);
        entry.Message.ShouldContain(applicationId.Value.ToString());
        entry.Message.ShouldContain("Billing");
    }
}
