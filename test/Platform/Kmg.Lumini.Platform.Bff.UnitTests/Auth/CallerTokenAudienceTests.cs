using Kmg.Lumini.Platform.Bff.Auth;
using Yarp.ReverseProxy.Configuration;

namespace Kmg.Lumini.Platform.Bff.UnitTests.Auth;

// A token is minted for the service it goes to, and each service accepts only its own: these
// pin which audience each kind of request carries.
public class CallerTokenAudienceTests
{
    [Fact]
    public void CallerTokenAudience_For_IsLuminiColonTheClusterId()
    {
        CallerTokenAudience.For("customer").ShouldBe("lumini:customer");
    }

    [Fact]
    public void CallerTokenAudience_ForAProxiedRoute_IsThatRoutesCluster()
    {
        var route = new RouteConfig { RouteId = "customer-subscriptions", ClusterId = "customer" };

        CallerTokenAudience.ForRoute(route).ShouldBe("lumini:customer");
    }

    [Fact]
    public void CallerTokenAudience_ForTheBffsOwnSdkCalls_IsAccess()
    {
        // The BFF's own SDK calls - sign-in, passwords, the organization switch - all go to Access.
        CallerTokenAudience.ForSdk.ShouldBe("lumini:access");
    }
}
