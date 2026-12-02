using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.Access.Application.Users.Events;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.Access.Application.UnitTests.Users;

public class LogUserRegisteredTests
{
    [Fact]
    public async Task LogUserRegistered_Always_LogsBothNames()
    {
        var logger = new CapturingLogger<LogUserRegistered>();
        var handler = new LogUserRegistered(logger);
        var userId = UserId.New();
        var notification = new DomainEventNotification<UserRegisteredDomainEvent>(
            new UserRegisteredDomainEvent(userId, "Alice", "Johnson"));

        await handler.Handle(notification, CancellationToken.None);

        var entry = logger.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Information);
        entry.Message.ShouldContain(userId.Value.ToString());
        entry.Message.ShouldContain("Alice");
        entry.Message.ShouldContain("Johnson");
    }
}
