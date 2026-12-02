using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class ProviderNoticesTests
{
    private const string Terms = "https://leadgen.example/terms";
    private const string Privacy = "https://leadgen.example/privacy";

    private static IConfiguration Configuration(string? terms, string? privacy) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ProviderNotices:TermsOfUseUrl"] = terms,
            ["ProviderNotices:PrivacyPolicyUrl"] = privacy
        })
        .Build();

    [Theory]
    [InlineData(null, Privacy, true)]
    [InlineData(Terms, null, true)]
    [InlineData("", Privacy, true)]
    [InlineData("not an address", Privacy, true)]
    [InlineData("javascript:alert(1)", Privacy, true)]
    [InlineData(Terms, "/privacy", true)]
    [InlineData("http://leadgen.example/terms", Privacy, true)]
    [InlineData(Terms, "http://leadgen.example/privacy", true)]
    [InlineData("ftp://leadgen.example/terms", Privacy, false)]
    public async Task ProviderNotices_MissingInvalidOrInsecureDeploymentUrl_DisablesProviderPresentation(
        string? terms, string? privacy, bool requireHttps)
    {
        var notices = ProviderNotices.Read(Configuration(terms, privacy), requireHttps);

        notices.IsValid.ShouldBeFalse();

        // Even a service that allows everything offers no run and no live content without them.
        var api = Substitute.For<ISearchApi>();
        api.GetCapabilitiesAsync(Arg.Any<CancellationToken>()).Returns(
            Result<SearchCapabilitiesDto>.Success(new SearchCapabilitiesDto { CanRunSearch = true, CanTransformLiveResults = true }));
        var state = new SearchCapabilitiesState(api, notices);

        await state.LoadAsync(null);

        state.CanRunSearch.ShouldBeFalse();
        state.CanShowLiveContent.ShouldBeFalse();
        state.CanTransformLiveResults.ShouldBeFalse();
        state.RunUnavailableReason.ShouldBe(SearchMessages.RunUnavailable);

        // A valid notice of the pair still stays linkable; an invalid one is dropped, never repaired.
        ProviderNotices.Read(Configuration(Terms, privacy), requireHttps).TermsOfUseUrl.ShouldBe(Terms);
        ProviderNotices.Read(Configuration(terms, Privacy), requireHttps).PrivacyPolicyUrl.ShouldBe(Privacy);

        // Plain HTTP is accepted only outside a deployment, and both valid notices enable presentation.
        ProviderNotices.From("http://localhost:5000/terms", "http://localhost:5000/privacy", requireHttps: false).IsValid.ShouldBeTrue();
        ProviderNotices.Read(Configuration(Terms, Privacy), requireHttps: true).ShouldBe(new ProviderNotices(Terms, Privacy));
    }
}
