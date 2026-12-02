using Kmg.Lumini.Access.Application.Credentials;

namespace Kmg.Lumini.Access.Application.UnitTests.Credentials;

public class PasswordPolicyTests
{
    private const string Parameter = "password";

    [Fact]
    public void EnsureAcceptable_WhenNothingIsConfigured_RefusesShorterThanTwelve()
    {
        // The default is the strict rule, so a deployment that configures nothing - Stage,
        // Prod - keeps the floor it has today.
        var policy = new PasswordPolicy();

        Should.Throw<ArgumentException>(() => policy.EnsureAcceptable(new string('a', 11), Parameter))
            .Message.ShouldContain("at least 12");
    }

    [Fact]
    public void EnsureAcceptable_WhenNothingIsConfigured_AcceptsTwelve()
    {
        var policy = new PasswordPolicy();

        Should.NotThrow(() => policy.EnsureAcceptable(new string('a', 12), Parameter));
    }

    [Fact]
    public void EnsureAcceptable_WhenTheMinimumIsRelaxed_AcceptsASingleCharacter()
    {
        // What Dev sets. The passwords there guard seeded data on one box.
        var policy = new PasswordPolicy { MinimumLength = 1 };

        Should.NotThrow(() => policy.EnsureAcceptable("a", Parameter));
    }

    [Fact]
    public void EnsureAcceptable_WhenTheMinimumIsRelaxed_StillRefusesAnEmptyPassword()
    {
        // Not a weak password - no authentication at all. A required field a broken client
        // left out must not arrive looking like a deliberate choice.
        var policy = new PasswordPolicy { MinimumLength = 1 };

        Should.Throw<ArgumentException>(() => policy.EnsureAcceptable(string.Empty, Parameter));
    }

    [Fact]
    public void EnsureAcceptable_WhenTheMinimumIsRelaxed_StillRefusesWhitespace()
    {
        var policy = new PasswordPolicy { MinimumLength = 1 };

        Should.Throw<ArgumentException>(() => policy.EnsureAcceptable("   ", Parameter));
    }

    [Fact]
    public void EnsureAcceptable_WhenLongerThanTheMaximum_Throws()
    {
        // A cost rule, not a strength one, and the same in every environment: hashing is
        // slow on purpose, so an unbounded input is arbitrary server work per request.
        var policy = new PasswordPolicy { MinimumLength = 1 };

        Should.Throw<ArgumentException>(
            () => policy.EnsureAcceptable(new string('a', PasswordPolicy.MaximumLength + 1), Parameter));
    }

    [Fact]
    public void EnsureAcceptable_WhenTheMinimumIsRaised_RefusesWhatTheDefaultWouldAccept()
    {
        // The value in force is the one enforced, and the one the refusal names - a message
        // quoting a number the caller was not judged against cannot be acted on.
        var policy = new PasswordPolicy { MinimumLength = 20 };

        Should.Throw<ArgumentException>(() => policy.EnsureAcceptable(new string('a', 12), Parameter))
            .Message.ShouldContain("at least 20");
    }
}
