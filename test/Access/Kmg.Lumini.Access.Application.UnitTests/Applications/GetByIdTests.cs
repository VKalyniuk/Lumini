using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Application.Applications;
using Kmg.Lumini.Access.Application.Applications.ReadModels;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Sdk.Applications.Queries;

namespace Kmg.Lumini.Access.Application.UnitTests.Applications;

public class GetByIdTests
{
    private static readonly Guid OrgId = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid AppId = new("aaaaaaaa-0000-0000-0000-000000000001");

    private static GetById CreateHandler(params ApplicationReadModel[] applications)
    {
        var db = Substitute.For<IReadDb>();
        db.Applications.Returns(applications.AsQueryable());
        return new GetById(db, CallerScopes.Seeing(OrgId));
    }

    [Fact]
    public async Task Handle_ReturnsTheApplicationWithResolvedTypeName()
    {
        var handler = CreateHandler(new ApplicationReadModel
        {
            Id = AppId,
            OrganizationId = OrgId,
            TypeId = ApplicationType.Platform.Id,
            Name = "Billing",
            Settings = """{"a":1}"""
        });

        var result = await handler.Handle(new GetApplicationByIdQuery { Id = AppId }, CancellationToken.None);

        result.ShouldNotBeNull();
        result.Id.ShouldBe(AppId);
        result.OrganizationId.ShouldBe(OrgId);
        result.TypeName.ShouldBe("Platform");
        result.Name.ShouldBe("Billing");
        result.Settings.ShouldBe("""{"a":1}""");
    }

    [Fact]
    public async Task Handle_WhenNotFound_ReturnsNull()
    {
        var handler = CreateHandler();

        var result = await handler.Handle(
            new GetApplicationByIdQuery { Id = new Guid("55555555-5555-5555-5555-555555555555") },
            CancellationToken.None);

        result.ShouldBeNull();
    }
}
