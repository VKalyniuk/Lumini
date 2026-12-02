using System.Net;
using Kmg.Lumini.Quant.Bff.Hosting;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;
using Kmg.Lumini.ServiceDefaults;
using Microsoft.AspNetCore.Components.Endpoints;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The language in the URL as the running host answers it (spec Q-059, R4-R8): the prefix, the
// redirects to English, the codes that are not a language and the page map.
public partial class QuantBffHostTests
{
    private const string LabPath = "/labs/distributions";

    [Fact]
    public void QuantPages_EveryRoute_MapsToItsPageLanguages()
    {
        using var _ = CreateAllLanguagesClient();
        var endpoints = allLanguages.Services.GetRequiredService<EndpointDataSource>()
            .Endpoints.OfType<RouteEndpoint>()
            .Where(IsComponentEndpoint)
            .ToList();
        endpoints.ShouldNotBeEmpty();
        var pages = allLanguages.Services.GetRequiredService<QuantPages>();
        var englishOnly = factory.Services.GetRequiredService<IOfferedLanguages>();

        foreach (var endpoint in endpoints)
        {
            var route = "/" + (endpoint.RoutePattern.RawText ?? string.Empty).TrimStart('/');
            var page = endpoint.Metadata.GetRequiredMetadata<ComponentTypeMetadata>().Type;

            pages.PageOf(route).ShouldBe(page, route);
            pages.PageOf(route + "?mode=a#chart").ShouldBe(page, route);
            pages.Offered(route + "?mode=a#chart", QuantBffAllLanguagesHostFactory.AllLanguages)
                .ShouldBe(QuantText.Offered(page, QuantBffAllLanguagesHostFactory.AllLanguages), route);
            pages.Offered(route, englishOnly).ShouldBe([QuantLanguage.En], route);
        }

        pages.PageOf("/no-such-page").ShouldBeNull();
        pages.Offered("/no-such-page", QuantBffAllLanguagesHostFactory.AllLanguages).ShouldBeEmpty();
    }

    [Fact]
    public async Task Get_EsPageNotOffered_Redirects302ToEnglishWithQuery()
    {
        // A translations table in which LAB01 lacks its Spanish class: the page has no Spanish
        // under it, and a host enabling only the languages it has redirects /es (spec Q-060, R12).
        var page = allLanguages.Services.GetRequiredService<QuantPages>().PageOf(LabPath)!;
        var table = QuantText.Translations.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<Type>)[.. pair.Value.Where(type => type.BaseType != typeof(Lab01Text) || pair.Key != QuantLanguage.Es)]);
        var languages = QuantText.PageLanguages(page, table);
        languages.ShouldNotContain(QuantLanguage.Es);
        await using var host = HostOffering(languages);
        using var client = host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });

        using var response = await client.GetAsync("/es" + LabPath + "?mode=a&n=3", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        response.Headers.Location?.OriginalString.ShouldBe(LabPath + "?mode=a&n=3");
    }

    // Spec Q-060, R8: LAB01 is offered in Spanish, so its Spanish URL renders, query kept.
    [Fact]
    public async Task Get_EsDistributions_NotRedirected()
    {
        using var client = CreateAllLanguagesClient();

        using var response = await client.GetAsync("/es" + LabPath + "?dist=uniform&n=300", Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.Location.ShouldBeNull();
        html.ShouldContain("<html lang=\"es\"");
    }

    // Spec Q-060, R5 and R8: the Spanish LAB01 page renders the Spanish lab text and the
    // formulas' Spanish words.
    [Fact]
    public async Task Get_EsDistributions_RendersSpanishLabAndFormula()
    {
        var spanish = QuantText.For(QuantLanguage.Es);
        using var client = CreateAllLanguagesClient();

        using var response = await client.GetAsync("/es" + LabPath + "?dist=uniform", Cancellation);
        var html = Text(await response.Content.ReadAsStringAsync(Cancellation));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        html.ShouldContain(spanish.Lab.TheoryHeading);
        html.ShouldContain(spanish.Lab01.WhatYouSee);
        html.ShouldContain(spanish.Lab01.Theory(Kmg.Lumini.Quant.LabEngine.Labs.Lab01Distribution.Uniform));
        html.ShouldContain(spanish.Catalogue.Lab01Title);
        html.ShouldContain($"<mtext>{spanish.Formula.For}</mtext>");
        html.ShouldContain($"<mtext>{spanish.Formula.Otherwise}</mtext>");
        html.ShouldNotContain($"<mtext>{En.Formula.Otherwise}</mtext>");
        html.ShouldNotContain(En.Lab01.WhatYouSee);
    }

    [Fact]
    public async Task Get_Root_AcceptLanguageEs_RendersEnglish()
    {
        using var client = CreateAllLanguagesClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.AcceptLanguage.ParseAdd("es-ES,es;q=0.9");

        using var response = await client.SendAsync(request, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.Location.ShouldBeNull();
        html.ShouldContain("<html lang=\"en\"");
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
    }

    [Theory]
    [InlineData("/fr/labs")]
    [InlineData("/ES/labs")]
    public async Task Get_UnsupportedPrefix_Returns404(string path)
    {
        using var client = CreateAllLanguagesClient();

        using var response = await client.GetAsync(path, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        html.ShouldContain("Page not found");
    }

    [Fact]
    public async Task Get_PrefixedStaticAsset_IsServed()
    {
        using var client = CreateAllLanguagesClient();

        using var response = await client.GetAsync("/uk/js/theme.js", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("text/javascript");
    }

    // "js" is no language code: /js/... is a static asset path, served as is, and the same file
    // a prefix in front of it reaches.
    [Fact]
    public async Task Get_UkStaticAssetPage_JsPathIsNotALanguage()
    {
        using var client = CreateAllLanguagesClient();

        using var plain = await client.GetAsync("/js/theme.js", Cancellation);
        using var prefixed = await client.GetAsync("/uk/js/theme.js", Cancellation);

        plain.StatusCode.ShouldBe(HttpStatusCode.OK);
        plain.Content.Headers.ContentType?.MediaType.ShouldBe("text/javascript");
        (await prefixed.Content.ReadAsStringAsync(Cancellation))
            .ShouldBe(await plain.Content.ReadAsStringAsync(Cancellation));
    }

    // TestServer's connections have local port 0, so a management port of 0 makes every
    // in-process request one on the management port, where /health answers.
    [Fact]
    public async Task Get_EsHealth_IsNeverRedirected()
    {
        await using var withManagementPort = allLanguages.WithWebHostBuilder(builder =>
            builder.UseSetting(ManagementPort.ConfigurationKey, "0"));
        using var client = withManagementPort.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false,
        });

        using var response = await client.GetAsync("/es/health", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.Location.ShouldBeNull();
    }
}
