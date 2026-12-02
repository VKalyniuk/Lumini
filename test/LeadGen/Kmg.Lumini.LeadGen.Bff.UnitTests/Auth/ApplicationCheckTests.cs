using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using Kmg.Lumini.LeadGen.Bff.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace Kmg.Lumini.LeadGen.Bff.UnitTests.Auth;

// Spec LG-006, rule 8: the Platform BFF's startup check, asked as the service "leadgen" about
// the application this BFF's own appsettings.json names.
public class ApplicationCheckTests
{
    private static readonly Guid LeadGenApplication = new("a2000000-0000-0000-0000-000000000003");

    // Answers "no answer" first, then "it exists".
    private sealed class Recorder : HttpMessageHandler
    {
        public List<HttpRequestMessage> Sent { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Sent.Add(request);

            return Task.FromResult(Sent.Count == 1
                ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                : new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { isSuccess = true, data = true, statusCode = "ok" })
                });
        }
    }

    [Fact]
    public async Task ApplicationCheck_LeadGenService_UsesConfiguredIdentityAndExistingRetryPolicy()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Configuration
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"), optional: false)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CallerToken:ServiceName"] = "leadgen",
                ["CallerToken:SigningKey"] = "a signing key long enough for HMAC-SHA256 to accept it"
            });
        builder.AddBffAuth();

        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 11, 3, 9, 0, 0, TimeSpan.Zero));
        builder.Services.AddSingleton<TimeProvider>(clock);
        var recorder = new Recorder();
        builder.Services.AddHttpClient(ApplicationCheck.ClientName).ConfigurePrimaryHttpMessageHandler(() => recorder);

        await using var services = builder.Services.BuildServiceProvider();
        var check = services.GetRequiredService<ApplicationCheck>().EnsureApplicationExistsAsync(TestContext.Current.CancellationToken);

        // Drives the fake clock past each retry pause until the check completes.
        for (var tick = 0; tick < 100 && !check.IsCompleted; tick++)
        {
            await Task.Yield();
            clock.Advance(ApplicationCheck.RetryInterval);
        }

        await check;

        // The existing policy: a failure is no answer, retried every 5 seconds for a minute.
        ApplicationCheck.RetryInterval.ShouldBe(TimeSpan.FromSeconds(5));
        ApplicationCheck.Deadline.ShouldBe(TimeSpan.FromSeconds(60));
        recorder.Sent.Count.ShouldBe(2);

        // The configured identity: this application, asked as the service leadgen, of Access.
        var request = recorder.Sent[^1];
        request.RequestUri!.ToString().ShouldBe($"http://accessapi/api/applications/{LeadGenApplication}/exists");
        var token = new JwtSecurityTokenHandler().ReadJwtToken(request.Headers.Authorization!.Parameter);
        token.Claims.Single(claim => claim.Type == "svc").Value.ShouldBe("leadgen");
        token.Audiences.ShouldBe(["lumini:access"]);
    }
}
