using Kmg.Lumini.Platform.Web.Auth;
using Microsoft.JSInterop;

namespace Kmg.Lumini.Platform.Web.UnitTests.Auth;

// The other tabs hear of a switch only when the stored value changes, so what is written decides
// whether they hear of it at all.
public class LocalStorageActiveOrganizationBroadcastTests
{
    [Fact]
    public void LocalStorageActiveOrganizationBroadcast_Announce_WritesTheOrganizationAndTheInstant()
    {
        var runtime = Substitute.For<IJSInProcessRuntime>();
        var time = Substitute.For<TimeProvider>();
        time.GetUtcNow().Returns(DateTimeOffset.FromUnixTimeMilliseconds(1_790_000_000_000));
        var organization = Guid.Parse("c3000000-0000-0000-0000-000000000001");

        new LocalStorageActiveOrganizationBroadcast(runtime, time).Announce(organization);

        var call = runtime.ReceivedCalls().Single();
        var arguments = call.GetArguments();
        arguments[0].ShouldBe("localStorage.setItem");
        ((object?[])arguments[1]!).ShouldBe(
            [LocalStorageActiveOrganizationBroadcast.Key, "c3000000-0000-0000-0000-000000000001:1790000000000"]);
    }
}
