using ForeverAtlas.Inventory.Restock.Substitutions;
using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Templates;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Progression.CombatLogs;
using ForeverAtlas.Progression.CombatLogs.Listing;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.Restock.Shortfall;

/// <summary>One location of one character as last observed. A null observation time means it was never observed.</summary>
public record RestockSection(string Location, string Knowledge, SectionCompleteness? Completeness, DateTimeOffset? ObservedAt);

/// <summary>
/// One target against the last observation. A quantity is null when its location is unknown, or partial without the item.
/// <see cref="Shortfall" /> is null unless bags and bank were both observed completely; it is never guessed from one of them.
/// </summary>
public record RestockLine(
    int ItemId,
    string ItemName,
    string? Note,
    int TargetQuantity,
    long? BagQuantity,
    long? BankQuantity,
    long? ObservedQuantity,
    long? Shortfall,
    string State)
{
    public RestockConsumption? Consumption { get; init; }

    public CombatLogMeasuredUse? MeasuredUse { get; init; }

    public bool IsAuthored => TargetEvidence is not { IsTemplate: true };

    internal RestockTargetEvidence? TargetEvidence { get; init; }
}

/// <summary>Observed weekly depletion range; the rates and durations are absent below the minimum sample count.</summary>
public record RestockConsumption(int SampleCount, int ExcludedCount, double? MinimumPerWeek = null, double? MaximumPerWeek = null,
    RestockDays? TargetDays = null, RestockDays? ObservedDays = null)
{
    internal DateTimeOffset? OldestSampleAt { get; init; }

    internal DateTimeOffset? NewestSampleAt { get; init; }
}

public record RestockDays(double Minimum, double Maximum);

/// <summary>
/// A character's profile compared with its bags and bank. The next raid is the earliest upcoming raid plan that lists the character.
/// </summary>
public record RestockCharacter(
    CharacterId CharacterId,
    string CharacterName,
    bool IsDemo,
    RestockSection Bags,
    RestockSection Bank,
    bool IsStale,
    DateTimeOffset SavedAt,
    RestockLine[] Lines,
    int ShortCount,
    int UnknownCount,
    DateTimeOffset? NextRaidAt,
    string? NextRaidName)
{
    internal Guid? NextRaidId { get; init; }

    internal DateTimeOffset? NextRaidScheduledAt { get; init; }

    public ConsumableNeed[]? Substitutions { get; init; }

    public RestockBagRoom? BagRoom { get; init; }
}

public record RestockBagRoom(int? GeneralFree, int? SpecialtyFree, DateTimeOffset ObservedAt)
{
    internal static RestockBagRoom? From(DatedStorageCapacity? capacity, DateTimeOffset now)
    {
        if (capacity is not { ObservedAt: { } at } || at > now) return null;
        var rows = capacity.Slots.Containers;
        var specialty = rows.Where(row => row.Id >= 0 && BagFamilies.Family(row) > 0).ToArray();
        return new(GeneralFree: BagFamilies.GeneralBagSlots(rows).Free,
            SpecialtyFree: specialty.Length > 0 && specialty.All(row => row.FreeSlots.HasValue) ? specialty.Sum(row => row.FreeSlots) : null,
            ObservedAt: at);
    }
}

/// <summary>Shortfalls and consumption estimates are recalculated from observations on read.</summary>
[ReadModel]
public record RestockOverview(WorkspaceId WorkspaceId, RestockCharacter[] Characters)
{
    public static ISubject<IEnumerable<RestockOverview>> RestockInWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        Observable.CombineLatest(
            models.Observe<RestockProfile>(profile => profile.WorkspaceId == workspaceId),
            LinkedObservations.Observe(workspaceId, models),
            RestockTemplateBook.Observe(workspaceId, models),
            models.Observe<RaidPlan>(plan => plan.WorkspaceId == workspaceId),
            RestockConsumptionEvidence.Observe(workspaceId, models),
            models.Observe<CombatLogFile>(file => file.WorkspaceId == workspaceId).OrUnavailable(),
            ConsumableGroupBook.Observe(workspaceId, models),
            // Knowledge turns stale, samples age out and raids pass with time, without any new event.
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (profiles, characters, templates, raids, consumption, logs, groups, _) =>
                RestockShortfalls.Compare(EffectiveRestock.Apply(templates, characters, profiles),
                    characters, raids, clock.GetUtcNow(), consumption, CombatLogMeasuredUses.Latest(logs ?? []), new GroupTargets(groups)))
            .CombineLatest(models.Observe<CharacterStorageCapacity>(row => row.WorkspaceId == workspaceId).OrUnavailable(),
                (characters, capacity) => (IEnumerable<RestockOverview>)[new(workspaceId, WithRoom(characters, capacity ?? [], clock.GetUtcNow()))])
            .AsLiveQuery();

    static RestockCharacter[] WithRoom(IEnumerable<RestockCharacter> characters, IEnumerable<CharacterStorageCapacity> capacity, DateTimeOffset now)
    {
        var byCharacter = capacity.DistinctBy(row => row.Id).ToDictionary(row => row.Id);
        return [.. characters.Select(character => character with
        {
            BagRoom = RestockBagRoom.From(byCharacter.GetValueOrDefault(character.CharacterId)?.Bags, now)
        })];
    }
}

public static class RestockState
{
    public const string Met = "met";
    public const string Short = "short";
    public const string Unknown = "unknown";
}

internal static class RestockShortfalls
{
    internal static RestockCharacter[] Compare(
        IEnumerable<RestockProfile> profiles, IEnumerable<CharacterDetail> characters, IEnumerable<RaidPlan> raids, DateTimeOffset now,
        RestockConsumptionEvidence consumption, IReadOnlyDictionary<(CharacterId, int), CombatLogMeasuredUse>? measured = null, GroupTargets? groups = null)
    {
        var byId = characters.Where(character => character.RetiredAt is null).ToDictionary(character => character.Id);
        var upcoming = raids.Where(plan => !plan.Cancelled && plan.PlannedAt >= now).OrderBy(plan => plan.PlannedAt).ToArray();
        return [.. profiles.Where(profile => profile.Items.Length > 0 && byId.ContainsKey(profile.CharacterId))
            .Select(profile =>
            {
                var character = byId[profile.CharacterId];
                var shortfall = Compare(profile, character, now, upcoming.FirstOrDefault(plan => plan.Characters.Contains(character.Id)));
                var rates = consumption.For(character, now);
                if (groups is not null)
                {
                    var needs = GroupedRestock.Needs(profile, character, groups, now);
                    var individual = shortfall.Lines.Where(line => !groups.Includes(line.ItemId)).ToArray();
                    shortfall = shortfall with
                    {
                        Substitutions = needs,
                        ShortCount = individual.Count(line => line.State == RestockState.Short) + needs.Count(need => need.Shortfall > 0),
                        UnknownCount = individual.Count(line => line.State == RestockState.Unknown) + needs.Count(need => need.Shortfall is null)
                    };
                }
                return shortfall with
                {
                    Lines = [.. shortfall.Lines.Select(line => line with
                    {
                        Consumption = rates.Estimate(line),
                        MeasuredUse = measured?.GetValueOrDefault((character.Id, line.ItemId))
                    })]
                };
            })
            .OrderBy(character => character.CharacterName, StringComparer.Ordinal)];
    }

    internal static RestockCharacter Compare(RestockProfile profile, CharacterDetail character, DateTimeOffset now, RaidPlan? nextRaid = null)
    {
        var bags = Counted.From(InventoryLocation.Bags, character.Bags, now);
        var bank = Counted.From(InventoryLocation.Bank, character.Bank, now);
        var lines = profile.Items.Select(target => Line(target, bags, bank) with { TargetEvidence = profile.EvidenceFor(target.ItemId) }).ToArray();
        return new(character.Id, character.Name.Value, character.IsDemo, bags.Section, bank.Section,
            bags.Section.Knowledge == Knowledge.Stale || bank.Section.Knowledge == Knowledge.Stale,
            profile.SavedAt, lines,
            lines.Count(line => line.State == RestockState.Short), lines.Count(line => line.State == RestockState.Unknown),
            nextRaid?.PlannedAt, nextRaid?.ContentName?.Value)
        {
            NextRaidId = nextRaid?.Id.Value,
            NextRaidScheduledAt = nextRaid?.History.LastOrDefault()?.ReplacedAt ?? nextRaid?.CreatedAt
        };
    }

    static RestockLine Line(RestockTarget target, Counted bags, Counted bank)
    {
        var inBags = bags.Of(target.ItemId);
        var inBank = bank.Of(target.ItemId);
        long? observed = inBags is null && inBank is null ? null : inBags.GetValueOrDefault() + inBank.GetValueOrDefault();
        // A stale but complete observation still gives a shortfall; the screen shows its age.
        long? shortfall = bags.IsComplete && bank.IsComplete ? Math.Max(0, target.TargetQuantity - observed.GetValueOrDefault()) : null;
        // Stock already at the target meets it whatever an unobserved location holds.
        var state = observed >= target.TargetQuantity ? RestockState.Met : shortfall is null ? RestockState.Unknown : RestockState.Short;
        return new(target.ItemId, target.ItemName, target.Note, target.TargetQuantity, inBags, inBank, observed,
            state == RestockState.Met ? 0 : shortfall, state);
    }

    internal sealed record Counted(RestockSection Section, IReadOnlyDictionary<int, long> Counts)
    {
        internal bool IsComplete => Section.Knowledge != Knowledge.Unknown && Section.Completeness == SectionCompleteness.Complete;

        internal static Counted From(string location, InventorySection? section, DateTimeOffset now)
        {
            var knowledge = Knowledge.Of(section?.Completeness, section?.ObservedAt, now);
            IEnumerable<ObservedItem> items = knowledge == Knowledge.Unknown ? [] : section?.Items ?? [];
            return new(new(location, knowledge, section?.Completeness, section?.ObservedAt),
                items.Where(item => item.Quantity > 0).GroupBy(item => item.ItemId)
                    .ToDictionary(group => group.Key, group => group.Sum(item => (long)item.Quantity)));
        }

        internal long? Of(int itemId) => Counts.TryGetValue(itemId, out var count) ? count : IsComplete ? 0L : null;
    }
}
