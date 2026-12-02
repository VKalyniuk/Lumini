using Kmg.Lumini.Customer.Infrastructure;

namespace Kmg.Lumini.Customer.Infrastructure.UnitTests.Database;

public sealed class CustomerSchemaTests
{
    [Fact]
    public void CustomerSchema_Name_IsCustomer()
    {
        // Schema per service, named after it - the one Access's old schema move would have
        // collided with, which is why that move is gone (spec 015).
        CustomerSchema.Name.ShouldBe("customer");
        CustomerSchema.CreateIfNotExistsSql.ShouldBe("""CREATE SCHEMA IF NOT EXISTS "customer";""");
    }
}
