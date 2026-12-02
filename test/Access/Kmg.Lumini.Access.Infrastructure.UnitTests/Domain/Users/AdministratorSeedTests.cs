using Kmg.Lumini.Access.Infrastructure.Domain.Users;

namespace Kmg.Lumini.Access.Infrastructure.UnitTests.Domain.Users;

// The database half of seeding is left to the integration tier; the decision is here,
// because it is the part that can be wrong in a way nobody notices - a back door that
// reinstates itself on every restart, or a deployment nobody can sign in to.
public class AdministratorSeedTests
{
    [Fact]
    public void PasswordSeed_WhenAUsableHashExists_DoesNothing()
    {
        // Applying the configured value on every start would make it a permanent back door
        // and would undo the administrator's own change at the next restart.
        AdministratorSeed.Decide(hasUsablePassword: true, configuredPassword: "a configured one")
            .ShouldBe(AdministratorSeedAction.None);
    }

    [Fact]
    public void PasswordSeed_WhenNoHashExists_SetsItAndForcesAChange()
    {
        // The forced change is not decided here - it is what LocalCredential.SetPassword
        // means - but this is the path that reaches it.
        AdministratorSeed.Decide(hasUsablePassword: false, configuredPassword: "a configured one")
            .ShouldBe(AdministratorSeedAction.Apply);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void PasswordSeed_WhenConfigurationIsAbsent_DoesNothingAndWarns(string? configured)
    {
        // Not a refusal to start: local runs and CI configure no secret, and a platform whose
        // administrator has no password yet is useless rather than dangerous. It is worth
        // saying out loud, though, because nobody can sign in.
        AdministratorSeed.Decide(hasUsablePassword: false, configuredPassword: configured)
            .ShouldBe(AdministratorSeedAction.MissingConfiguration);
    }

    [Fact]
    public void PasswordSeed_WithAPasswordAlreadySetAndNoConfiguration_StillDoesNothing()
    {
        AdministratorSeed.Decide(hasUsablePassword: true, configuredPassword: null)
            .ShouldBe(AdministratorSeedAction.None);
    }
}
