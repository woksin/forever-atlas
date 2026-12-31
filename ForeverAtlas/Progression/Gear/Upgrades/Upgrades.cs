using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Localization;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Gear.Acquisition;
using ForeverAtlas.Progression.Gear.Plan;
using ForeverAtlas.Progression.Gear.WeightSets;

namespace ForeverAtlas.Progression.Gear.Upgrades;

/// <summary>
/// Per-slot comparison of what a character wears against catalog candidates under the weights of the active target build.
/// Scores are sums of weight times stat and nothing else; what is not modeled is listed with the result.
/// </summary>
[ReadModel]
public record UpgradeCandidates(
    CharacterId CharacterId,
    CharacterName Name,
    bool IsDemo,
    int? Level,
    string? Class,
    SectionCompleteness EquipmentCompleteness,
    DateTimeOffset? EquipmentObservedAt,
    ActiveWeights? Weights,
    long? ObservedCopper,
    IEnumerable<SlotComparison> Slots,
    IEnumerable<EvidenceNote> Blocking,
    IEnumerable<EvidenceNote> NotModeled,
    CatalogVersion Catalog,
    EvidenceNote CatalogNote)
{
    public static async Task<UpgradeCandidates?> UpgradesForCharacter(CharacterId characterId, IReadModels rm)
    {
        var facts = await CharacterFacts.Load(characterId, rm);
        if (facts is null)
        {
            return null;
        }

        var build = facts.GearPlan?.Builds.FirstOrDefault(candidate => candidate.Active && !candidate.Retired);
        var custom = build is not null && Guid.TryParse(build.WeightSetKey, out var id) ? await rm.GetInstanceById<StatWeightSet>(id) : null;
        return GearComparison.Build(facts, await WorkspaceCharacters.AltsOf(facts.Character, rm), GearComparison.WeightsFor(build, custom));
    }
}

/// <summary>
/// The weights a comparison was computed with, and where they come from. <see cref="PinnedVersion"/> is the version the build
/// was selected with; a different <see cref="Version"/> means the weight set was edited since.
/// </summary>
public record ActiveWeights(
    string Key,
    string Name,
    int Version,
    int PinnedVersion,
    string SourceLabel,
    bool IsFixture,
    GearRole Role,
    string Stage,
    ContentKey? ContentGoal,
    GameBuild GameBuild,
    IEnumerable<StatValue> Weights);

public record SlotComparison(
    int Slot,
    string SlotName,
    EquippedSummary? Equipped,
    decimal? CurrentScore,
    ItemKey? GoalItem,
    string? GoalPathKey,
    IEnumerable<UpgradeCandidate> Candidates);

public record EquippedSummary(int ItemId, string Name, bool InCatalog, IEnumerable<StatValue> Stats);

public record UpgradeCandidate(
    ItemKey Item,
    string Name,
    IEnumerable<StatValue> Stats,
    IEnumerable<StatValue> StatDeltas,
    decimal? Score,
    decimal? Delta,
    decimal? Significance,
    UpgradeBucket Bucket,
    bool Recommended,
    IEnumerable<EvidenceNote> NotRecommendedReasons,
    bool IsGoal,
    bool HeldByCharacter,
    BindRule Bind,
    bool SourceUnknown,
    IEnumerable<AcquisitionPath> Paths,
    IEnumerable<AltOwnership> OwnedByAlts,
    IEnumerable<EvidenceNote> MissingEvidence,
    CatalogProvenance Provenance);

public static class GearComparison
{
    /// <summary>
    /// A delta below this fraction of the slot's current score is a minor upgrade.
    /// </summary>
    public const decimal MeaningfulFrom = 0.05m;

    public const decimal MajorFrom = 0.15m;

    public static ActiveWeights? WeightsFor(TargetBuild? build, StatWeightSet? custom)
    {
        if (build is null)
        {
            return null;
        }

        if (FixtureCatalog.WeightSet(build.WeightSetKey) is { } fixture)
        {
            return new(fixture.Key, fixture.Name, fixture.Version, build.WeightSetVersion, fixture.SourceLabel, true, build.Role, build.Stage,
                build.ContentGoal, build.GameBuild, fixture.Weights);
        }

        return custom is null
            ? null
            : new(build.WeightSetKey, custom.Name, custom.Version, build.WeightSetVersion, custom.SourceLabel, false, build.Role, build.Stage,
                build.ContentGoal, build.GameBuild, custom.Weights);
    }

    public static decimal Score(IEnumerable<StatValue> stats, IEnumerable<StatValue> weights) =>
        stats.Sum(stat => stat.Value * (weights.FirstOrDefault(weight => weight.Stat.Value == stat.Stat.Value)?.Value ?? 0m));

    public static UpgradeBucket BucketFor(decimal? delta, decimal? significance) => (delta, significance) switch
    {
        (null, _) => UpgradeBucket.Unknown,
        ( <= 0m, _) => UpgradeBucket.NotAnUpgrade,
        (_, null) => UpgradeBucket.Major,
        (_, < MeaningfulFrom) => UpgradeBucket.Minor,
        (_, < MajorFrom) => UpgradeBucket.Meaningful,
        _ => UpgradeBucket.Major
    };

    public static UpgradeCandidates Build(CharacterFacts facts, IReadOnlyList<CharacterDetail> alts, ActiveWeights? weights)
    {
        var character = facts.Character;
        var blocking = new List<EvidenceNote>();
        if (facts.EquipmentCompleteness == SectionCompleteness.Unknown)
        {
            blocking.Add(GearNotes.EquipmentNotObserved());
        }
        else if (facts.EquipmentCompleteness == SectionCompleteness.Partial)
        {
            blocking.Add(GearNotes.EquipmentPartlyObserved());
        }

        if (weights is null)
        {
            blocking.Add(facts.GearPlan?.Builds.Any(build => build.Active && !build.Retired) == true
                ? GearNotes.WeightSetMissing()
                : GearNotes.NoTargetBuild());
        }
        else if (weights.Version != weights.PinnedVersion)
        {
            blocking.Add(GearNotes.WeightSetEdited(weights.PinnedVersion, weights.Version));
        }

        var slots = FixtureCatalog.Items
            .SelectMany(item => FixtureCatalog.SlotsFor(item.SlotType))
            .Concat(character.Equipment?.Slots.Select(equipped => equipped.Slot) ?? [])
            .Distinct()
            .Order()
            .Select(slot => SlotFor(slot, facts, alts, weights))
            .ToArray();

        return new(
            character.Id,
            character.Name,
            character.IsDemo,
            character.Level,
            character.Class,
            facts.EquipmentCompleteness,
            character.Equipment?.ObservedAt,
            weights,
            facts.ObservedCopper,
            slots,
            blocking,
            FixtureCatalog.NotModeledNotes,
            FixtureCatalog.Version,
            GearNotes.SyntheticCatalog());
    }

    static SlotComparison SlotFor(int slot, CharacterFacts facts, IReadOnlyList<CharacterDetail> alts, ActiveWeights? weights)
    {
        var equippedId = facts.EquippedIn(slot);
        var equippedItem = equippedId is { } id ? FixtureCatalog.Item(id) : null;
        var equipped = equippedId is { } worn
            ? new EquippedSummary(worn, equippedItem?.Name ?? $"Item {worn} (not in catalog)", equippedItem is not null, equippedItem?.Stats ?? [])
            : null;

        // The current score is known when the worn item is in the catalog, or when a complete observation proves the slot empty.
        decimal? current = weights is null
            ? null
            : equippedItem is not null
                ? Score(equippedItem.Stats, weights.Weights)
                : equippedId is null && facts.EquipmentCompleteness == SectionCompleteness.Complete ? 0m : null;

        var goal = facts.GearPlan?.Goals.FirstOrDefault(candidate => candidate.Open && candidate.Slot == slot);
        var candidates = FixtureCatalog.Items
            .Where(item => item.Key.Value != equippedId && FixtureCatalog.SlotsFor(item.SlotType).Contains(slot))
            .Select(item => CandidateFor(item, slot, equippedItem, equippedId, current, goal, facts, alts, weights))
            .OrderByDescending(candidate => candidate.Recommended)
            .ThenByDescending(candidate => candidate.Delta ?? decimal.MinValue)
            .ThenBy(candidate => candidate.Item.Value)
            .ToArray();

        return new(slot, FixtureCatalog.SlotName(slot), equipped, current, goal?.Item, goal?.PathKey, candidates);
    }

    static UpgradeCandidate CandidateFor(
        CatalogItem item,
        int slot,
        CatalogItem? equippedItem,
        int? equippedId,
        decimal? current,
        GearGoal? goal,
        CharacterFacts facts,
        IReadOnlyList<CharacterDetail> alts,
        ActiveWeights? weights)
    {
        decimal? score = weights is null ? null : Score(item.Stats, weights.Weights);
        var delta = score - current;
        decimal? significance = delta is { } change && current is > 0m ? Math.Round(change / current.Value, 4) : null;
        var reasons = Ineligible(item, slot, facts).ToList();
        if (weights is null)
        {
            reasons.Add(GearNotes.NotScored());
        }
        else if (delta is null)
        {
            reasons.Add(equippedId is not null && equippedItem is null
                ? GearNotes.WornItemNotInCatalog()
                : GearNotes.WornItemUnknown());
        }
        else if (delta <= 0m)
        {
            reasons.Add(GearNotes.NotAnUpgrade());
        }

        var paths = AcquisitionPlanner.PathsFor(item, facts, alts);
        return new(
            item.Key,
            item.Name,
            item.Stats,
            StatDeltas(item, equippedItem, equippedId, facts),
            score,
            delta,
            significance,
            BucketFor(delta, significance),
            reasons.Count == 0,
            reasons,
            goal?.Item.Value == item.Key.Value,
            facts.Holds(item.Key.Value),
            item.Bind,
            paths.Count == 0,
            paths,
            AcquisitionPlanner.Ownership(item.Key.Value, item.Bind, facts.Character, alts),
            AcquisitionPlanner.MissingFor(item, paths),
            item.Provenance);
    }

    /// <summary>
    /// Stat changes against the worn item. Empty when the worn item's stats are unknown.
    /// </summary>
    static StatValue[] StatDeltas(CatalogItem item, CatalogItem? equippedItem, int? equippedId, CharacterFacts facts)
    {
        if (equippedItem is null && (equippedId is not null || facts.EquipmentCompleteness != SectionCompleteness.Complete))
        {
            return [];
        }

        var before = equippedItem?.Stats ?? [];
        return [.. item.Stats.Select(stat => stat.Stat.Value).Concat(before.Select(stat => stat.Stat.Value)).Distinct()
            .Select(stat => new StatValue(stat,
                (item.Stats.FirstOrDefault(value => value.Stat.Value == stat)?.Value ?? 0m) -
                (before.FirstOrDefault(value => value.Stat.Value == stat)?.Value ?? 0m)))
            .Where(change => change.Value != 0m)];
    }

    static IEnumerable<EvidenceNote> Ineligible(CatalogItem item, int slot, CharacterFacts facts)
    {
        var character = facts.Character;
        if (item.RequiredLevel is { } required)
        {
            if (character.Level is null)
            {
                yield return GearNotes.LevelRequiredButUnobserved(required);
            }
            else if (character.Level < required)
            {
                yield return GearNotes.LevelRequired(required, character.Level.Value);
            }
        }

        if (item.Classes is { } classes)
        {
            if (character.Class is null)
            {
                yield return GearNotes.ClassRestrictedButUnobserved(classes);
            }
            else if (!classes.Contains(character.Class, StringComparer.OrdinalIgnoreCase))
            {
                yield return GearNotes.ClassRestricted(classes);
            }
        }

        if (item.UniqueEquipped && FixtureCatalog.SlotsFor(item.SlotType).Any(other => other != slot && facts.EquippedIn(other) == item.Key.Value))
        {
            yield return GearNotes.UniqueEquipped();
        }

        if (item.SlotType == GearSlotType.TwoHand && facts.EquippedIn(17) is not null)
        {
            yield return GearNotes.TwoHanded();
        }
    }
}
