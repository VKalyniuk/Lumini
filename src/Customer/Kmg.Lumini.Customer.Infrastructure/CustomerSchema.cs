namespace Kmg.Lumini.Customer.Infrastructure;

/// <summary>
/// The Postgres schema that owns the Customer service's tables. Declared at the Infrastructure
/// root so the read and write contexts can both reference it without depending on each other.
/// </summary>
internal static class CustomerSchema
{
    public const string Name = "customer";

    public const string CreateIfNotExistsSql = """CREATE SCHEMA IF NOT EXISTS "customer";""";
}
