using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Market;
using ForeverAtlas.Progression.Gear.UpgradeAdvisor.Comparing;
using ForeverAtlas.Progression.Gear.UpgradeScales;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Advice;

internal static class GearAdvice
{
    internal static async Task<ActivityCandidate[]> Load(WorkspaceId workspaceId, AccountSnapshot snapshot, IReadModels models, bool isDemo)
    {
        var book = await models.GetInstanceById<UpgradeScaleBook>(UpgradeScaleBookId.For(workspaceId).Value);
        if (book is null || book.WorkspaceId != workspaceId || book.Assignments.Length == 0) return [];

        var items = await models.Current<ItemInfo>(item => item.WorkspaceId == workspaceId);
        var context = new GearContext(snapshot.Characters.ToArray(), items, snapshot.Now, isDemo);
        return [.. context.Roster.SelectMany(target => GearCandidates(target, book, context))
            .OrderBy(candidate => candidate.Prerequisites.Count)
            .ThenBy(candidate => candidate.Key, StringComparer.Ordinal).Take(WorkspaceAdvice.MaxPerSource)];
    }

    static IEnumerable<ActivityCandidate> GearCandidates(CharacterDetail target, UpgradeScaleBook book, GearContext context)
    {
        if (book.ForCharacter(target.Id) is not { } scale) yield break;
        var comparison = new UpgradeEvaluator(context.Items, scale, context.Now).For(target, context.Roster);
        foreach (var slot in comparison.Slots.Where(slot => KnownBaseline(slot, context.Now)))
        {
            var upgrade = slot.Candidates.Where(candidate => KnownUpgrade(candidate, context.Now))
                .OrderBy(candidate => candidate.MayBeSoulbound).ThenByDescending(candidate => candidate.Delta)
                .ThenBy(candidate => candidate.Item.ItemId).ThenBy(candidate => candidate.OwnerId.Value)
                .ThenBy(candidate => candidate.Location, StringComparer.Ordinal).FirstOrDefault();
            if (upgrade is not null) yield return GearCandidate(target, slot, upgrade, scale, context.IsDemo);
        }
    }

    static bool KnownBaseline(UpgradeSlot slot, DateTimeOffset now) => Current(slot.EquipmentEvidence, now) &&
        (slot.ObservedEmpty || slot.Equipped is { } equipped && Current(equipped.StatsEvidence, now));

    static bool KnownUpgrade(UpgradeCandidate candidate, DateTimeOffset now) => candidate.Delta is > 0 &&
        (candidate.Location is "Bags" or "Bank") && Current(candidate.HoldingEvidence, now) && Current(candidate.Item.StatsEvidence, now);

    static bool Current(UpgradeEvidence evidence, DateTimeOffset now) => evidence.Freshness == Knowledge.Known && evidence.ObservedAt <= now;

    sealed record GearContext(CharacterDetail[] Roster, IEnumerable<ItemInfo> Items, DateTimeOffset Now, bool IsDemo);

    static ActivityCandidate GearCandidate(CharacterDetail target, UpgradeSlot slot, UpgradeCandidate upgrade, UpgradeScale scale, bool fixture)
    {
        var item = upgrade.Item.Name ?? $"Item #{upgrade.Item.ItemId}";
        var evidence = new List<EvidenceRef>
        {
            GearEvidence(slot.EquipmentEvidence, slot.ObservedEmpty ? "Observed empty slot." : "Currently equipped item.", fixture),
            GearEvidence(upgrade.HoldingEvidence, $"{upgrade.Owner.Value}: {upgrade.Location}.", fixture),
            GearEvidence(upgrade.Item.StatsEvidence, "Held item's observed base stats.", fixture),
            new("Upgrade scales", FactTypes.Manual, $"User-assigned scale: {scale.Name}.", null, false)
        };
        if (slot.Equipped is { } equipped) evidence.Add(GearEvidence(equipped.StatsEvidence, "Equipped item's observed base stats.", fixture));
        return new(
            $"gear:upgrade:{target.Id.Value:N}:{slot.Slot}", ActivityKinds.GearUpgrade, "Gear upgrades", $"Upgrade {slot.Name}: {item}", "GEAR_UPGRADE",
            FormattableString.Invariant($"{upgrade.Owner.Value} has this in {upgrade.Location}. Your assigned scale scores it +{upgrade.Delta:0.##} over this slot."),
            FormattableString.Invariant($"{scale.Id.Value:N}:{upgrade.Item.ItemId}:{upgrade.OwnerId.Value:N}:{upgrade.Delta}:{upgrade.HoldingEvidence.ObservedAt?.UtcTicks}"),
            5, AdvisorConfidence.Inferred)
        {
            CharacterId = target.Id,
            CharacterName = target.Name.Value,
            Prerequisites = upgrade.MayBeSoulbound ? [new("The item can be transferred to this character", PrerequisiteStates.Unknown, "Check binding in game before moving it.")] : [],
            ProgressPoints = 1,
            GoldUnknownReason = "A weighted gear improvement is not a gold return.",
            Risk = 0.05,
            RiskReason = "Eligibility, enchants and set effects are not fully checked.",
            ClaimKeys = [$"reagent:{upgrade.Item.ItemId}", $"item:{upgrade.Item.ItemId}:disposition"],
            Evidence = evidence,
            Assumptions = ["Weighted base stats for one slot, not a whole-loadout recommendation. Check class, proficiency and unique-equip restrictions in game.", WorkspaceAdvice.TimeAssumption],
            Link = $"/progression?tab=upgrades&character={target.Id.Value}",
            ItemId = upgrade.Item.ItemId,
            HasPlayerText = true
        };
    }

    static EvidenceRef GearEvidence(UpgradeEvidence evidence, string detail, bool fixture) =>
        new(evidence.Source, fixture ? FactTypes.Fixture : FactTypes.Observed, $"{detail} {evidence.Completeness} observation.", evidence.ObservedAt, fixture);
}
