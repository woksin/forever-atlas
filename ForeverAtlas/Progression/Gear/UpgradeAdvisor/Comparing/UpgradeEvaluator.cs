using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Progression.Gear.UpgradeScales;

namespace ForeverAtlas.Progression.Gear.UpgradeAdvisor.Comparing;

sealed class UpgradeEvaluator(IEnumerable<ItemInfo> itemInfo, UpgradeScale? scale, DateTimeOffset now)
{
    readonly Dictionary<int, ItemInfoObservation> _items = itemInfo.ToDictionary(item => item.Observation.ItemId, item => item.Observation);
    readonly UpgradeStatWeight[] _weights = scale?.Weights ?? [];

    internal UpgradeComparison For(CharacterDetail target, CharacterDetail[] roster)
    {
        var (matches, unverified) = FindCandidates(target, roster);
        var equipment = target.Equipment is { Completeness: not SectionCompleteness.Unknown } observed ? observed : null;
        return new(scale?.Id, _weights.Length != 0, target.IsDemo, unverified,
            [.. GearSlots.Names.Select((name, index) => CompareSlot(index + 1, name, equipment, matches[index + 1]))]);
    }

    (ILookup<int, UpgradeCandidate> Matches, int Unverified) FindCandidates(CharacterDetail target, CharacterDetail[] roster)
    {
        var matches = new List<(int Slot, UpgradeCandidate Candidate)>();
        var unverified = 0;
        if (_weights.Length > 0)
        {
            foreach (var holding in roster.SelectMany(character => UpgradeHolding.Of(character, target.Id, now)))
            {
                var item = _items.GetValueOrDefault(holding.ItemId);
                switch (Eligibility(item, target.Level, out var slots))
                {
                    case SlotEligibility.Unknown:
                        unverified++;
                        break;
                    case SlotEligibility.Eligible:
                        var candidate = new UpgradeCandidate(Estimate(holding.ItemId, holding.SuffixFree), holding.OwnerId,
                            holding.Owner, holding.Location, holding.Quantity, holding.OwnerId != target.Id, holding.Evidence, null);
                        matches.AddRange(slots.Select(slot => (slot, candidate)));
                        break;
                }
            }
        }
        return (matches.ToLookup(match => match.Slot, match => match.Candidate), unverified);
    }

    UpgradeSlot CompareSlot(int slot, string name, EquipmentSection? equipment, IEnumerable<UpgradeCandidate> candidates)
    {
        var equipped = equipment?.Slots.FirstOrDefault(row => row.Slot == slot);
        var empty = equipped is null && equipment?.EmptySlots?.Contains(slot) == true;
        var current = equipped is null ? null : Estimate(equipped.ItemId, equipped.SuffixFree);
        var score = empty && _weights.Length > 0 ? 0m : current?.Score;
        var matches = candidates.Select(candidate => candidate with { Delta = candidate.Item.Score - score })
            .Where(candidate => candidate.Delta is null or > 0)
            .OrderByDescending(candidate => candidate.Delta)
            .ThenBy(candidate => candidate.Item.ItemId)
            .ThenBy(candidate => candidate.Owner.Value, StringComparer.Ordinal)
            .ThenBy(candidate => candidate.Location, StringComparer.Ordinal);
        var evidence = UpgradeEvidence.From("Equipment observation", equipment?.Completeness, equipment?.ObservedAt, now);
        return new(slot, name, current, empty, score, evidence, [.. matches]);
    }

    UpgradeItem Estimate(int id, bool? suffixFree)
    {
        var item = _items.GetValueOrDefault(id);
        var stats = suffixFree == true ? item?.Stats : null;
        var evidence = UpgradeEvidence.From("Base stats from item catalog", stats is null ? null : SectionCompleteness.Complete,
            stats is null ? null : item?.ObservedAt, now);
        var score = _weights.Length == 0 || stats is null ? (decimal?)null :
            _weights.Sum(weight => weight.Weight * (stats.FirstOrDefault(stat => stat.Token == weight.Token)?.Value ?? 0));
        return new(id, item?.Name, score, evidence);
    }

    static SlotEligibility Eligibility(ItemInfoObservation? item, int? level, out int[] slots)
    {
        slots = item?.EquipSlot is { } token ? GearSlots.For(token) : [];
        if (item?.EquipSlot is null) return SlotEligibility.Unknown;
        if (slots.Length == 0) return SlotEligibility.Ineligible;
        return (item.RequiredLevel, level) switch
        {
            (null, _) or (> 0, null) => SlotEligibility.Unknown,
            (> 0 and var required, { } observed) when required > observed => SlotEligibility.Ineligible,
            _ => SlotEligibility.Eligible
        };
    }

    enum SlotEligibility { Unknown, Ineligible, Eligible }
}
