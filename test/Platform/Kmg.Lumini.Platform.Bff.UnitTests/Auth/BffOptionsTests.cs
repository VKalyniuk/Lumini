using Kmg.Lumini.Platform.Bff.Auth;

namespace Kmg.Lumini.Platform.Bff.UnitTests.Auth;

public class BffOptionsTests
{
    private static readonly Guid PlatformApplication = new("a2000000-0000-0000-0000-000000000001");

    [Fact]
    public void EnsureConfigured_WhenApplicationIdIsEmpty_Throws()
    {
        // A BFF that does not know which application it serves would write sessions
        // belonging to no application at all, and every one of them would be refused
        // somewhere further away from the cause.
        var options = new BffOptions();

        Should.Throw<InvalidOperationException>(options.EnsureConfigured)
            .Message.ShouldContain($"{BffOptions.Section}:ApplicationId");
    }

    [Fact]
    public void EnsureConfigured_WhenApplicationIdIsSet_Returns()
    {
        // Set is all it checks. Whether the Access service has such an application is a
        // question this BFF has no caller to ask with - see spec 003.
        var options = new BffOptions { ApplicationId = PlatformApplication };

        Should.NotThrow(options.EnsureConfigured);
    }
}
