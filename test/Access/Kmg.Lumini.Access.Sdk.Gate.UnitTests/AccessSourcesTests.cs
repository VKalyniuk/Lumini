using System.Net;
using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Authorization;
using DomainAccessType = Kmg.Lumini.BuildingBlocks.Domain.Authorization.AccessType;
using SdkAccessType = Kmg.Lumini.BuildingBlocks.Sdk.Authorization.AccessType;

namespace Kmg.Lumini.Access.Sdk.Gate.UnitTests;

// On a cache miss a service's gate asks Access for facts. What comes back is mapped exactly; "nobody"
// stays "nobody"; and anything that is not an answer is a platform failure - never a refusal,
// which would make a misconfigured audience look like a working fail-closed system.
public class AccessSourcesTests
{
    private static readonly Guid DanaId = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid PlatformApp = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid Root = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid Unknown = new("0f000000-0000-0000-0000-000000000001");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static IAuthorizationApi AnsweringContext(Result<CallerContextDto> result)
    {
        var access = Substitute.For<IAuthorizationApi>();
        access.GetCallerContextAsync(Arg.Any<CancellationToken>()).Returns(result);
        return access;
    }

    private static IAuthorizationApi AnsweringAncestry(Result<List<Guid>> result)
    {
        var access = Substitute.For<IAuthorizationApi>();
        access.GetOrganizationAncestryAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(result);
        return access;
    }

    private static Task<UserContext?> Load(IAuthorizationApi access) =>
        new AccessUserContextSource(access).LoadAsync(PlatformApp, "lumini:local", "dana", Token);

    [Fact]
    public async Task AccessUserContextSource_MapsTheContextAndItsGrants()
    {
        var access = AnsweringContext(Result<CallerContextDto>.Success(new CallerContextDto(
            DanaId, PlatformApp, Acme, [new GrantDto(5, SdkAccessType.Write), new GrantDto(2, SdkAccessType.Read)])));

        var context = (await Load(access)).ShouldNotBeNull();

        context.UserId.ShouldBe(DanaId);
        context.ApplicationId.ShouldBe(PlatformApp);
        context.MembershipOrganizationId.ShouldBe(Acme);
        context.Grants.ShouldBe([new Grant(5, DomainAccessType.Write), new Grant(2, DomainAccessType.Read)]);
    }

    [Fact]
    public async Task AccessUserContextSource_CarriesEachGrantsRoleOrganization()
    {
        // Which roles count is decided here, from where the caller stands, so where each was
        // defined has to survive the trip.
        var access = AnsweringContext(Result<CallerContextDto>.Success(new CallerContextDto(
            DanaId, PlatformApp, Acme,
            [new GrantDto(5, SdkAccessType.Write, Acme), new GrantDto(2, SdkAccessType.Read, Root)])));

        var context = (await Load(access)).ShouldNotBeNull();

        context.Grants.ShouldBe([new Grant(5, DomainAccessType.Write, Acme), new Grant(2, DomainAccessType.Read, Root)]);
    }

    [Fact]
    public async Task AccessUserContextSource_GrantWithoutRoleOrganization_KeepsItWithNoRoleOrganization()
    {
        // An older Access does not say where a role was defined. The grant is kept, saying
        // nothing, so it counts as it did before rather than being dropped.
        var access = AnsweringContext(Result<CallerContextDto>.Success(new CallerContextDto(
            DanaId, PlatformApp, Acme, [new GrantDto(5, SdkAccessType.Write)])));

        var context = (await Load(access)).ShouldNotBeNull();

        context.Grants.ShouldBe([new Grant(5, DomainAccessType.Write, null)]);
    }

    [Fact]
    public async Task AccessUserContextSource_DropsGrantsOfUnknownEntityTypes()
    {
        // A grant this build cannot check cannot be honoured.
        var access = AnsweringContext(Result<CallerContextDto>.Success(new CallerContextDto(
            DanaId, PlatformApp, Acme, [new GrantDto(5, SdkAccessType.Write), new GrantDto(9999, SdkAccessType.Write)])));

        var context = (await Load(access)).ShouldNotBeNull();

        context.Grants.ShouldBe([new Grant(5, DomainAccessType.Write)]);
    }

    [Fact]
    public async Task AccessUserContextSource_WhenAccessAnswersForbidden_ReturnsNull()
    {
        var access = AnsweringContext(
            Result<CallerContextDto>.Failure("The caller belongs to no user.", HttpStatusCode.Forbidden));

        (await Load(access)).ShouldBeNull();
    }

    [Fact]
    public async Task AccessUserContextSource_WhenAccessAnswersUnauthorized_ThrowsSourceUnavailable()
    {
        // What a misconfigured audience looks like from here: Access saw no caller.
        var access = AnsweringContext(
            Result<CallerContextDto>.Failure("The request carries no identity.", HttpStatusCode.Unauthorized));

        var thrown = await Should.ThrowAsync<AuthorizationSourceUnavailableException>(() => Load(access));

        thrown.Message.ShouldContain("401");
    }

    [Fact]
    public async Task AccessUserContextSource_WhenAccessFailsOtherwise_ThrowsSourceUnavailable()
    {
        var access = Substitute.For<IAuthorizationApi>();
        access.GetCallerContextAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromException<Result<CallerContextDto>>(new HttpRequestException("Connection refused")));

        await Should.ThrowAsync<AuthorizationSourceUnavailableException>(() => Load(access));
    }

    [Fact]
    public async Task AccessOrganizationAncestrySource_ReturnsTheAncestryAsAnswered()
    {
        var access = AnsweringAncestry(Result<List<Guid>>.Success([Acme, Root]));

        var ancestry = await new AccessOrganizationAncestrySource(access).LoadAsync(Acme, Token);

        ancestry.ShouldBe([Acme, Root]);
        await access.Received(1).GetOrganizationAncestryAsync(Acme, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AccessOrganizationAncestrySource_ForAnUnknownOrganization_ReturnsEmpty()
    {
        var access = AnsweringAncestry(Result<List<Guid>>.Success([]));

        var ancestry = await new AccessOrganizationAncestrySource(access).LoadAsync(Unknown, Token);

        ancestry.ShouldBeEmpty();
    }

    [Fact]
    public async Task AccessOrganizationAncestrySource_WhenAccessFails_ThrowsSourceUnavailable()
    {
        var access = AnsweringAncestry(
            Result<List<Guid>>.Failure("An unexpected error occurred.", HttpStatusCode.InternalServerError));

        await Should.ThrowAsync<AuthorizationSourceUnavailableException>(
            () => new AccessOrganizationAncestrySource(access).LoadAsync(Acme, Token));
    }
}
