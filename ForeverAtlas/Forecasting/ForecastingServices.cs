using ForeverAtlas.Content.Fixture;
using ForeverAtlas.Content.Impact;
using ForeverAtlas.Forecasting.Fixture;
using ForeverAtlas.Forecasting.Index.PriceBaskets;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ForeverAtlas.Forecasting;

public static class ForecastingServices
{
    /// <summary>
    /// Registers the price fixture for explicit selection and as the default for hosts without a price source.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddContentForecastingFixtures(this IServiceCollection services)
    {
        services.AddOptions<DefaultPriceBasketOptions>().BindConfiguration("Forecasting:DefaultBasket");
        services.TryAddSingleton<FixturePriceHistorySource>();
        services.TryAddSingleton<IPriceHistorySource>(provider => provider.GetRequiredService<FixturePriceHistorySource>());
        services.TryAddSingleton<IContentImpactCatalog, FixtureContentImpactCatalog>();
        return services;
    }
}
