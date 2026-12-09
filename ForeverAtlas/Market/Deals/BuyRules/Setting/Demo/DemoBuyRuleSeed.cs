using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Market.Deals.Preferences;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Market.Deals.BuyRules.Setting.Demo;

/// <summary>The demo workspace's one auction buy rule.</summary>
public sealed class DemoBuyRuleSeed : IDemoSeed
{
    public int Position => 701;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        yield return new(DealPreferencesId.For(context.Workspace),
            new AuctionBuyRuleSet(new(new(SilkCloth, null, null), BuyRule.EarlierTypical, null, 6_000, 10, "craft")));
    }
}
