using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances.Observing;
using ForeverAtlas.Agenda.Instances.Tracking;
using ForeverAtlas.Agenda.Lockouts.Observing;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Exporting;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Progression.Quests.Journal;
using ForeverAtlas.Staleness;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.DungeonParty.Planning;

public record PartyLockout(string Name, string? Difficulty, PartyLockoutState State, DateTimeOffset? ResetsAt, DateTimeOffset? ObservedAt);
public record PartyLockouts(PartyLockout[] Instances, SectionCompleteness Completeness, DateTimeOffset? ObservedAt, bool FreshComplete);
public record PartyTimer(TimerId Id, string Label, DateTimeOffset RecordedAt, DateTimeOffset? ReadyAt, TimerStatus Status, bool IsObserved);
public record PartyHourlyBudget(string Source, int Cap, int Entries, int? Remaining, DateTimeOffset? NextSlotAt, DateTimeOffset? ObservedAt);
public record PartyRepair(bool? Needed, DateTimeOffset? ObservedAt, bool FromRepairer);
public record PartyBagSpace(int? FreeSlots, bool Low, DateTimeOffset? ObservedAt);
public record PartyQuestObjective(string Text, DateTimeOffset ObservedAt);
public record PartyQuest(int Id, string? Name, PartyQuestObjective[] Objectives);
public record PartyQuests(PartyQuest[] SharedOpenQuests, DateTimeOffset? ObservedAt, SectionCompleteness Completeness);

/// <summary>Evidence for two to five selected active alts. This view neither saves a party nor predicts game eligibility.</summary>
[ReadModel]
public record DungeonPartyCharacter(
    CharacterId Id, WorkspaceId WorkspaceId, CharacterName Name, bool IsDemo, int? Level, DateTimeOffset? LevelObservedAt,
    CharacterRole[] Roles, string[] InstanceNames, PartyLockouts? Lockouts, PartyTimer[] ManualLockouts,
    PartyHourlyBudget[] HourlyBudgets, PartyRepair? Repair, PartyBagSpace? Bags, PartyTimer[] Cooldowns, PartyQuests Quests)
{
    [NotAnExport("Reads the evidence for the workspace owner's selected dungeon party.")]
    public static ISubject<IEnumerable<DungeonPartyCharacter>> DungeonPartyForCharacters(WorkspaceId workspaceId, string characterIds,
        IReadModels models, TimeProvider clock)
    {
        var ids = PartySelection.Parse(characterIds);
        if (ids.Length == 0) return Observable.Return(Enumerable.Empty<DungeonPartyCharacter>()).AsLiveQuery();

        return models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId &&
                (ids.Contains(row.Id) || (row.LinkedInto != null && ids.Contains(row.LinkedInto))))
            .Select(rows => PartySelection.Resolve(rows, ids))
            .Select(party => party.Length != ids.Length ? Observable.Return(Enumerable.Empty<DungeonPartyCharacter>())
                : ObserveEvidence(workspaceId, party, models, clock))
            .Switch().AsLiveQuery();
    }

    static IObservable<IEnumerable<DungeonPartyCharacter>> ObserveEvidence(WorkspaceId workspaceId, PartySelection[] party,
        IReadModels models, TimeProvider clock)
    {
        // QuestJournal has no workspace key. Only observe ids resolved through this workspace's roster.
        var members = party.SelectMany(character => character.Members).Select(member => member.Id).ToArray();
        var instances = models.Observe<CharacterInstanceEntries>(row => row.WorkspaceId == workspaceId)
            .CombineLatest(models.Observe<InstanceEntryLog>(row => row.WorkspaceId == workspaceId),
                (entries, logs) => new PartyEntries(entries.ToArray(), logs.FirstOrDefault()));
        return Observable.CombineLatest(
            models.Observe<QuestJournal>(row => members.Contains(row.Id)),
            models.Observe<CharacterStorageCapacity>(row => row.WorkspaceId == workspaceId && members.Contains(row.Id)),
            models.Observe<CharacterObservedLockouts>(row => row.WorkspaceId == workspaceId && members.Contains(row.Id)),
            AgendaTimer.TimersInWorkspace(workspaceId, models, clock),
            instances,
            (quests, storage, lockouts, timers, entries) => PartyEvidence.Compose(party, quests, storage, lockouts, timers, entries, clock.GetUtcNow()));
    }
}

sealed record PartySelection(CharacterDetail Character, CharacterDetail[] Aliases)
{
    internal IEnumerable<CharacterDetail> Members => Aliases.Prepend(Character);

    internal static CharacterId[] Parse(string? value)
    {
        // Five hyphenated GUIDs and four commas at most. Reject duplicates before observing data.
        if (value is null or { Length: > 184 }) return [];
        var parts = value.Split(',');
        if (parts.Length is < 2 or > 5) return [];
        var ids = parts.Select(part => Guid.TryParseExact(part, "D", out var id) ? id : Guid.Empty).ToArray();
        return ids.Contains(Guid.Empty) || ids.Distinct().Count() != ids.Length ? [] : ids.Select(id => new CharacterId(id)).ToArray();
    }

    internal static PartySelection[] Resolve(IEnumerable<CharacterDetail> rows, CharacterId[] ids)
    {
        var roster = rows.ToArray();
        var active = roster.Where(row => row is { RetiredAt: null, ArchivedAt: null, LinkedInto: null }).ToDictionary(row => row.Id);
        var aliases = roster.ToLookup(row => row.LinkedInto);
        return [.. ids.Where(active.ContainsKey).Select(id => new PartySelection(active[id],
            [.. aliases[id].Where(alias => alias.IsDemo == active[id].IsDemo).OrderBy(alias => alias.Id.Value)]))];
    }
}

sealed record PartyEntries(CharacterInstanceEntries[] Characters, InstanceEntryLog? Log);

static class PartyEvidence
{
    internal static IEnumerable<DungeonPartyCharacter> Compose(PartySelection[] party, IEnumerable<QuestJournal> quests,
        IEnumerable<CharacterStorageCapacity> storage, IEnumerable<CharacterObservedLockouts> lockouts, IEnumerable<AgendaTimer> timers,
        PartyEntries entries, DateTimeOffset now)
    {
        var questsByCharacter = quests.ToLookup(row => row.Id);
        var open = party.Select(group => PartyQuestLog.For(group, ForMembers(group, questsByCharacter), now)).ToArray();
        var sharedQuestIds = open.SelectMany(log => log.QuestIds.Select(quest => (log.Context, Quest: quest)))
            .GroupBy(key => key).Where(rows => rows.Count() >= 2).Select(rows => rows.Key).ToHashSet();
        var storageByCharacter = storage.ToLookup(row => row.Id);
        var lockoutsByCharacter = lockouts.ToLookup(row => row.Id);
        var timersByCharacter = timers.ToLookup(row => row.CharacterId);
        var entriesByCharacter = entries.Characters.ToLookup(row => row.Id);
        var caps = AccountInstanceCapRules.Evaluate(entries.Characters, entries.Log, now).ToLookup(row => row.AccountAlias);
        return party.Select((group, index) =>
        {
            var character = LinkedObservations.Combine(group.Character, group.Aliases);
            var level = group.Members.Where(row => row.Level > 0 && row.LastObservedAt <= now).MaxBy(row => row.LastObservedAt);
            var saved = Lockouts(ForMembers(group, lockoutsByCharacter), now);
            var records = timersByCharacter[character.Id].Where(timer => timer.RecordedAt <= now).ToArray();
            var names = InstanceNames(character, saved, ForMembers(group, entriesByCharacter), now);
            return new DungeonPartyCharacter(character.Id, character.WorkspaceId, character.Name, character.IsDemo,
                level?.Level, level?.LastObservedAt, character.Roles ?? [], names, saved,
                Timers(records.Where(timer => timer.Kind == TimerKind.DungeonLockout && timer.Source == TimerSource.Manual && !timer.SupersededByObserved)),
                Budgets(character.AccountAlias is { } alias ? caps[alias] : [], now), Repair(character, now), Bags(ForMembers(group, storageByCharacter), now),
                Timers(records.Where(timer => timer.Kind == TimerKind.ProfessionCooldown)),
                open[index].SharedWith(sharedQuestIds, character.QuestItemNeeds, now));
        }).ToArray();
    }

    internal static IEnumerable<T> ForMembers<T>(PartySelection group, ILookup<CharacterId, T> byId) =>
        group.Members.SelectMany(member => byId[member.Id]);

    static PartyTimer[] Timers(IEnumerable<AgendaTimer> timers) => [.. timers.OrderBy(row => row.Label, StringComparer.OrdinalIgnoreCase)
        .ThenBy(row => row.Id.Value).Select(row => new PartyTimer(row.Id, row.Label, row.RecordedAt, row.EffectiveReadyAt, row.Status, row.Source == TimerSource.Observed))];

    static PartyLockouts? Lockouts(IEnumerable<CharacterObservedLockouts> rows, DateTimeOffset now)
    {
        var latest = LinkedObservations.Latest(rows.Where(row => row.ObservedAt is null || row.ObservedAt <= now), row => row.ObservedAt);
        if (latest is null) return null;
        var dated = latest.Completeness == SectionCompleteness.Complete ? latest.ObservedAt : null;
        var fresh = dated >= now - StalenessLimits.UnsavedLockout;
        return new([.. latest.Instances.Where(row => row.Raid != true).Select(row => new PartyLockout(row.Name, row.Difficulty,
            LockoutState(row, dated, fresh, now), row.ResetsAt, dated))], latest.Completeness, latest.ObservedAt, fresh);
    }

    static PartyLockoutState LockoutState(ObservedLockout row, DateTimeOffset? dated, bool fresh, DateTimeOffset now)
    {
        // A partial snapshot may retain rows from older imports; do not assign them this section's age or assert their state.
        if (row.Raid is null) return PartyLockoutState.Unknown;
        if (!row.Locked && row.Extended != true) return fresh ? PartyLockoutState.Unsaved : PartyLockoutState.Unknown;
        if (dated is not null && row.ResetsAt <= now) return PartyLockoutState.ResetPassed;
        return row.ResetsAt > now && dated >= now - TimerRules.StaleAfter ? PartyLockoutState.Saved : PartyLockoutState.ReportedSave;
    }

    static string[] InstanceNames(CharacterDetail character, PartyLockouts? lockouts, IEnumerable<CharacterInstanceEntries> entries, DateTimeOffset now) =>
        [.. (lockouts?.Instances.Select(row => row.Name) ?? []).Concat(entries.SelectMany(row => row.Histories)
            .SelectMany(history => history.Entries).Where(entry => entry.Raid != true && entry.EntryInstant() <= now).Select(entry => entry.Name))
            .Concat(character.InstanceRecaps?.Rows.Where(row => row.EnteredAt <= now).Select(row => row.Name) ?? [])
            .OfType<string>().Select(name => name.Trim()).Where(name => name.Length is > 0 and <= 96 && !name.Any(char.IsControl))
            .Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)];

    static PartyHourlyBudget[] Budgets(IEnumerable<AccountInstanceHourlyCap> caps, DateTimeOffset now) =>
        [.. caps.Select(row =>
        {
            var inWindow = row.ObservedAt >= now - InstanceCapRules.Window;
            return new PartyHourlyBudget(row.Estimate?.LogSource ?? "imported", row.CapPerHour, row.EntriesInLastHour,
                inWindow ? Math.Max(0, row.CapPerHour - row.EntriesInLastHour) : null, inWindow ? row.NextSlotAt : null, row.ObservedAt);
        })];

    static PartyRepair? Repair(CharacterDetail character, DateTimeOffset now)
    {
        var gear = character.Equipment;
        var quote = character.RepairQuote;
        if (quote is not null && quote.ObservedAt <= now && (gear?.ObservedAt is not { } at || at > now || quote.ObservedAt >= at))
            return new(quote.Copper > 0, quote.ObservedAt, true);
        if (gear is null || gear.ObservedAt > now) return null;
        var slots = gear.Slots.ToArray();
        // A partial section may retain older slots, which do not have per-slot timestamps.
        if (gear.Completeness != SectionCompleteness.Complete) return new(null, gear.ObservedAt, false);
        var damage = slots.Any(slot => slot.DurabilityCurrent < slot.DurabilityMaximum);
        var undamaged = slots.Length > 0 && slots.All(slot => slot is { DurabilityCurrent: not null, DurabilityMaximum: > 0 });
        return new(damage ? true : undamaged ? false : null, gear.ObservedAt, false);
    }

    static PartyBagSpace? Bags(IEnumerable<CharacterStorageCapacity> storage, DateTimeOffset now)
    {
        const int lowFreeSlots = 5; // Same warning threshold as Storage's bag-pressure signal.
        var latest = LinkedObservations.Latest(storage.Select(row => row.Bags).Where(row => row?.ObservedAt is null || row.ObservedAt <= now), row => row.ObservedAt);
        if (latest is null) return null;
        var (_, free) = BagFamilies.GeneralBagSlots(latest.Slots.Containers);
        return new(free, free <= lowFreeSlots, latest.ObservedAt);
    }
}
