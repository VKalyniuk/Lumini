using Kmg.Lumini.Access.Application.PasswordResets;
using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.Access.Application.UnitTests.PasswordResets;

public class PasswordResetOptionsTests
{
    private static IConfiguration Configuration(params (string Key, string Value)[] settings) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(setting => new KeyValuePair<string, string?>(setting.Key, setting.Value)))
            .Build();

    [Fact]
    public void PasswordResetOptions_Default_IsOneHour() =>
        PasswordResetOptions.Read(Configuration()).Lifetime.ShouldBe(TimeSpan.FromHours(1));

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("-01:00:00")]
    public void PasswordResetOptions_NonPositiveLifetime_Throws(string lifetime) =>
        Should.Throw<InvalidOperationException>(
            () => PasswordResetOptions.Read(Configuration(("PasswordReset:Lifetime", lifetime))));
}
