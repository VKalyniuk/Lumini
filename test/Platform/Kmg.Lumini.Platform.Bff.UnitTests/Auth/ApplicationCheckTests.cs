using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.Platform.Bff.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Kmg.Lumini.Platform.Bff.UnitTests.Auth;

// A mistyped Bff:ApplicationId used to cost a sign-in that granted nothing. Now a definite "no"
// stops the BFF at once, and anything short of an answer is retried until the deadline - Access
// may be mid-rollout, and a failure is not a refusal.
public class ApplicationCheckTests
{
    private static readonly Guid PlatformApplication = new("a2000000-0000-0000-0000-000000000001");

    private static BffOptions Options => new() { ApplicationId = PlatformApplication };

    private static (ApplicationCheck Check, IApplicationApi Access, FakeTimeProvider Clock) Check()
    {
        var access = Substitute.For<IApplicationApi>();
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 10, 11, 9, 0, 0, TimeSpan.Zero));

        return (new ApplicationCheck(access, Options, clock, NullLogger<ApplicationCheck>.Instance), access, clock);
    }

    // Drives the fake clock past each retry pause until the check completes.
    private static async Task RunAsync(Task check, FakeTimeProvider clock)
    {
        for (var tick = 0; tick < 100 && !check.IsCompleted; tick++)
        {
            await Task.Yield();
            clock.Advance(ApplicationCheck.RetryInterval);
        }

        await check;
    }

    [Fact]
    public async Task EnsureApplicationExists_WhenAccessHasIt_Passes()
    {
        var (check, access, clock) = Check();
        access.ExistsAsync(PlatformApplication, Arg.Any<CancellationToken>()).Returns(Result<bool>.Success(true));

        await RunAsync(check.EnsureApplicationExistsAsync(TestContext.Current.CancellationToken), clock);
    }

    [Fact]
    public async Task EnsureApplicationExists_WhenAccessDoesNotHaveIt_ThrowsNamingTheIdWithoutRetrying()
    {
        var (check, access, _) = Check();
        access.ExistsAsync(PlatformApplication, Arg.Any<CancellationToken>()).Returns(Result<bool>.Success(false));

        var thrown = await Should.ThrowAsync<InvalidOperationException>(
            () => check.EnsureApplicationExistsAsync(TestContext.Current.CancellationToken));

        thrown.Message.ShouldContain(PlatformApplication.ToString());
        await access.Received(1).ExistsAsync(PlatformApplication, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureApplicationExists_WhenAccessAnswersAfterARetry_Passes()
    {
        var (check, access, clock) = Check();
        access.ExistsAsync(PlatformApplication, Arg.Any<CancellationToken>()).Returns(
            _ => throw new HttpRequestException("Connection refused"),
            _ => Task.FromResult(Result<bool>.Success(true)));

        await RunAsync(check.EnsureApplicationExistsAsync(TestContext.Current.CancellationToken), clock);

        await access.Received(2).ExistsAsync(PlatformApplication, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureApplicationExists_WhenAccessStaysUnreachable_ThrowsAfterTheDeadline()
    {
        var (check, access, clock) = Check();
        access.ExistsAsync(PlatformApplication, Arg.Any<CancellationToken>())
            .Returns<Task<Result<bool>>>(_ => throw new HttpRequestException("Connection refused"));

        var thrown = await Should.ThrowAsync<InvalidOperationException>(
            () => RunAsync(check.EnsureApplicationExistsAsync(TestContext.Current.CancellationToken), clock));

        thrown.Message.ShouldContain("could not be asked");
        thrown.Message.ShouldContain("Connection refused");
        clock.GetUtcNow().ShouldBeGreaterThanOrEqualTo(new DateTimeOffset(2026, 10, 11, 9, 1, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task EnsureApplicationExists_WhenAccessRefusesTheToken_RetriesThenThrowsNamingTheStatus()
    {
        // A refused token is a misconfiguration, not an answer about the application.
        var (check, access, clock) = Check();
        access.ExistsAsync(PlatformApplication, Arg.Any<CancellationToken>())
            .Returns(Result<bool>.Failure("Unauthorized", HttpStatusCode.Unauthorized));

        var thrown = await Should.ThrowAsync<InvalidOperationException>(
            () => RunAsync(check.EnsureApplicationExistsAsync(TestContext.Current.CancellationToken), clock));

        thrown.Message.ShouldContain("401");
        await access.Received(13).ExistsAsync(PlatformApplication, Arg.Any<CancellationToken>());
    }

    private sealed class Recorder : HttpMessageHandler
    {
        public List<HttpRequestMessage> Sent { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Sent.Add(request);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { isSuccess = true, data = true, statusCode = "ok" })
            });
        }
    }

    [Fact]
    public async Task EnsureApplicationExists_SendsAServiceToken()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CallerToken:ServiceName"] = "platform",
                ["CallerToken:SigningKey"] = "a signing key long enough for HMAC-SHA256 to accept it"
            })
            .Build();
        var recorder = new Recorder();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Options);
        ApplicationCheck.AddApplicationCheck(services, configuration, "http://accessapi");
        services.AddHttpClient(ApplicationCheck.ClientName).ConfigurePrimaryHttpMessageHandler(() => recorder);

        await services.BuildServiceProvider().GetRequiredService<ApplicationCheck>()
            .EnsureApplicationExistsAsync(TestContext.Current.CancellationToken);

        var request = recorder.Sent.Single();
        request.RequestUri!.ToString().ShouldBe($"http://accessapi/api/applications/{PlatformApplication}/exists");
        var token = new JwtSecurityTokenHandler().ReadJwtToken(request.Headers.Authorization!.Parameter);
        token.Claims.Single(claim => claim.Type == "svc").Value.ShouldBe("platform");
        token.Audiences.ShouldBe(["lumini:access"]);
    }
}
