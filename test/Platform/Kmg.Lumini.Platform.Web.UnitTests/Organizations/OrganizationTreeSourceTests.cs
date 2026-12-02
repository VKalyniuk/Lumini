using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Organizations.Queries;
using Kmg.Lumini.Platform.Web.Organizations;

namespace Kmg.Lumini.Platform.Web.UnitTests.Organizations;

// Where the list page's tree meets the service: which query each level becomes, when more
// follow, and that a refusal reaches the tree as a failure rather than as an empty level.
public class OrganizationTreeSourceTests
{
    private static readonly OrganizationNodeDto Acme = new(Guid.Parse("0a000000-0000-0000-0000-000000000001"), "Acme", 2, null, true);
    private static readonly OrganizationNodeDto AcmeNetherlands = new(Guid.Parse("0a000000-0000-0000-0000-000000000002"), "Acme Netherlands", 3, Acme.Id, false);

    private static (OrganizationTreeSource Source, IOrganizationApi Organizations) Create(
        Result<PaginatedList<OrganizationNodeDto>>? children = null)
    {
        var organizations = Substitute.For<IOrganizationApi>();
        organizations.GetListAsync(Arg.Any<GetOrganizationsQuery>(), Arg.Any<CancellationToken>())
            .Returns(children ?? Result<PaginatedList<OrganizationNodeDto>>.Success(PaginatedList<OrganizationNodeDto>.Create([Acme], 0, 50, 1)));

        return (new OrganizationTreeSource(organizations), organizations);
    }

    [Fact]
    public async Task OrganizationTreeSource_ChildrenAsync_ForNoNode_AsksForTheActiveOrganizationsChildren()
    {
        var (source, organizations) = Create();

        var page = await source.ChildrenAsync(null, 0, null, CancellationToken.None);

        page.Items.ShouldBe([Acme]);
        await organizations.Received(1).GetListAsync(
            Arg.Is<GetOrganizationsQuery>(query => query.ParentId == null && query.Skip == 0),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task OrganizationTreeSource_ChildrenAsync_ForANode_AsksForItsChildrenFromTheNextSkip()
    {
        var (source, organizations) = Create();

        await source.ChildrenAsync(Acme, 50, null, CancellationToken.None);

        await organizations.Received(1).GetListAsync(
            Arg.Is<GetOrganizationsQuery>(query => query.ParentId == Acme.Id && query.Skip == 50),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task OrganizationTreeSource_ChildrenAsync_WhenMoreFollow_SaysSo()
    {
        var (source, _) = Create(
            Result<PaginatedList<OrganizationNodeDto>>.Success(PaginatedList<OrganizationNodeDto>.Create([AcmeNetherlands], 50, 50, 120)));

        var page = await source.ChildrenAsync(Acme, 50, null, CancellationToken.None);

        page.HasMore.ShouldBeTrue();
    }

    [Fact]
    public async Task OrganizationTreeSource_ChildrenAsync_OnTheLastPage_SaysNoMoreFollow()
    {
        var (source, _) = Create(
            Result<PaginatedList<OrganizationNodeDto>>.Success(PaginatedList<OrganizationNodeDto>.Create([AcmeNetherlands], 50, 50, 51)));

        var page = await source.ChildrenAsync(Acme, 50, null, CancellationToken.None);

        page.HasMore.ShouldBeFalse();
    }

    [Fact]
    public async Task OrganizationTreeSource_ChildrenAsync_IgnoresTheIncludedNode()
    {
        var (source, organizations) = Create();

        var page = await source.ChildrenAsync(Acme, 0, AcmeNetherlands, CancellationToken.None);

        page.Items.ShouldBe([Acme]);
        await organizations.Received(1).GetListAsync(
            Arg.Is<GetOrganizationsQuery>(query => query.ParentId == Acme.Id && query.Skip == 0),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task OrganizationTreeSource_ChildrenAsync_WhenTheServiceRefuses_Throws()
    {
        var (source, _) = Create(Result<PaginatedList<OrganizationNodeDto>>.Failure("Forbidden.", HttpStatusCode.Forbidden));

        var refusal = await Should.ThrowAsync<HttpRequestException>(() => source.ChildrenAsync(null, 0, null, CancellationToken.None));

        refusal.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task OrganizationTreeSource_PathAsync_Always_IsEmpty()
    {
        var (source, organizations) = Create();

        var path = await source.PathAsync(source.KeyOf(AcmeNetherlands), CancellationToken.None);

        path.ShouldBeEmpty();
        organizations.ReceivedCalls().ShouldBeEmpty();
    }
}
