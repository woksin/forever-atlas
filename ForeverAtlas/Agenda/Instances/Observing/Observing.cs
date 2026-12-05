using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances.Tracking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.Instances.Observing;

[ReadModel]
public record CharacterInstanceEntries(
    CharacterId Id,
    WorkspaceId WorkspaceId,
    AccountAlias AccountAlias,
    IEnumerable<InstanceEntryHistory> Histories)
{
    public static CharacterInstanceEntries Reduce(InstanceEntriesObserved observed, CharacterInstanceEntries? current, EventContext context)
    {
        var histories = current?.Histories ?? [];
        var existing = histories.SingleOrDefault(history => history.Source == observed.Source);
        // Prefer the previously observed record for a repeated key. A new batch is not a new entry.
        var entries = (existing?.Entries ?? []).Concat(observed.Entries).DistinctBy(entry => entry.RecordId)
            .OrderByDescending(entry => entry.EntryInstant()).ThenBy(entry => entry.RecordId, StringComparer.Ordinal)
            .Take(ExportedInstanceEntries.MaximumEntries).ToArray();
        var observedAt = Nullable.Compare(observed.ObservedAt, existing?.ObservedAt) > 0 ? observed.ObservedAt : existing?.ObservedAt;
        var id = new CharacterId(Guid.Parse(context.EventSourceId.Value));
        return new(id, observed.WorkspaceId, observed.AccountAlias,
            [.. histories.Where(history => history.Source != observed.Source), new(observed.Source, observedAt, entries)]);
    }

    public static CharacterInstanceEntries? Reduce(WorkspaceItemRemoved removed, CharacterInstanceEntries? current) => null;
}

public record InstanceEntryHistory(SourceName Source, DateTimeOffset? ObservedAt, IEnumerable<ObservedInstanceEntry> Entries);

/// <summary>One rolling count per imported account and source. Sources with possibly overlapping entries are shown separately.</summary>
[ReadModel]
public record AccountInstanceHourlyCap(
    AccountAlias AccountAlias,
    SourceName Source,
    int CapPerHour,
    int EntriesInLastHour,
    DateTimeOffset? NextSlotAt,
    DateTimeOffset? ObservedAt)
{
    static readonly TimeSpan _reevaluateEvery = TimeSpan.FromMinutes(1);

    public static ISubject<IEnumerable<AccountInstanceHourlyCap>> AccountCapsInWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock) =>
        Observable.CombineLatest(
            rm.Observe<CharacterInstanceEntries>(entries => entries.WorkspaceId == workspaceId),
            rm.Observe<InstanceEntryLog>(log => log.WorkspaceId == workspaceId),
            Observable.Timer(TimeSpan.Zero, _reevaluateEvery),
            (characters, settings, _) => AccountInstanceCapRules.Evaluate(
                characters, settings.FirstOrDefault()?.CapPerHour ?? InstanceCapRules.DefaultEntriesPerHour, clock.GetUtcNow()))
            .AsLiveQuery();
}

static class AccountInstanceCapRules
{
    public static IEnumerable<AccountInstanceHourlyCap> Evaluate(IEnumerable<CharacterInstanceEntries> characters, int cap, DateTimeOffset now) =>
        characters.SelectMany(character => character.Histories.Select(history => (character.AccountAlias, History: history)))
            .GroupBy(row => (row.AccountAlias, row.History.Source))
            .Select(account => EvaluateAccount(account.Key, account.Select(row => row.History), cap, now))
            .OrderBy(account => account.AccountAlias.Value, StringComparer.Ordinal).ThenBy(account => account.Source.Value, StringComparer.Ordinal)
            .ToArray();

    static AccountInstanceHourlyCap EvaluateAccount((AccountAlias Alias, SourceName Source) account, IEnumerable<InstanceEntryHistory> histories, int cap, DateTimeOffset now)
    {
        var window = histories.SelectMany(history => history.Entries).Select(entry => entry.EntryInstant())
            .Where(instant => instant > now - InstanceCapRules.Window && instant <= now).Order().ToArray();
        return new(account.Alias, account.Source, cap, window.Length, InstanceCapRules.NextSlot(window, cap), histories.Max(history => history.ObservedAt));
    }
}
