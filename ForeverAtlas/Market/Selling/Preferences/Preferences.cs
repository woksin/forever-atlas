using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Prices;
using ForeverAtlas.Market.Selling.Fees;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Selling.Keeping;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Market.Selling.PostingRules.Removing;
using ForeverAtlas.Market.Selling.PostingRules.Setting;
using ForeverAtlas.Market.Selling.Thresholds;
using ForeverAtlas.Market.Selling.Vendor;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Selling.Preferences;

public record SellPreferencesId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static SellPreferencesId For(WorkspaceId workspaceId) => new(ObservationIdentifier.For("sell-preferences", workspaceId));

    internal static Result<SellPreferencesId, ValidationResult> Active(WorkspaceId workspaceId, WorkspaceContents? workspace) =>
        workspace is { IsDeleted: false }
            ? For(workspaceId)
            : ValidationResult.Error("Choose an active workspace.", ["WorkspaceId"]);
}

public record SellThreshold(int MaxAgeHours, string MinimumConfidence, bool IncludeFixture);

public record SellFeeEvidence(string Market, int CutBasisPoints, long? DepositCopper, string Source, DateTimeOffset RecordedAt);

public record SellVendorEvidence(MarketKey Market, ItemKey ItemId, long UnitCopper, string Source, DateTimeOffset RecordedAt);

[ReadModel]
public record SellPreferences(SellPreferencesId Id, SellThreshold Threshold, int[] KeepItemIds, SellFeeEvidence[] Fees, SellVendorEvidence[] VendorPrices)
{
    public AuctionFeeAssumptions? AuctionAssumptions { get; init; }
    public PostingRule[]? PostingRules { get; init; }

    public static ISubject<IEnumerable<SellPreferences>> SellPreferencesForWorkspace(WorkspaceId workspaceId, IReadModels models)
    {
        var id = SellPreferencesId.For(workspaceId);
        return models.Observe<SellPreferences>(preferences => preferences.Id == id);
    }

    public static SellPreferences Reduce(SellKeepItemChanged changed, SellPreferences? current, EventContext context)
    {
        var preferences = current ?? Empty(new(Guid.Parse(context.EventSourceId.Value)));
        var ids = preferences.KeepItemIds.Where(id => id != changed.ItemId);
        return preferences with { KeepItemIds = [.. (changed.Keep ? ids.Append(changed.ItemId).Order() : ids)] };
    }

    public static SellPreferences Reduce(SellThresholdsSet changed, SellPreferences? current, EventContext context) =>
        (current ?? Empty(new(Guid.Parse(context.EventSourceId.Value)))) with { Threshold = changed.Threshold };

    public static SellPreferences Reduce(SellMarketFeesChanged changed, SellPreferences? current, EventContext context)
    {
        var preferences = current ?? Empty(new(Guid.Parse(context.EventSourceId.Value)));
        var other = preferences.Fees.Where(fee => fee.Market != changed.Market);
        return preferences with
        {
            Fees = [.. changed.CutBasisPoints is { } cut
                ? other.Append(new(changed.Market, cut, changed.DepositCopper, changed.Source, context.Occurred)) : other]
        };
    }

    public static SellPreferences Reduce(SellVendorPriceChanged changed, SellPreferences? current, EventContext context)
    {
        var preferences = current ?? Empty(new(Guid.Parse(context.EventSourceId.Value)));
        var other = preferences.VendorPrices.Where(price => price.Market?.Value != changed.Market || price.ItemId?.Value != changed.ItemId);
        return preferences with
        {
            VendorPrices = [.. changed.UnitCopper is { } copper
                ? other.Append(new(changed.Market, changed.ItemId, copper, changed.Source, context.Occurred)) : other]
        };
    }

    public static SellPreferences Reduce(AuctionFeeAssumptionsSet set, SellPreferences? current, EventContext context) =>
        (current ?? Empty(new(Guid.Parse(context.EventSourceId.Value)))) with { AuctionAssumptions = set.Assumptions };

    public static SellPreferences? Reduce(AuctionFeeAssumptionsCleared cleared, SellPreferences? current) =>
        current is null ? null : current with { AuctionAssumptions = null };

    public static SellPreferences Reduce(AuctionPostingRuleSet set, SellPreferences? current, EventContext context)
    {
        var preferences = current ?? Empty(new(Guid.Parse(context.EventSourceId.Value)));
        return preferences with { PostingRules = WithRule(preferences.PostingRules, set.Rule.Scope, set.Rule) };
    }

    public static SellPreferences? Reduce(AuctionPostingRuleRemoved removed, SellPreferences? current) =>
        current is null ? null : current with { PostingRules = WithRule(current.PostingRules, removed.Scope, null) };

    internal static PostingRule[] WithRule(PostingRule[]? rules, PostingRuleScope scope, PostingRule? after) =>
        [.. (rules ?? []).Where(rule => rule.Scope != scope), .. after is null ? [] : new[] { after }];

    public static SellPreferences? Reduce(WorkspaceItemRemoved removed, SellPreferences? current) => null;
    public static SellPreferences? Reduce(SellPreferencesRemovedWithWorkspace removed, SellPreferences? current) => null;

    internal static SellPreferences Empty(SellPreferencesId id) => new(id, new(4, ConfidenceClasses.Medium, false), [], [], []);

    internal static async Task<SellPreferences> Load(WorkspaceId workspaceId, IReadModels models)
    {
        var id = SellPreferencesId.For(workspaceId);
        return await models.GetInstanceById<SellPreferences>(id.Value) ?? Empty(id);
    }
}
