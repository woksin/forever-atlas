using ForeverAtlas.Content.Fixture;
using ForeverAtlas.Content.Impact;
using ForeverAtlas.Forecasting.Fixture;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ForeverAtlas.Forecasting;

public static class ForecastingServices
{
    /// <summary>
    /// Registers the fixture price source and the fixture impact catalog unless another module registered its own first.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddContentForecastingFixtures(this IServiceCollection services)
    {
        services.TryAddSingleton<IPriceHistorySource, FixturePriceHistorySource>();
        services.TryAddSingleton<IContentImpactCatalog, FixtureContentImpactCatalog>();
        return services;
    }
}
