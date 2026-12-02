using Kmg.Lumini.Quant.Web.Localisation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

/// <summary>
/// The Quant BFF host as <see cref="QuantBffHostFactory"/> runs it, but with every supported
/// language enabled (spec Q-059, R20): a page is then offered in each language its text is
/// translated into, so the es/uk URLs render or redirect as the translations decide rather than
/// as the settings do.
/// </summary>
public sealed class QuantBffAllLanguagesHostFactory : WebApplicationFactory<Program>
{
    /// <summary>English, Spanish and Ukrainian, in that order.</summary>
    public static IOfferedLanguages AllLanguages { get; } = new Everything();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        QuantBffHostFactory.Configure(builder);
        builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton(AllLanguages)));
    }

    private sealed class Everything : IOfferedLanguages
    {
        public IReadOnlyList<QuantLanguage> Offered => QuantLanguage.Supported;
    }
}
