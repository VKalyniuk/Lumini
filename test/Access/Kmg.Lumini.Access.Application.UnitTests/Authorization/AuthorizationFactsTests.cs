using System.Reflection;
using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Sdk.Authorization;
using Kmg.Lumini.Access.Sdk.Authorization.Queries;
using DomainAccessType = Kmg.Lumini.BuildingBlocks.Domain.Authorization.AccessType;
using SdkAccessType = Kmg.Lumini.BuildingBlocks.Sdk.Authorization.AccessType;

namespace Kmg.Lumini.Access.Application.UnitTests.Authorization;

// What another service's gate is told on a cache miss. Facts, never a verdict: the context and
// the ancestry exactly as Access's own gate would read them.
public class AuthorizationFactsTests
{
    private static readonly Guid DanaId = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid PlatformApp = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid Root = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid Unknown = new("0f000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task GetCallerContext_ReturnsTheCallersContext()
    {
        var provider = Substitute.For<IUserContextProvider>();
        provider.GetAsync(Arg.Any<CancellationToken>()).Returns(new UserContext(
            DanaId,
            PlatformApp,
            Acme,
            [new Grant(5, DomainAccessType.Write), new Grant(2, DomainAccessType.Read)]));

        var context = await new GetCallerContext(provider)
            .Handle(new GetCallerContextQuery(), TestContext.Current.CancellationToken);

        context.UserId.ShouldBe(DanaId);
        context.ApplicationId.ShouldBe(PlatformApp);
        context.MembershipOrganizationId.ShouldBe(Acme);
        context.Grants.ShouldBe([new GrantDto(5, SdkAccessType.Write), new GrantDto(2, SdkAccessType.Read)]);
    }

    [Fact]
    public async Task GetCallerContext_CarriesEachGrantsRoleOrganization()
    {
        // The asking service decides which roles count from where the caller stands, so it has
        // to be told where each one was defined.
        var provider = Substitute.For<IUserContextProvider>();
        provider.GetAsync(Arg.Any<CancellationToken>()).Returns(new UserContext(
            DanaId,
            PlatformApp,
            Acme,
            [new Grant(5, DomainAccessType.Write, Acme), new Grant(2, DomainAccessType.Read, Root)]));

        var context = await new GetCallerContext(provider)
            .Handle(new GetCallerContextQuery(), TestContext.Current.CancellationToken);

        context.Grants.ShouldBe([new GrantDto(5, SdkAccessType.Write, Acme), new GrantDto(2, SdkAccessType.Read, Root)]);
    }

    [Fact]
    public async Task GetCallerContext_WhenTheIdentityMapsToNoUser_IsForbidden()
    {
        // The asking service reads the 403 as "nobody", exactly as Access's own gate would.
        var provider = Substitute.For<IUserContextProvider>();
        provider.GetAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromException<UserContext>(new ForbiddenException("The caller belongs to no user.")));

        await Should.ThrowAsync<ForbiddenException>(() => new GetCallerContext(provider)
            .Handle(new GetCallerContextQuery(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GetOrganizationAncestry_ReturnsTheAncestryOrganizationFirst()
    {
        var ancestry = Substitute.For<IOrganizationAncestry>();
        ancestry.AncestryOfAsync(Acme, Arg.Any<CancellationToken>()).Returns([Acme, Root]);

        var answer = await new GetOrganizationAncestry(ancestry)
            .Handle(new GetOrganizationAncestryQuery { Id = Acme }, TestContext.Current.CancellationToken);

        answer.ShouldBe([Acme, Root]);
    }

    [Fact]
    public async Task GetOrganizationAncestry_ForAnUnknownOrganization_ReturnsEmpty()
    {
        var ancestry = Substitute.For<IOrganizationAncestry>();
        ancestry.AncestryOfAsync(Unknown, Arg.Any<CancellationToken>()).Returns(Array.Empty<Guid>());

        var answer = await new GetOrganizationAncestry(ancestry)
            .Handle(new GetOrganizationAncestryQuery { Id = Unknown }, TestContext.Current.CancellationToken);

        answer.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(typeof(GetCallerContextQuery))]
    [InlineData(typeof(GetOrganizationAncestryQuery))]
    public void AuthorizationContracts_RequireNoPermission(Type contract)
    {
        // Open on purpose: the context is only the caller's own, and the ancestry must resolve
        // for targets outside reach so that they can be refused. What keeps a browser away from
        // them is the BFF's route table, not a permission.
        contract.GetCustomAttribute<NoPermissionRequiredAttribute>().ShouldNotBeNull();
        contract.GetCustomAttribute<RequiresPermissionAttribute>().ShouldBeNull();
    }
}
