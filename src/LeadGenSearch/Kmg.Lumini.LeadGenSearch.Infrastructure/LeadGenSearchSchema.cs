namespace Kmg.Lumini.LeadGenSearch.Infrastructure;

/// <summary>
/// The Postgres schema that owns the LeadGenSearch service's tables. Declared at the
/// Infrastructure root so the read and write contexts can both reference it without depending on
/// each other.
/// </summary>
internal static class LeadGenSearchSchema
{
    public const string Name = "leadgensearch";

    public const string CreateIfNotExistsSql = """CREATE SCHEMA IF NOT EXISTS "leadgensearch";""";
}
