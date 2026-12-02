using Kmg.Lumini.Access.Application.Credentials;
using Kmg.Lumini.Access.Application.PasswordResets;

namespace Kmg.Lumini.Access.Application.UnitTests.PasswordResets;

public class PasswordResetThrottleTests
{
    [Fact]
    public void PasswordResetThrottle_KeyFor_DiffersFromSignInKey() =>
        PasswordResetThrottle.KeyFor("dana@example.com").ShouldNotBe(SignInThrottle.KeyFor("dana@example.com"));
}
