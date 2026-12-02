using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.ServiceDefaults.UnitTests;

// Covers the rule that replaced the old `if (IsDevelopment())` gate around the health
// endpoints: they exist in every environment, but answer only on the management port,
// which the k8s Service never publishes. See docs/Selfhosted/01-K3s-Deployment.md §7.
public class ManagementPortTests
{
    private const int Management = 8081;
    private const int App = 8080;

    private static IConfiguration Configuration(params (string Key, string? Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string?>(v.Key, v.Value)))
            .Build();

    private static DefaultHttpContext RequestOn(int localPort)
    {
        var context = new DefaultHttpContext();
        context.Connection.LocalPort = localPort;

        return context;
    }

    [Fact]
    public void Read_WhenPortConfigured_ReturnsPort()
    {
        var configuration = Configuration((ManagementPort.ConfigurationKey, Management.ToString()));

        ManagementPort.Read(configuration).ShouldBe(Management);
    }

    [Fact]
    public void Read_WhenKeyMissing_ReturnsNull()
    {
        // Local runs and the Aspire AppHost set no management port.
        ManagementPort.Read(Configuration()).ShouldBeNull();
    }

    [Fact]
    public void Read_WhenKeyIsEmpty_ReturnsNull()
    {
        // The chart omits the env var entirely when managementPort is blank, but an
        // empty value must not be read as port 0.
        var configuration = Configuration((ManagementPort.ConfigurationKey, ""));

        ManagementPort.Read(configuration).ShouldBeNull();
    }

    [Fact]
    public async Task RestrictToPort_WhenRequestArrivesOnManagementPort_InvokesNext()
    {
        var invoked = false;
        var restricted = ManagementPort.RestrictToPort(_ => { invoked = true; return Task.CompletedTask; }, Management);

        var context = RequestOn(Management);
        await restricted(context);

        invoked.ShouldBeTrue();
        context.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task RestrictToPort_WhenRequestArrivesOnAppPort_ReturnsNotFoundWithoutInvokingNext()
    {
        var invoked = false;
        var restricted = ManagementPort.RestrictToPort(_ => { invoked = true; return Task.CompletedTask; }, Management);

        var context = RequestOn(App);
        await restricted(context);

        invoked.ShouldBeFalse();
        context.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task RestrictToPort_WhenHostHeaderClaimsManagementPort_StillMatchesOnConnectionPort()
    {
        // The check is on the connection's local port, not the Host header, so a forged
        // header cannot reach the endpoint through the published app port.
        var invoked = false;
        var restricted = ManagementPort.RestrictToPort(_ => { invoked = true; return Task.CompletedTask; }, Management);

        var context = RequestOn(App);
        context.Request.Host = new HostString("service", Management);
        await restricted(context);

        invoked.ShouldBeFalse();
        context.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task RequireManagementPort_WhenPortConfigured_RestrictsTheMappedDelegate()
    {
        var invoked = false;
        var builder = new RecordingEndpointConventionBuilder();

        builder.RequireManagementPort(Management);
        var pipeline = builder.Build(_ => { invoked = true; return Task.CompletedTask; });

        var onAppPort = RequestOn(App);
        await pipeline(onAppPort);
        invoked.ShouldBeFalse();
        onAppPort.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);

        await pipeline(RequestOn(Management));
        invoked.ShouldBeTrue();
    }

    [Fact]
    public async Task RequireManagementPort_WhenPortIsNull_LeavesTheMappedDelegateUntouched()
    {
        // No management port (local run): health stays reachable on the app's own port.
        var invoked = false;
        var builder = new RecordingEndpointConventionBuilder();

        builder.RequireManagementPort(managementPort: null);
        var pipeline = builder.Build(_ => { invoked = true; return Task.CompletedTask; });

        var context = RequestOn(App);
        await pipeline(context);

        invoked.ShouldBeTrue();
        context.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
    }

    [Fact]
    public void RequireManagementPort_ReturnsTheSameBuilder_SoConventionsChain()
    {
        var builder = new RecordingEndpointConventionBuilder();

        builder.RequireManagementPort(Management).ShouldBeSameAs(builder);
    }

    // Stands in for what MapHealthChecks returns: collects conventions and applies them
    // to an endpoint the way routing does at build time, after the delegate is set.
    private sealed class RecordingEndpointConventionBuilder : IEndpointConventionBuilder
    {
        private readonly List<Action<EndpointBuilder>> _conventions = [];

        public void Add(Action<EndpointBuilder> convention) => _conventions.Add(convention);

        public RequestDelegate Build(RequestDelegate mapped)
        {
            var endpoint = new RouteEndpointBuilder(mapped, RoutePatternFactory.Parse("/health"), order: 0);

            foreach (var convention in _conventions)
            {
                convention(endpoint);
            }

            return endpoint.RequestDelegate!;
        }
    }
}
