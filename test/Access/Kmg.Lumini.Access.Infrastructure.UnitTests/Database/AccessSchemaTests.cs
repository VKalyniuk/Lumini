using Kmg.Lumini.Access.Infrastructure;

namespace Kmg.Lumini.Access.Infrastructure.UnitTests.Database;

public sealed class AccessSchemaTests
{
    [Fact]
    public void CreateIfNotExistsSql_WhenRead_UsesQuotedAccessSchema()
    {
        AccessSchema.CreateIfNotExistsSql.ShouldBe("""CREATE SCHEMA IF NOT EXISTS "access";""");
    }

    [Fact]
    public void AccessSchema_Name_IsAccess()
    {
        // The name every runtime identifier of this service carries (spec 014).
        AccessSchema.Name.ShouldBe("access");
    }
}
