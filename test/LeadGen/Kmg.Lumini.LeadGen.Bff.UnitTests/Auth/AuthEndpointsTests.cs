using System.Net;
using System.Text.Json;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.ActiveOrganizations.Commands;
using Kmg.Lumini.Access.Sdk.Credentials;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;
using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Bff.Auth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Kmg.Lumini.LeadGen.Bff.UnitTests.Auth;

// Spec LG-006, rules 1-3 and 6: the Platform BFF's /auth routes, for the LeadGen application,
// with only the subset the spec enables.
public class AuthEndpointsTests
{
    private static readonly Guid LeadGenApplication = new("a2000000-0000-0000-0000-000000000003");
    private static readonly Guid PlatformApplication = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid Dana = new("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid DanasSession = new("5e000000-0000-0000-0000-000000000001");
    private static readonly Guid HeadOffice = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid Branch = new("0a000000-0000-0000-0000-000000000002");
    private static readonly DateTimeOffset Now = new(2026, 11, 3, 9, 0, 0, TimeSpan.Zero);

    private static Session SessionFor(Guid applicationId, bool mustChangePassword = false) =>
        SessionPolicy.Start(
            sessionId: DanasSession,
            userId: Dana,
            applicationId: applicationId,
            issuer: "lumini:local",
            subject: Dana.ToString(),
            mustChangePassword: mustChangePassword,
            activeOrganizationId: HeadOffice,
            now: Now);

    [Fact]
    public async Task SignIn_PlatformOnlyMembership_Returns403WithoutSession()
    {
        // The password is right, but Access finds no membership in the application being
        // entered: Dana belongs to the Platform only.
        var credentials = Substitute.For<ICredentialApi>();
        credentials.VerifyAsync(Arg.Any<VerifyCredentialCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result<VerifiedCallerDto?>.Success(
                new VerifiedCallerDto(Dana, "lumini:local", Dana.ToString(), MustChangePassword: false, ActiveOrganizationId: null))));
        var sessions = Substitute.For<ISessionStore>();

        var result = await AuthEndpoints.SignInAsync(
            new AuthEndpoints.SignInRequest("dana@example.test", "a password"),
            credentials,
            sessions,
            new BffOptions { ApplicationId = LeadGenApplication },
            new FakeTimeProvider(Now),
            CancellationToken.None);

        result.ShouldBeOfType<StatusCodeHttpResult>().StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        await credentials.Received(1).VerifyAsync(
            Arg.Is<VerifyCredentialCommand>(command => command.ApplicationId == LeadGenApplication),
            Arg.Any<CancellationToken>());
        await sessions.DidNotReceive().AddAsync(Arg.Any<Session>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Session_OtherApplicationToken_IsSignedOut()
    {
        // A live session, but one the Platform BFF issued: presented here, it is no session.
        var sessions = Substitute.For<ISessionStore>();
        sessions.FindByTokenHashAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Session?>(SessionFor(PlatformApplication)));

        var services = new ServiceCollection();
        services.AddSingleton(sessions);
        services.AddSingleton(new BffOptions { ApplicationId = LeadGenApplication });
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
        services.AddScoped<CurrentSession>();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        IResult? answered = null;
        var app = new ApplicationBuilder(provider);
        app.UseBffSession();
        app.Run(context =>
        {
            answered = AuthEndpoints.Session(context.RequestServices.GetRequiredService<CurrentSession>());
            return Task.CompletedTask;
        });

        var token = SessionToken.Encode(Enumerable.Repeat((byte)7, SessionToken.ByteLength).ToArray());
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Path = "/auth/session";
        context.Request.Headers.Authorization = $"Bearer {token}";

        await app.Build()(context);

        var session = answered.ShouldBeAssignableTo<IValueHttpResult>().ShouldNotBeNull()
            .Value.ShouldBeOfType<AuthEndpoints.SessionResponse>();
        session.SignedIn.ShouldBeFalse();
        session.MustChangePassword.ShouldBeFalse();
        scope.ServiceProvider.GetRequiredService<CurrentSession>().Value.ShouldBeNull();

        // Not slid either: it is not this application's to keep alive.
        await sessions.DidNotReceive().SlideAsync(Arg.Any<Guid>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void AuthEndpoints_EnabledSubset_PreservesPlatformContractsAndForcedChangeGate()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddSingleton(Substitute.For<ICredentialApi>());
        builder.Services.AddSingleton(Substitute.For<IActiveOrganizationApi>());
        builder.Services.AddSingleton(Substitute.For<ISessionStore>());
        builder.Services.AddSingleton(new BffOptions { ApplicationId = LeadGenApplication });
        builder.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
        builder.Services.AddScoped<CurrentSession>();
        var app = builder.Build();
        app.MapAuthEndpoints();

        var routes = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(endpoint => (
                Method: endpoint.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods.Single(),
                Path: endpoint.RoutePattern.RawText,
                RateLimit: endpoint.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName))
            .ToList();

        // Exactly the enabled subset: no change-email, no administrator's set-password. The
        // anonymous routes keep the Platform's rate limits and buckets.
        routes.ShouldBe(
            [
                ("GET", "/auth/session", null),
                ("POST", "/auth/sign-in", ConfigureAuth.SignInPolicy),
                ("POST", "/auth/sign-out", null),
                ("POST", "/auth/change-password", null),
                ("POST", "/auth/invitation", ConfigureAuth.InvitationPolicy),
                ("POST", "/auth/forgot-password", ConfigureAuth.PasswordResetPolicy),
                ("POST", "/auth/reset-password", ConfigureAuth.PasswordResetPolicy),
                ("POST", "/auth/active-organization", null)
            ],
            ignoreOrder: true);
        ConfigureAuth.SignInAttemptsPerMinute.ShouldBe(20);

        // The JSON the Platform's browser client already speaks.
        JsonSerializer.Serialize(new AuthEndpoints.SignInResponse("t", true), JsonSerializerOptions.Web)
            .ShouldBe("""{"token":"t","mustChangePassword":true}""");
        JsonSerializer.Serialize(new AuthEndpoints.SessionResponse(true, false), JsonSerializerOptions.Web)
            .ShouldBe("""{"signedIn":true,"mustChangePassword":false}""");
        JsonSerializer.Deserialize<AuthEndpoints.SignInRequest>("""{"email":"e","password":"p"}""", JsonSerializerOptions.Web)
            .ShouldBe(new AuthEndpoints.SignInRequest("e", "p"));
        JsonSerializer.Deserialize<AuthEndpoints.ChangePasswordRequest>("""{"currentPassword":"c","newPassword":"n"}""", JsonSerializerOptions.Web)
            .ShouldBe(new AuthEndpoints.ChangePasswordRequest("c", "n"));
        JsonSerializer.Deserialize<AuthEndpoints.AcceptInvitationRequest>("""{"token":"t","password":"p"}""", JsonSerializerOptions.Web)
            .ShouldBe(new AuthEndpoints.AcceptInvitationRequest("t", "p"));
        JsonSerializer.Deserialize<AuthEndpoints.ForgotPasswordRequest>("""{"email":"e"}""", JsonSerializerOptions.Web)
            .ShouldBe(new AuthEndpoints.ForgotPasswordRequest("e"));
        JsonSerializer.Deserialize<AuthEndpoints.ResetPasswordRequest>("""{"token":"t","password":"p"}""", JsonSerializerOptions.Web)
            .ShouldBe(new AuthEndpoints.ResetPasswordRequest("t", "p"));
        JsonSerializer.Deserialize<AuthEndpoints.SetActiveOrganizationRequest>($$"""{"organizationId":"{{Branch}}"}""", JsonSerializerOptions.Web)
            .ShouldBe(new AuthEndpoints.SetActiveOrganizationRequest(Branch));

        // With a password change outstanding, only the way out is open: changing it, signing
        // out, asking what is wrong and the token-based recovery routes. Nothing else that acts.
        string[] open = ["/auth/session", "/auth/sign-out", "/auth/change-password", "/auth/invitation", "/auth/forgot-password", "/auth/reset-password"];
        string[] closed = ["/auth/sign-in", "/auth/active-organization", "/api/users/me", "/api/searches"];
        foreach (var path in open)
        {
            MustChangePasswordGate.Allows(path, mustChangePassword: true).ShouldBeTrue(path);
        }

        foreach (var path in closed)
        {
            MustChangePasswordGate.Allows(path, mustChangePassword: true).ShouldBeFalse(path);
            MustChangePasswordGate.Allows(path, mustChangePassword: false).ShouldBeTrue(path);
        }
    }

    [Theory]
    [InlineData("accepted")]
    [InlineData("forbidden")]
    [InlineData("not-found")]
    [InlineData("no-answer")]
    [InlineData("signed-out")]
    public async Task SwitchOrganization_RefusalOrSuccess_ChangesSessionOnlyAfterAcceptance(string outcome)
    {
        var activeOrganization = Substitute.For<IActiveOrganizationApi>();
        activeOrganization.SetAsync(Arg.Any<SetActiveOrganizationCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Result>(outcome switch
            {
                "accepted" => new Result(),
                "forbidden" => new Result { IsSuccess = false, StatusCode = HttpStatusCode.Forbidden, ExceptionMessage = "refused" },
                "not-found" => new Result { IsSuccess = false, StatusCode = HttpStatusCode.NotFound, ExceptionMessage = "refused" },
                _ => null!
            }));
        var sessions = Substitute.For<ISessionStore>();
        var current = new CurrentSession { Value = outcome == "signed-out" ? null : SessionFor(LeadGenApplication) };

        var result = await AuthEndpoints.SetActiveOrganizationAsync(
            new AuthEndpoints.SetActiveOrganizationRequest(Branch), activeOrganization, sessions, current, CancellationToken.None);

        switch (outcome)
        {
            case "accepted":
                result.ShouldBeOfType<NoContent>();
                await activeOrganization.Received(1).SetAsync(
                    Arg.Is<SetActiveOrganizationCommand>(command => command.OrganizationId == Branch), Arg.Any<CancellationToken>());
                await sessions.Received(1).SetActiveOrganizationAsync(DanasSession, Branch, Arg.Any<CancellationToken>());
                return;
            case "signed-out":
                result.ShouldBeOfType<UnauthorizedHttpResult>();
                await activeOrganization.DidNotReceive().SetAsync(Arg.Any<SetActiveOrganizationCommand>(), Arg.Any<CancellationToken>());
                break;
            default:
                // The service's own refusal travels back; 502 when there was none to pass on.
                result.ShouldBeOfType<StatusCodeHttpResult>().StatusCode.ShouldBe(outcome switch
                {
                    "forbidden" => StatusCodes.Status403Forbidden,
                    "not-found" => StatusCodes.Status404NotFound,
                    _ => StatusCodes.Status502BadGateway
                });
                break;
        }

        await sessions.DidNotReceive().SetActiveOrganizationAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }
}
