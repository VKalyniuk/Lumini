using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Kmg.Lumini.Access.Sdk.Organizations.Queries;

namespace Kmg.Lumini.Access.Application.UnitTests.Organizations;

public class GetByIdTests
{
    private static readonly Guid RootId = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid SalesId = new("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private static GetById CreateHandler()
    {
        var organizations = new[]
        {
            new OrganizationReadModel { Id = RootId, Name = "Platform", Level = 1 },
            new OrganizationReadModel { Id = SalesId, Name = "Sales", Level = 2 }
        };

        var closures = new[]
        {
            new OrganizationClosureReadModel { AncestorId = RootId, DescendantId = RootId, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = SalesId, DescendantId = SalesId, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = RootId, DescendantId = SalesId, Depth = 1 }
        };

        var db = Substitute.For<IReadDb>();
        db.Organizations.Returns(organizations.AsQueryable());
        db.OrganizationClosures.Returns(closures.AsQueryable());
        return new GetById(db, CallerScopes.Seeing(RootId, SalesId));
    }

    [Fact]
    public async Task Handle_ReturnsTheOrganizationWithItsDirectParent()
    {
        var handler = CreateHandler();

        var result = await handler.Handle(new GetOrganizationByIdQuery { Id = SalesId }, CancellationToken.None);

        result.ShouldNotBeNull();
        result.Id.ShouldBe(SalesId);
        result.Name.ShouldBe("Sales");
        result.Level.ShouldBe(2);
        result.ParentId.ShouldBe(RootId);
    }

    [Fact]
    public async Task Handle_ForTheRoot_ReturnsNullParent()
    {
        var handler = CreateHandler();

        var result = await handler.Handle(new GetOrganizationByIdQuery { Id = RootId }, CancellationToken.None);

        result.ShouldNotBeNull();
        result.ParentId.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_WhenNotFound_ReturnsNull()
    {
        var handler = CreateHandler();

        var result = await handler.Handle(
            new GetOrganizationByIdQuery { Id = new Guid("55555555-5555-5555-5555-555555555555") },
            CancellationToken.None);

        result.ShouldBeNull();
    }
}
