using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Lockouts.BossAttempts;
using ForeverAtlas.Agenda.Lockouts.BossAttempts.Importing;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Progression.Instances.RaidNightCost;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.Instances.RaidNightWrap;

public record RaidNightWrapNight(RaidNightCostReading Cost, long ItemsReceived, RaidNightRange? KnownCost, RaidNightRange? CostPerItem);

public record RaidNightBossCounter(string? Instance, string Boss, string Difficulty, int? Kills, int? Wipes);

public record RaidNightBossSnapshot(CharacterId CharacterId, CharacterName CharacterName, BossAttemptAddon Addon,
    DateTimeOffset FileModifiedAt, RaidNightBossCounter[] Counters);

/// <summary>Recent raid nights and separate, cumulative counter snapshots for the characters who attended.</summary>
[ReadModel]
public record RaidNightWrap(RaidNightWrapNight[] Nights, RaidNightBossSnapshot[] BossSnapshots)
{
    public static ISubject<IEnumerable<RaidNightWrap>> RaidNightWrapInWorkspace(
        WorkspaceId workspaceId, string timeZoneId, IReadModels models, TimeProvider clock, IEnumerable<IItemPriceLookup> priceLookups)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
            return Observable.Return<IEnumerable<RaidNightWrap>>([]).AsLiveQuery();

        return models.Observe<WorkspaceContents>(row => row.Id == workspaceId && !row.IsDeleted && !row.IsDemo)
            .Select(rows => rows.SingleOrDefault())
            .Select(workspace => workspace is null
                ? Observable.Return<IEnumerable<RaidNightWrap>>([])
                : Observe(workspace, zone, models, clock, priceLookups))
            .Switch().AsLiveQuery();
    }

    static IObservable<IEnumerable<RaidNightWrap>> Observe(WorkspaceContents workspace, TimeZoneInfo zone, IReadModels models,
        TimeProvider clock, IEnumerable<IItemPriceLookup> priceLookups) =>
        RaidNightCostReading.Observe(workspace, zone, models, clock, priceLookups)
            .CombineLatest(models.Observe<BossAttemptRecord>(row => row.WorkspaceId == workspace.Id), RaidNightWrapSummary.From);
}

internal static class RaidNightWrapSummary
{
    internal static IEnumerable<RaidNightWrap> From(IEnumerable<RaidNightCostReading> costs, IEnumerable<BossAttemptRecord> bosses)
    {
        var nights = costs.Select(Night).ToArray();
        if (nights.Length == 0) return [];

        var byCharacter = bosses.ToLookup(row => row.Id);
        var snapshots = nights.Select(night => night.Cost).DistinctBy(cost => cost.CharacterId)
            .SelectMany(cost => byCharacter[cost.CharacterId].SelectMany(row => Snapshots(cost, row)));
        return [new(nights, [.. snapshots])];
    }

    static RaidNightWrapNight Night(RaidNightCostReading cost)
    {
        // The existing cost reading matches the character's own recap to the raid entry by record id and entry time.
        var itemsReceived = cost.Loot.Sum(item => item.Quantity);
        RaidNightRange[] parts = [.. new[] { cost.ConsumableValue, cost.RepairSpend, cost.GdkpPaid }.OfType<RaidNightRange>()];
        var upper = parts.Sum(part => part.HighCopper);
        var known = parts.Length > 0 && upper <= VendorFloorQuote.MaxSafeCopper
            ? new RaidNightRange(parts.Sum(part => part.LowCopper), upper) : null;
        // Bounds round outwards to whole copper. Quotes and loot value do not enter the numerator.
        var perItem = itemsReceived > 0 && known is not null
            ? new RaidNightRange(known.LowCopper / itemsReceived, (known.HighCopper + itemsReceived - 1) / itemsReceived) : null;
        return new(cost, itemsReceived, known, perItem);
    }

    static IEnumerable<RaidNightBossSnapshot> Snapshots(RaidNightCostReading cost, BossAttemptRecord record)
    {
        (string Addon, BossAttemptSnapshot? Snapshot)[] sources = [(BossAttemptLimits.Dbm, record.Dbm), (BossAttemptLimits.BigWigs, record.BigWigs)];
        foreach (var (addon, snapshot) in sources)
        {
            if (snapshot is null) continue;
            var counters = snapshot.Rows.Where(row => row.Kills.HasValue || row.Wipes.HasValue)
                .Select(row => new RaidNightBossCounter(row.Instance, row.Boss, row.Difficulty, row.Kills, row.Wipes)).ToArray();
            if (counters.Length > 0)
                yield return new(cost.CharacterId, cost.CharacterName, new(addon), snapshot.FileModifiedAt, counters);
        }
    }
}
