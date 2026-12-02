using Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;
using Kmg.Lumini.Quant.Web.Localisation;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kmg.Lumini.Quant.Bff.Languages;

public static class ConfigureOfferedLanguages
{
    /// <summary>
    /// Registers the languages Quant offers (spec Q-058, R6): the reading half of the shared cache
    /// only - no <c>ICacheService</c>, so nothing here can write - the <see cref="QuantBffOptions"/>
    /// naming the application, and <see cref="OfferedLanguagesSnapshot"/> as both
    /// <see cref="IOfferedLanguages"/> and the hosted service that keeps it current.
    /// </summary>
    /// <remarks>A missing <c>ConnectionStrings:cache</c> or an empty application id fails the start.</remarks>
    public static WebApplicationBuilder AddOfferedLanguages(this WebApplicationBuilder builder)
    {
        builder.AddRedisCacheReader("cache");
        builder.Services.TryAddSingleton(TimeProvider.System);

        builder.Services.AddOptions<QuantBffOptions>()
            .Bind(builder.Configuration.GetSection(QuantBffOptions.Section))
            .Validate(options => options.ApplicationId != Guid.Empty, $"{QuantBffOptions.Section}:ApplicationId must name the Quant application.")
            .ValidateOnStart();

        // One instance: the list a request reads is the one the hosted service keeps current.
        builder.Services.AddSingleton<OfferedLanguagesSnapshot>();
        builder.Services.AddSingleton<IOfferedLanguages>(services => services.GetRequiredService<OfferedLanguagesSnapshot>());
        builder.Services.AddHostedService(services => services.GetRequiredService<OfferedLanguagesSnapshot>());

        return builder;
    }
}
