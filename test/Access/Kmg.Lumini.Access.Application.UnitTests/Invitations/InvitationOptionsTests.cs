using Kmg.Lumini.Access.Application.Invitations;
using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.Access.Application.UnitTests.Invitations;

public class InvitationOptionsTests
{
    private static IConfiguration Configuration(params (string Key, string Value)[] settings) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(setting => new KeyValuePair<string, string?>(setting.Key, setting.Value)))
            .Build();

    [Fact]
    public void InvitationOptions_Default_IsSevenDays() =>
        InvitationOptions.Read(Configuration()).Lifetime.ShouldBe(TimeSpan.FromDays(7));

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("-1.00:00:00")]
    public void InvitationOptions_NonPositiveLifetime_Throws(string lifetime) =>
        Should.Throw<InvalidOperationException>(
            () => InvitationOptions.Read(Configuration(("Invitation:Lifetime", lifetime))));
}
