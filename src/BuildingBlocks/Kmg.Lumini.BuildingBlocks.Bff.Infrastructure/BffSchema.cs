namespace Kmg.Lumini.BuildingBlocks.Bff.Infrastructure;

/// <summary>
/// The Postgres schema that owns the BFF layer's tables.
/// </summary>
/// <remarks>
/// Shared by every application's BFF rather than one schema per BFF, with
/// <c>application_id</c> telling the rows apart. A store per application would put session
/// revocation back across a process boundary - ending somebody's sessions everywhere would
/// mean calling every other BFF - which is exactly what this spec needs it not to be. Its
/// owner is the BFF layer as a whole: the migrations live here and no domain service touches
/// it.
/// </remarks>
public static class BffSchema
{
    public const string Name = "bff";

    public const string CreateIfNotExistsSql = """CREATE SCHEMA IF NOT EXISTS "bff";""";
}
