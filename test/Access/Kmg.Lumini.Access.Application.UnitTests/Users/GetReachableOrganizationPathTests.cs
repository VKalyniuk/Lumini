using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Users.Queries;
using static Kmg.Lumini.Access.Application.UnitTests.Users.ReachFixture;

namespace Kmg.Lumini.Access.Application.UnitTests.Users;

// What the switcher expands to reveal where somebody stands. It begins where reach begins, so
// it never names an organization the caller cannot switch to.
public class GetReachableOrganizationPathTests
{
    private static Task<List<OrganizationNodeDto>> Path(IReadDb db, Guid organization) =>
        new GetReachableOrganizationPath(db, Scope(db))
            .Handle(new GetReachableOrganizationPathQuery { OrganizationId = organization }, CancellationToken.None);

    [Fact]
    public async Task GetReachableOrganizationPath_ForAReachedOrganization_ReturnsItsPathTopDown()
    {
        var path = await Path(Tree(Member(ReachFixture.Platform)), Amsterdam);

        path.Select(node => node.Id).ShouldBe([ReachFixture.Platform, Acme, AcmeNetherlands, Amsterdam]);
    }

    [Fact]
    public async Task GetReachableOrganizationPath_StopsAtTheEdgeOfReach()
    {
        var path = await Path(Tree(Member(Acme)), Amsterdam);

        path.Select(node => node.Id).ShouldBe([Acme, AcmeNetherlands, Amsterdam]);
        path[0].ParentId.ShouldBeNull();
    }

    [Fact]
    public async Task GetReachableOrganizationPath_ForARootOfReach_ReturnsOnlyItself()
    {
        var path = await Path(Tree(Member(Acme)), Acme);

        path.Select(node => node.Id).ShouldBe([Acme]);
    }

    [Fact]
    public async Task GetReachableOrganizationPath_ForAnOrganizationOutsideReach_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => Path(Tree(Member(Acme)), GlobexLabs));
    }

    [Fact]
    public async Task GetReachableOrganizationPath_ForAnUnknownOrganization_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => Path(Tree(Member(Acme)), Unknown));
    }
}
