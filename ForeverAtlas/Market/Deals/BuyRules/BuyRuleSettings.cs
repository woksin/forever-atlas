using ForeverAtlas.Market.Deals.BuyRules.Removing;
using ForeverAtlas.Market.Deals.BuyRules.Setting;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Deals.BuyRules;

/// <summary>Player-authored ceilings on the existing workspace deal-preferences stream, independent of finder thresholds.</summary>
[ReadModel]
public record BuyRuleSettings(DealPreferencesId Id, BuyRule[] Rules)
{
    public static ISubject<IEnumerable<BuyRuleSettings>> BuyRulesForWorkspace(WorkspaceId workspaceId, IReadModels models)
    {
        var id = DealPreferencesId.For(workspaceId);
        return models.Observe<BuyRuleSettings>(settings => settings.Id == id);
    }

    public static BuyRuleSettings Reduce(AuctionBuyRuleSet set, BuyRuleSettings? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), BuyRule.WithRule(current?.Rules, set.Rule.Scope, set.Rule));

    public static BuyRuleSettings? Reduce(AuctionBuyRuleRemoved removed, BuyRuleSettings? current) =>
        current is null ? null : current with { Rules = BuyRule.WithRule(current.Rules, removed.Scope, null) };

    public static BuyRuleSettings? Reduce(WorkspaceItemRemoved removed, BuyRuleSettings? current) => null;
    public static BuyRuleSettings? Reduce(DealPreferencesRemovedWithWorkspace removed, BuyRuleSettings? current) => null;
}
