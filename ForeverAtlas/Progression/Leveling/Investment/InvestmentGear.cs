using System.Reactive.Linq;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Gear.Acquisition;
using ForeverAtlas.Progression.Gear.Plan;
using ForeverAtlas.Progression.Gear.Targets.ReadingBoard;
using ForeverAtlas.Progression.Gear.UpgradeAdvisor.Comparing;
using ForeverAtlas.Progression.Gear.Upgrades;
using ForeverAtlas.Progression.Gear.WeightSets;
using ForeverAtlas.Staleness;
using ObservedUpgrade = ForeverAtlas.Progression.Gear.UpgradeAdvisor.Comparing.UpgradeCandidate;

namespace ForeverAtlas.Progression.Leveling.Investment;

static class InvestmentGear
{
    internal static IObservable<IEnumerable<InvestmentCandidate>> Observe(CharacterDetail character, IReadModels models, TimeProvider clock) =>
        character.IsDemo ? ObserveDemo(character, models) : Observable.CombineLatest(
            UpgradeComparison.GearUpgradesForCharacter(character.WorkspaceId, character.Id, models, clock),
            GearTargetRow.GearTargetsForCharacter(character.WorkspaceId, character.Id, models, clock),
            (comparisons, targets) => Recommendations(comparisons.FirstOrDefault(), targets, character, clock.GetUtcNow()));

    static IEnumerable<InvestmentCandidate> Recommendations(UpgradeComparison? comparison, IEnumerable<GearTargetRow> targets,
        CharacterDetail character, DateTimeOffset now)
    {
        var matches = (comparison?.Slots ?? []).Where(slot => InvestmentEvidence.IsRecent(slot.EquipmentEvidence.ObservedAt, now) &&
                slot.EquipmentEvidence.Freshness == Knowledge.Known && (slot.ObservedEmpty || FreshStats(slot.Equipped, now)))
            .SelectMany(slot => slot.Candidates.Where(candidate => IsUpgrade(candidate, now)).Select(candidate => (slot.Slot, Candidate: candidate)))
            .OrderByDescending(row => row.Candidate.Delta).ThenBy(row => row.Candidate.Item.ItemId).ToArray();
        var owned = matches.Where(row => row.Candidate.OwnerId == character.Id).Select(row => row.Candidate)
            .DistinctBy(candidate => candidate.Item.ItemId).ToDictionary(candidate => candidate.Item.ItemId);
        var watched = targets.ToDictionary(row => (row.Slot, row.ItemId));
        var purchases = matches.Where(row => !owned.ContainsKey(row.Candidate.Item.ItemId) && watched.ContainsKey((row.Slot, row.Candidate.Item.ItemId)))
            .DistinctBy(row => row.Candidate.Item.ItemId)
            .Select(row => Purchase(row.Candidate, watched[(row.Slot, row.Candidate.Item.ItemId)].Ask, now));
        return owned.Values.Select(candidate => new InvestmentCandidate("gear", candidate.Item.Name, null, candidate.Item.ItemId, null,
                true, "ownedGear", candidate.HoldingEvidence.ObservedAt, candidate.Delta))
            .Concat(purchases);
    }

    static bool IsUpgrade(ObservedUpgrade candidate, DateTimeOffset now) => candidate.Delta > 0 &&
        candidate.HoldingEvidence.Freshness == Knowledge.Known && InvestmentEvidence.IsRecent(candidate.HoldingEvidence.ObservedAt, now) &&
        FreshStats(candidate.Item, now);

    static bool FreshStats(UpgradeItem? item, DateTimeOffset now) => item?.StatsEvidence is { Freshness: Knowledge.Known } evidence &&
        InvestmentEvidence.IsRecent(evidence.ObservedAt, now);

    static InvestmentCandidate Purchase(ObservedUpgrade candidate, GearTargetAsk? ask, DateTimeOffset now)
    {
        if (ask is not null && now - ask.ObservedAt > StalenessLimits.MarketFresh) ask = null;
        return new("gear", candidate.Item.Name, null, candidate.Item.ItemId, ask?.MinimumCopper,
            true, "gearAsk", ask?.ObservedAt, candidate.Delta);
    }

    static IObservable<IEnumerable<InvestmentCandidate>> ObserveDemo(CharacterDetail character, IReadModels models) =>
        Observable.CombineLatest(
            models.Observe<CharacterGearPlan>(plan => plan.Id == character.Id),
            models.Observe<StatWeightSet>(set => set.WorkspaceId == character.WorkspaceId),
            (plans, weights) => DemoRecommendations(character, plans.FirstOrDefault(), weights));

    static IEnumerable<InvestmentCandidate> DemoRecommendations(CharacterDetail character, CharacterGearPlan? plan, IEnumerable<StatWeightSet> weights)
    {
        var build = plan?.Builds.FirstOrDefault(candidate => candidate.Active && !candidate.Retired);
        var custom = Guid.TryParse(build?.WeightSetKey, out var id) ? weights.FirstOrDefault(set => set.Id.Value == id) : null;
        var comparison = GearComparison.Build(new(character, plan, null, null, null, null), [], GearComparison.WeightsFor(build, custom));
        return comparison.Slots.SelectMany(slot => slot.Candidates)
            .Where(candidate => candidate.Recommended && !candidate.HeldByCharacter)
            .OrderByDescending(candidate => candidate.Delta).ThenBy(candidate => candidate.Item.Value)
            .DistinctBy(candidate => candidate.Item)
            .Select(candidate => new InvestmentCandidate("gear", candidate.Name, null, candidate.Item.Value,
                candidate.Paths.Where(path => path.Kind == AcquisitionKind.Vendor && path.Prerequisites.All(requirement => requirement.State == PrerequisiteState.Met))
                    .Select(path => path.CostCopper).Min(), true, "fixtureGear", Benefit: candidate.Delta));
    }
}
