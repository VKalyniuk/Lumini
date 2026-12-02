namespace Kmg.Lumini.Notifications.Infrastructure.UnitTests.Database;

public sealed class NotificationsSchemaTests
{
    [Fact]
    public void Name_IsNotifications()
    {
        // Schema per service, named after it.
        NotificationsSchema.Name.ShouldBe("notifications");
        NotificationsSchema.CreateIfNotExistsSql.ShouldBe("""CREATE SCHEMA IF NOT EXISTS "notifications";""");
    }
}
