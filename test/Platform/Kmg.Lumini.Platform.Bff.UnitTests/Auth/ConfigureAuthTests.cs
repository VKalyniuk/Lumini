using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Platform.Bff.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kmg.Lumini.Platform.Bff.UnitTests.Auth;

public class ConfigureAuthTests
{
    [Fact]
    public void AddBffAuth_WhenApplicationIdIsMissing_ThrowsDuringComposition()
    {
        // The refusal belongs here, not in a hosted service: composition has not started a
        // host yet, so a missing id reads as the configuration error it is instead of a
        // process that starts, fails and restarts until somebody reads the pod log.
        // Empty builder on purpose - no appsettings, no environment variables, nothing that
        // could supply the id behind the test's back.
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());

        Should.Throw<InvalidOperationException>(() => builder.AddBffAuth());
    }

    [Fact]
    public void AddBffAuth_RegistersTheAccessSdkAgainstAccessApi()
    {
        // The credential routes are not proxied: the BFF calls them through the SDK, at an
        // address of its own. It must name the Access service's resource, as the YARP cluster
        // does, or sign-in fails while every proxied page still works.
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Bff:ApplicationId"] = "a2000000-0000-0000-0000-000000000001"
        });
        builder.AddBffAuth();
        // Program.cs registers the clock the caller-token handler needs; AddBffAuth does not.
        builder.Services.AddSingleton(TimeProvider.System);

        using var services = builder.Services.BuildServiceProvider();
        var credentials = services.GetRequiredService<ICredentialApi>();
        var client = (HttpClient)credentials.GetType().GetProperty("Client")!.GetValue(credentials)!;

        client.BaseAddress.ShouldNotBeNull().Host.ShouldBe("accessapi");
        ConfigureAuth.AccessAddress.ShouldBe("http://accessapi");
    }
}
