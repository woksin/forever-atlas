using System.Globalization;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Market.Selling.Advisor;

namespace ForeverAtlas.Market.Selling.PostingRules;

/// <summary>A workspace default, a catalog class (optionally a subclass), or one item. More specific rules win.</summary>
public record PostingRuleScope(int? ItemId, int? ClassId, int? SubclassId)
{
    internal bool IsValid => ItemId is > 0
        ? ClassId is null && SubclassId is null
        : ItemId is null && ClassId is null or >= 0 && SubclassId is null or >= 0 && (ClassId is not null || SubclassId is null);

    internal string Key(string prefix = "posting") => FormattableString.Invariant($"{prefix}:{ItemId}:{ClassId}:{SubclassId}");

    internal static PostingRuleScope FromKey(string key)
    {
        var fields = key.Split(':');
        return new(Number(fields[1]), Number(fields[2]), Number(fields[3]));
    }

    internal static TRule? FindRule<TRule>(IReadOnlyDictionary<PostingRuleScope, TRule> rules, int itemId, ItemInfoObservation? item) where TRule : class
    {
        if (rules.TryGetValue(new(itemId, null, null), out var exact)) return exact;
        if (item?.ClassId is { } category)
        {
            if (item.SubclassId is { } sub && rules.TryGetValue(new(null, category, sub), out var specific)) return specific;
            if (rules.TryGetValue(new(null, category, null), out var broad)) return broad;
        }
        return rules.GetValueOrDefault(new(null, null, null));
    }

    static int? Number(string value) => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;
}

/// <summary>Gross unit prices and a net unit floor, in copper. A multiplier of 10,000 means 100%.</summary>
public record PostingRule(PostingRuleScope Scope, string UndercutKind, long Undercut, string FloorSource,
    long? FixedFloorCopper, int FloorBasisPoints, long NormalUnitCopper, long MaximumUnitCopper,
    int DurationHours, int StackSize, int PostCap, int KeepQuantity)
{
    internal const int MaximumRules = 100;
    internal const int Scale = 10_000;

    internal bool IsValid => Scope is { IsValid: true } &&
        (UndercutKind == "percent" && Undercut is >= 0 and <= Scale || UndercutKind == "copper" && Undercut is >= 0 and <= SellValuation.MaxSafeCopper) &&
        (FloorSource == "fixed" && FixedFloorCopper is >= 0 and <= SellValuation.MaxSafeCopper ||
            FloorSource is "craft" or "vendor" && FixedFloorCopper is null) &&
        FloorBasisPoints is > 0 and <= 100 * Scale && MaximumUnitCopper is > 0 and <= SellValuation.MaxSafeCopper &&
        NormalUnitCopper > 0 && NormalUnitCopper <= MaximumUnitCopper && DurationHours is >= 1 and <= 168 &&
        StackSize is >= 1 and <= 10_000 && PostCap is >= 1 and <= 1_000 && KeepQuantity >= 0;

    internal static PostingRule? For(IReadOnlyDictionary<PostingRuleScope, PostingRule> rules, int itemId, ItemInfoObservation? item) =>
        PostingRuleScope.FindRule(rules, itemId, item);
}
