using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Applications.ReadModels;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Sdk.Users;
using Kmg.Lumini.Access.Sdk.Users.Queries;
using static Kmg.Lumini.Access.Application.UnitTests.Users.ReachFixture;

namespace Kmg.Lumini.Access.Application.UnitTests.Users;

// What "Add membership" offers. A membership sits at or below its application's organization,
// so the offer is every application on the chosen organization's line up to the root - above
// the caller's reach too, since adding a membership there is already allowed.
public class GetMembershipApplicationsTests
{
    private static readonly Guid AcmeApp = new("a2000000-0000-0000-0000-0000000000a1");
    private static readonly Guid AcmeNetherlandsApp = new("a2000000-0000-0000-0000-0000000000a2");
    private static readonly Guid AmsterdamApp = new("a2000000-0000-0000-0000-0000000000a3");
    private static readonly Guid AcmeBelgiumApp = new("a2000000-0000-0000-0000-0000000000a4");
    private static readonly Guid GlobexApp = new("a2000000-0000-0000-0000-0000000000b1");

    private static IReadDb Db()
    {
        var db = Tree(Member(Acme));
        db.Applications.Returns(new[]
        {
            Application(PlatformApp, ReachFixture.Platform, "Platform"),
            Application(AcmeApp, Acme, "Acme portal"),
            Application(AcmeNetherlandsApp, AcmeNetherlands, "Dutch payroll"),
            Application(AmsterdamApp, Amsterdam, "Amsterdam desk"),
            Application(AcmeBelgiumApp, AcmeBelgium, "Belgian payroll"),
            Application(GlobexApp, Globex, "Globex app")
        }.AsQueryable());

        return db;
    }

    private static ApplicationReadModel Application(Guid id, Guid organization, string name) =>
        new() { Id = id, OrganizationId = organization, Name = name };

    private static Task<List<MembershipApplicationDto>> Applications(Guid organization) =>
        new GetMembershipApplications(Db())
            .Handle(new GetMembershipApplicationsQuery { OrganizationId = organization }, CancellationToken.None);

    [Fact]
    public async Task GetMembershipApplications_ReturnsApplicationsOfTheOrganizationAndItsAncestors()
    {
        var applications = await Applications(AcmeNetherlands);

        applications.ShouldBe(
        [
            new MembershipApplicationDto(AcmeApp, "Acme portal"),
            new MembershipApplicationDto(AcmeNetherlandsApp, "Dutch payroll"),
            new MembershipApplicationDto(PlatformApp, "Platform")
        ]);
    }

    [Fact]
    public async Task GetMembershipApplications_LeavesOutApplicationsOfDescendantsAndSiblings()
    {
        var applications = await Applications(AcmeNetherlands);

        applications.Select(application => application.Id)
            .ShouldNotContain(id => id == AmsterdamApp || id == AcmeBelgiumApp || id == GlobexApp);
    }

    [Fact]
    public async Task GetMembershipApplications_ForAnUnknownOrganization_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => Applications(Unknown));
    }
}
