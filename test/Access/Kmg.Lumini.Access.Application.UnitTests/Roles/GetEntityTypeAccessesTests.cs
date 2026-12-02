using Kmg.Lumini.Access.Application.Roles;
using Kmg.Lumini.Access.Sdk.Roles.Queries;

namespace Kmg.Lumini.Access.Application.UnitTests.Roles;

public class GetEntityTypeAccessesTests
{
    [Fact]
    public async Task Handle_ReturnsTheHardcodedCatalog()
    {
        var handler = new GetEntityTypeAccesses();

        var result = await handler.Handle(new GetEntityTypeAccessesQuery(), CancellationToken.None);

        result.Select(entityType => (entityType.Id, entityType.Name))
            .ShouldBe(
            [
                (1, "Organization"),
                (2, "User"),
                (3, "Application"),
                (4, "Role"),
                (5, "Subscription"),
                (6, "EmailTemplate"),
                (7, "Search"),
                (8, "Lead")
            ]);
    }
}
