using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.Notifications.Application.UnitTests;

public class FrontendOptionsTests
{
    private static IConfiguration Configuration(string? baseUrl) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(baseUrl is null
                ? []
                : [new KeyValuePair<string, string?>("Frontend:BaseUrl", baseUrl)])
            .Build();

    [Fact]
    public void FrontendOptions_MissingBaseUrl_Throws() =>
        Should.Throw<InvalidOperationException>(() => FrontendOptions.Read(Configuration(null)));

    [Theory]
    [InlineData("/invitation")]
    [InlineData("lumini.example")]
    [InlineData("ftp://lumini.example")]
    public void FrontendOptions_RelativeBaseUrl_Throws(string baseUrl) =>
        Should.Throw<InvalidOperationException>(() => FrontendOptions.Read(Configuration(baseUrl)));
}
