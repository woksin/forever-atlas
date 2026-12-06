using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.ChangeFeed;
using ForeverAtlas.Market.Opportunities.Candidates;
using ForeverAtlas.Market.Opportunities.Demand;
using ForeverAtlas.Market.Opportunities.Features;
using ForeverAtlas.Market.Opportunities.Fixture;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Market.Opportunities.Ranking;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Providers.Auctionator;
using ForeverAtlas.Market.Providers.AuctionHouseTk;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Providers.SavedPrices;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Market.Sources.Refreshing;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace ForeverAtlas.Market.Providers;

public static class MarketServices
{
    /// <summary>
    /// Registers the market providers, their registry and the price lookup other modules consume.
    /// Nothing registered here needs a network connection unless a third-party adapter is explicitly enabled.
    /// </summary>
    public static IServiceCollection AddMarket(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AuctionHouseTkOptions>(configuration.GetSection(AuctionHouseTkOptions.Section));
        services.AddHttpClient<AuctionHouseTkProvider>()
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

        services.AddSingleton<IMarketProvider, FixtureMarketProvider>();
        services.AddTransient<IMarketProvider>(provider => provider.GetRequiredService<AuctionHouseTkProvider>());
        services.AddSingleton<IMarketProvider>(new DescriptorOnlyProvider(PlannedSources.BlizzardGameData));
        services.AddSingleton<IMarketProvider>(new DescriptorOnlyProvider(PlannedSources.AuctionHouseFyi));
        services.AddSingleton<IMarketProvider>(new DescriptorOnlyProvider(PlannedSources.AhLedger));
        services.AddSingleton<IMarketProvider, AuctionatorScanProvider>();
        services.AddSingleton<IMarketProvider, AuctioneerScanProvider>();
        services.AddSingleton<IMarketProvider, AuctionHouseDatabaseScanProvider>();
        services.AddSingleton<RefreshAllowance>();
        services.AddTransient(provider => new MarketProviderRegistry(provider.GetServices<IMarketProvider>(), provider.GetRequiredService<RefreshAllowance>()));
        services.AddHostedService<RetryMarketRefreshes>();
        services.AddSingleton<Analytics.MarketAnalyticsStore>();
        services.AddHostedService<Analytics.MarketRetentionService>();
        services.AddSingleton<AnalyticsBookHistory>();
        services.AddSingleton<IBookHistory>(provider => provider.GetRequiredService<AnalyticsBookHistory>());
        services.AddSingleton<OpportunityFixtureSource>();
        services.AddSingleton<SellingEvidenceClock>();
        services.AddOptions<FeatureParameters>().Bind(configuration.GetSection("Market:Opportunities:Features"))
            .Validate(parameters => parameters.IsValid);
        services.AddSingleton<FeatureStore>();
        services.AddTransient<DemandFeatures>();
        services.AddTransient<IMarketFeatures, MarketFeatures>();
        services.AddOpportunityCandidates();
        services.AddPersonalOpportunityRanking();
        services.AddTransient(provider => new MarketChangeReader(provider.GetRequiredService<IReadModels>(),
            provider.GetRequiredService<IBookHistory>(), provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<IOptions<FeatureParameters>>()));

        services.TryAddTransient<IItemPriceLookup, ItemPriceLookup>();
        return services;
    }
}
