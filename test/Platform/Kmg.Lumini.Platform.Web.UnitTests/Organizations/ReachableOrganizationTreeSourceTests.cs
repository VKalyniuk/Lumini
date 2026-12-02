using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Users.Queries;
using Kmg.Lumini.Platform.Web.Organizations;

namespace Kmg.Lumini.Platform.Web.UnitTests.Organizations;

// The one place the generic tree meets the service: which query each request becomes, and that
// a refusal reaches the tree as a failure rather than as an empty level.
public class ReachableOrganizationTreeSourceTests
{
    private static readonly OrganizationNodeDto Acme = new(Guid.Parse("0a000000-0000-0000-0000-000000000001"), "Acme", 2, null, true);
    private static readonly OrganizationNodeDto AcmeNetherlands = new(Guid.Parse("0a000000-0000-0000-0000-000000000002"), "Acme Netherlands", 3, Acme.Id, false);

    private static (ReachableOrganizationTreeSource Source, IUserApi Users) Create(
        Result<PaginatedList<OrganizationNodeDto>>? children = null,
        Result<List<OrganizationNodeDto>>? path = null)
    {
        var users = Substitute.For<IUserApi>();
        users.GetReachableOrganizationChildrenAsync(Arg.Any<GetReachableOrganizationChildrenQuery>(), Arg.Any<CancellationToken>())
            .Returns(children ?? Result<PaginatedList<OrganizationNodeDto>>.Success(PaginatedList<OrganizationNodeDto>.Create([Acme], 0, 50, 1)));
        users.GetReachableOrganizationPathAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(path ?? Result<List<OrganizationNodeDto>>.Success([Acme, AcmeNetherlands]));

        return (new ReachableOrganizationTreeSource(users), users);
    }

    [Fact]
    public async Task ReachableOrganizationTreeSource_ChildrenAsync_ForNoNode_AsksForTheRootsOfReach()
    {
        var (source, users) = Create();

        var page = await source.ChildrenAsync(null, 0, null, CancellationToken.None);

        page.Items.ShouldBe([Acme]);
        await users.Received(1).GetReachableOrganizationChildrenAsync(
            Arg.Is<GetReachableOrganizationChildrenQuery>(query => query.ParentId == null && query.Skip == 0),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReachableOrganizationTreeSource_ChildrenAsync_ForANode_AsksForItsChildrenFromTheNextSkip()
    {
        var (source, users) = Create(
            Result<PaginatedList<OrganizationNodeDto>>.Success(PaginatedList<OrganizationNodeDto>.Create([AcmeNetherlands], 50, 50, 120)));

        var page = await source.ChildrenAsync(Acme, 50, null, CancellationToken.None);

        page.HasMore.ShouldBeTrue();
        await users.Received(1).GetReachableOrganizationChildrenAsync(
            Arg.Is<GetReachableOrganizationChildrenQuery>(query => query.ParentId == Acme.Id && query.Skip == 50),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReachableOrganizationTreeSource_ChildrenAsync_PassesTheIncludedNode()
    {
        var (source, users) = Create();

        await source.ChildrenAsync(Acme, 0, AcmeNetherlands, CancellationToken.None);

        await users.Received(1).GetReachableOrganizationChildrenAsync(
            Arg.Is<GetReachableOrganizationChildrenQuery>(query => query.Include == AcmeNetherlands.Id),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReachableOrganizationTreeSource_ChildrenAsync_WhenTheServiceRefuses_Throws()
    {
        var (source, _) = Create(Result<PaginatedList<OrganizationNodeDto>>.Failure("Not found.", HttpStatusCode.NotFound));

        await Should.ThrowAsync<HttpRequestException>(() => source.ChildrenAsync(Acme, 0, null, CancellationToken.None));
    }

    [Fact]
    public async Task ReachableOrganizationTreeSource_PathAsync_ReturnsTheServicesPath()
    {
        var (source, users) = Create();

        var path = await source.PathAsync(source.KeyOf(AcmeNetherlands), CancellationToken.None);

        path.ShouldBe([Acme, AcmeNetherlands]);
        await users.Received(1).GetReachableOrganizationPathAsync(AcmeNetherlands.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReachableOrganizationTreeSource_PathAsync_WhenTheServiceRefuses_Throws()
    {
        var (source, _) = Create(path: Result<List<OrganizationNodeDto>>.Failure("Not found.", HttpStatusCode.NotFound));

        await Should.ThrowAsync<HttpRequestException>(() => source.PathAsync(source.KeyOf(Acme), CancellationToken.None));
    }
}
