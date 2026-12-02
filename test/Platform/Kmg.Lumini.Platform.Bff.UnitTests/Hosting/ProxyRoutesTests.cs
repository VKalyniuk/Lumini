using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.Platform.Bff.UnitTests.Hosting;

// The routes the browser calls are proxied to services by resource name. A route left
// pointing at a cluster that no longer exists would answer 404 to a page that worked
// yesterday, and only in a running BFF. And what the table leaves out is as deliberate as what
// it holds: a route to an unproxied resource would hand a browser what only the BFF or another
// service may call.
public class ProxyRoutesTests
{
    // The BFF's own appsettings.json, copied next to this assembly by the project reference.
    private static IConfigurationSection ReverseProxy() =>
        new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"), optional: false)
            .Build()
            .GetSection("ReverseProxy");

    private static List<IConfigurationSection> Routes() =>
        ReverseProxy().GetSection("Routes").GetChildren().ToList();

    [Fact]
    public void ProxyRoutes_EveryRoute_TargetsTheClusterItsKeyNames()
    {
        // "<cluster>-<resource>", and every cluster reaches its service's AppHost resource,
        // "<cluster>api", by service discovery. The cluster is also the token's audience.
        var routes = Routes();
        var clusters = ReverseProxy().GetSection("Clusters").GetChildren().ToList();

        routes.ShouldNotBeEmpty();
        routes.ShouldAllBe(route => route.Key.StartsWith(route["ClusterId"] + "-"));
        routes.Select(route => route["ClusterId"]).Distinct()
            .ShouldBe(clusters.Select(cluster => cluster.Key), ignoreOrder: true);

        clusters.ShouldAllBe(cluster =>
            cluster.GetSection("Destinations").GetChildren().Single()["Address"] == $"http://{cluster.Key}api");
    }

    [Fact]
    public void ProxyRoutes_Subscriptions_GoToTheCustomerCluster()
    {
        var route = Routes().Single(route => route.Key == "customer-subscriptions");

        route["ClusterId"].ShouldBe("customer");
        route["Match:Path"].ShouldBe("/api/subscriptions/{**catch-all}");
    }

    [Fact]
    public void ProxyRoutes_EmailTemplates_GoToTheNotificationsCluster()
    {
        // The cluster id makes the caller token's audience lumini:notifications.
        var route = Routes().Single(route => route.Key == "notifications-email-templates");

        route["ClusterId"].ShouldBe("notifications");
        route["Match:Path"].ShouldBe("/api/email-templates/{**catch-all}");
    }

    [Theory]
    [InlineData("credentials")]
    [InlineData("active-organization")]
    [InlineData("authorization")]
    public void ProxyRoutes_NoRoute_ReachesAnUnproxiedResource(string resource)
    {
        // credentials: passwords, which the BFF handles itself so it can end sessions with them.
        // active-organization: the BFF moves its session only once the switch is accepted.
        // authorization: answers any organization's ancestry; for services, never browsers.
        Routes().ShouldAllBe(route => !route["Match:Path"]!.StartsWith($"/api/{resource}"));
    }
}
