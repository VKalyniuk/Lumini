using System.Net;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.Quant.Bff.Languages;
using Kmg.Lumini.Quant.Web.Localisation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The languages Quant offers come from its application's context in the shared cache (spec
// Q-058, R6-R9). The host factory points at a cache nobody listens on, so these tests also show
// that Quant starts and serves in English with the cache away.
public partial class QuantBffHostTests
{
    [Fact]
    public void Services_Host_SnapshotIsOfferedLanguagesAndHostedService()
    {
        using var _ = CreateClient();
        var snapshot = factory.Services.GetRequiredService<OfferedLanguagesSnapshot>();

        factory.Services.GetRequiredService<IOfferedLanguages>().ShouldBeSameAs(snapshot);
        factory.Services.GetServices<IHostedService>().ShouldContain(service => ReferenceEquals(service, snapshot));
    }

    [Fact]
    public void Services_Host_HasNoCacheService()
    {
        using var _ = CreateClient();

        // Quant may read its application's context and write nothing (the quant cache user).
        factory.Services.GetService<ICacheReader>().ShouldNotBeNull();
        factory.Services.GetService<ICacheService>().ShouldBeNull();
    }

    [Fact]
    public async Task Get_Home_CacheUnreachable_RendersInEnglish()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync("/", Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        html.ShouldContain("<html lang=\"en\"");
        factory.Services.GetRequiredService<IOfferedLanguages>().Offered.ShouldBe([QuantLanguage.En]);
    }

    [Fact]
    public async Task Get_UkHome_CacheUnreachable_Redirects302ToEnglish()
    {
        using var client = CreateClient();

        using var response = await client.GetAsync("/uk", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location?.OriginalString.ShouldBe("/");
    }
}
