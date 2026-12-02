namespace Kmg.Lumini.Notifications.Infrastructure;

/// <summary>
/// The Postgres schema that owns the Notifications service's tables, in the one physical database
/// every service uses.
/// </summary>
internal static class NotificationsSchema
{
    public const string Name = "notifications";

    public const string CreateIfNotExistsSql = """CREATE SCHEMA IF NOT EXISTS "notifications";""";
}
