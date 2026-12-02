namespace Kmg.Lumini.Access.Infrastructure;

/// <summary>
/// The Postgres schema that owns the Access service's tables. Declared at the
/// Infrastructure root so the read and write contexts can both reference it without
/// depending on each other.
/// </summary>
internal static class AccessSchema
{
    public const string Name = "access";

    public const string CreateIfNotExistsSql = """CREATE SCHEMA IF NOT EXISTS "access";""";
}
