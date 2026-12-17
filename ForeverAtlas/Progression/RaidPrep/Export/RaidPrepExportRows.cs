using ForeverAtlas.Addon.Export;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Progression.RaidPrep.Readiness;
using ForeverAtlas.Progression.Raids;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Today.Export.Recommendations;

namespace ForeverAtlas.Progression.RaidPrep.Export;

internal sealed record RaidPrepDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, ExportedAssignment[] Items);
internal sealed record ExportedAssignment(string TemplateName, string Source, ExportedRaid? Raid, ExportedRequirement[] Items, ExportedManualCheck[] ManualChecks);
internal sealed record ExportedRaid(string Name, long PlannedAt, bool Cancelled);
internal sealed record ExportedRequirement(int ItemId, string Name, long RequiredQuantity, long? ObservedQuantity, ExportedHolding[] Holdings);
internal sealed record ExportedHolding(string Location, long? Quantity, string Knowledge, string? Completeness, long? ObservedAt, string? Source);
internal sealed record ExportedManualCheck(string Text, bool IsChecked);

internal static class RaidPrepExportRows
{
    internal static ExportedAssignment[] Create(RaidPrepAssignment[] assignments, IReadOnlyDictionary<RaidPlanId, RaidPlan> raids,
        CharacterDetail character, DateTimeOffset now)
    {
        var snapshot = character with { Bags = WithSupportedTime(character.Bags, now), Bank = WithSupportedTime(character.Bank, now), Mail = WithSupportedTime(character.Mail, now) };
        var stock = RaidPrepStock.For(snapshot, null, now);
        var sections = new Dictionary<string, InventorySection?>
        {
            [InventoryLocation.Bags] = snapshot.Bags, [InventoryLocation.Bank] = snapshot.Bank, [InventoryLocation.Mail] = snapshot.Mail
        };
        return [.. assignments.Select(assignment => new ExportedAssignment(
            Label(assignment.TemplateName, 80, "Raid prep"),
            "raid-prep-assignment",
            assignment.RaidPlanId is { } id && raids.TryGetValue(id, out var raid) ? ExportRaid(raid) : null,
            [.. assignment.Items.Select(stock.Evaluate).Select(item => ExportItem(item, sections))],
            [.. assignment.ManualItems.Select((text, index) => new ExportedManualCheck(
                Label(text, 160, "Manual check"), assignment.CheckedItems.Contains(index)))]))];
    }

    static InventorySection? WithSupportedTime(InventorySection? section, DateTimeOffset now) =>
        section?.ObservedAt is { } at && (at.ToUnixTimeSeconds() <= 0 || at > now) ? null : section;

    static ExportedRaid ExportRaid(RaidPlan raid) =>
        new(Label(raid.ContentName?.Value, 180, "Raid plan"), raid.PlannedAt.ToUnixTimeSeconds(), raid.Cancelled);

    static ExportedRequirement ExportItem(RaidPrepItemReadiness item, IReadOnlyDictionary<string, InventorySection?> sections) => new(
        item.ItemId, Label(item.ItemName, 120, $"Item #{item.ItemId}"), item.RequiredQuantity, item.ObservedQuantity,
        [.. item.Holdings.Select(holding => ExportHolding(holding, sections[holding.Location]?.Source))]);

    static ExportedHolding ExportHolding(RaidPrepHolding holding, string? source) => new(holding.Location, holding.Quantity,
        holding.Knowledge, holding.Completeness?.ToString().ToLowerInvariant(), holding.ObservedAt?.ToUnixTimeSeconds(),
        source is not null && Plain(source, 120) is { Length: > 0 } cleaned ? cleaned : null);

    static string Label(string? text, int maximum, string fallback) => text is not null && Plain(text, maximum) is { Length: > 0 } cleaned ? cleaned : fallback;

    static string Plain(string text, int maximum)
    {
        var clean = AddonExportScope.Clean(text.Replace('\u2028', ' ').Replace('\u2029', ' '));
        return clean.Length <= maximum ? clean : clean[..maximum].TrimEnd();
    }
}
