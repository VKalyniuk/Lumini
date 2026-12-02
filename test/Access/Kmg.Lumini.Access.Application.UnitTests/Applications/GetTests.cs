using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Application.Applications;
using Kmg.Lumini.Access.Application.Applications.ReadModels;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Sdk.Applications.Queries;

namespace Kmg.Lumini.Access.Application.UnitTests.Applications;

public class GetTests
{
    // The caller stands in OrgA and reaches OrgB below it; OrgC is outside their reach.
    private static readonly Guid OrgA = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OrgB = new("22222222-2222-2222-2222-222222222222");
    private static readonly Guid OrgC = new("33333333-3333-3333-3333-333333333333");
    private static readonly Guid Id1 = new("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid Id2 = new("aaaaaaaa-0000-0000-0000-000000000002");
    private static readonly Guid Id3 = new("aaaaaaaa-0000-0000-0000-000000000003");

    private static Get CreateHandler(params ApplicationReadModel[] applications) =>
        Handler(CallerScopes.Seeing(OrgA, OrgB), applications);

    private static Get Handler(ICallerScope scope, params ApplicationReadModel[] applications)
    {
        var db = Substitute.For<IReadDb>();
        db.Applications.Returns(applications.AsQueryable());
        return new Get(db, scope);
    }

    private static ApplicationReadModel App(Guid id, string name, Guid organizationId) => new()
    {
        Id = id,
        OrganizationId = organizationId,
        TypeId = ApplicationType.Platform.Id,
        Name = name,
        Settings = "{}"
    };

    [Fact]
    public async Task Handle_OrdersByNameAndResolvesTypeName()
    {
        var handler = CreateHandler(App(Id1, "Charlie", OrgA), App(Id2, "Alice", OrgA));

        var result = await handler.Handle(new GetApplicationsQuery(), CancellationToken.None);

        result.Items.Select(application => application.Name).ShouldBe(["Alice", "Charlie"]);
        result.Items.ShouldAllBe(application => application.TypeName == "Platform");
    }

    [Fact]
    public async Task Handle_WithApplicationsOfTheActiveOrganization_ReturnsOnlyThem()
    {
        var handler = CreateHandler(App(Id1, "A", OrgA), App(Id2, "B", OrgC), App(Id3, "C", OrgA));

        var result = await handler.Handle(new GetApplicationsQuery(), CancellationToken.None);

        result.Items.Select(application => application.Name).ShouldBe(["A", "C"]);
    }

    // The list page shows the active organization itself: what lies below it is within reach,
    // and still not listed.
    [Fact]
    public async Task Handle_WithApplicationsInADescendantOfTheActiveOrganization_LeavesThemOut()
    {
        var handler = CreateHandler(App(Id1, "A", OrgA), App(Id2, "B", OrgB));

        var result = await handler.Handle(new GetApplicationsQuery(), CancellationToken.None);

        result.Items.ShouldHaveSingleItem().Name.ShouldBe("A");
    }

    [Fact]
    public async Task Handle_WithApplicationsElsewhere_CountsOnlyTheActiveOrganizations()
    {
        var handler = CreateHandler(App(Id1, "A", OrgA), App(Id2, "B", OrgA), App(Id3, "C", OrgB));

        var result = await handler.Handle(new GetApplicationsQuery { Take = 1 }, CancellationToken.None);

        result.Items.ShouldHaveSingleItem();
        result.TotalCount.ShouldBe(2);
    }

    [Fact]
    public async Task Handle_WhenTheCallerHasNoActiveOrganization_ReturnsAnEmptyPage()
    {
        var scope = CallerScopes.Seeing(OrgA);
        scope.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns((OrganizationId?)null);
        var handler = Handler(scope, App(Id1, "A", OrgA));

        var result = await handler.Handle(new GetApplicationsQuery(), CancellationToken.None);

        result.Items.ShouldBeEmpty();
        result.TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_AppliesSkipAndTake()
    {
        var handler = CreateHandler(App(Id1, "A", OrgA), App(Id2, "B", OrgA), App(Id3, "C", OrgA));

        var result = await handler.Handle(new GetApplicationsQuery { Skip = 1, Take = 1 }, CancellationToken.None);

        result.Items.Select(application => application.Name).ShouldBe(["B"]);
        result.TotalCount.ShouldBe(3);
    }
}
