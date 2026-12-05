using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances.Observing;
using ForeverAtlas.Agenda.Instances.Tracking;
using ForeverAtlas.Agenda.Lockouts.Observing;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Settings.Evidence.Preferences;
using ForeverAtlas.Staleness;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.Lockouts.Matrix;

sealed class MatrixEvidence
{
    static readonly TimeSpan _soon = TimeSpan.FromHours(24);
    readonly TimeSpan _unsavedFreshness;
    readonly CharacterDirectoryEntry[] _active;
    readonly Dictionary<CharacterId, CharacterDirectoryEntry> _owners;
    readonly Dictionary<CharacterId, CharacterObservedLockouts> _lists;
    readonly DateTimeOffset _now;

    public MatrixEvidence(IEnumerable<CharacterDirectoryEntry> roster, IEnumerable<CharacterObservedLockouts> snapshots, DateTimeOffset now, TimeSpan? unsavedFreshness = null)
    {
        _now = now;
        _unsavedFreshness = unsavedFreshness ?? StalenessLimits.UnsavedLockout;
        _active = roster.Where(row => row.RetiredAt is null && row.ArchivedAt is null && !row.IsLinkedAlias)
            .OrderBy(row => row.Name.Value, StringComparer.OrdinalIgnoreCase).ThenBy(row => row.Id.Value).ToArray();
        _owners = _active.ToDictionary(row => row.Id);
        _lists = snapshots.Where(list => _owners.ContainsKey(list.Id) && list.Completeness != SectionCompleteness.Unknown)
            .ToDictionary(list => list.Id);
    }

    internal static IObservable<WeeklyLockoutMatrix> Observe(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock) =>
        Observable.CombineLatest(
            PinnedSections.Observe(workspaceId, rm),
            rm.Observe<CharacterObservedLockouts>(row => row.WorkspaceId == workspaceId),
            rm.Observe<CharacterTimer>(timer => timer.WorkspaceId == workspaceId && !timer.IsRemoved && timer.Source == TimerSource.Manual &&
                (timer.Kind == TimerKind.RaidLockout || timer.Kind == TimerKind.DungeonLockout)),
            ObserveEntries(workspaceId, rm),
            EvidenceAgeLimits.EvidenceAgeLimitsInWorkspace(workspaceId, rm),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (roster, snapshots, timers, entries, ageLimits, _) =>
                new MatrixEvidence(roster, snapshots, clock.GetUtcNow(), ageLimits.FirstOrDefault() is { } age ? TimeSpan.FromHours(age.Limits.UnsavedLockout) : null).Compose(workspaceId, timers, entries.Logs, entries.Settings));

    static IObservable<(IEnumerable<CharacterInstanceEntries> Logs, InstanceEntryLog? Settings)> ObserveEntries(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<CharacterInstanceEntries>(entries => entries.WorkspaceId == workspaceId)
            .CombineLatest(rm.Observe<InstanceEntryLog>(log => log.WorkspaceId == workspaceId),
                (logs, settings) => ((IEnumerable<CharacterInstanceEntries>)logs, settings.FirstOrDefault()));

    public WeeklyLockoutMatrix Compose(WorkspaceId workspaceId, IEnumerable<CharacterTimer> timers, IEnumerable<CharacterInstanceEntries> logs, InstanceEntryLog? settings = null)
    {
        var facts = _lists.Values.SelectMany(list => list.Instances.Select(row => FromImport(list, row)))
            .Concat(timers.Where(timer => _owners.ContainsKey(timer.CharacterId)).Select(FromTimer));
        var instances = facts.GroupBy(fact => fact.Key).Select(group => Instance(workspaceId, group))
            .OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase).ThenBy(row => row.Kind)
            .ThenBy(row => row.DifficultyId).ThenBy(row => row.Difficulty, StringComparer.OrdinalIgnoreCase);
        var accounts = AccountInstanceCapRules.Evaluate(logs.Where(log => _owners.ContainsKey(log.Id)), settings, _now)
            .Select(account => new MatrixAccountEntries(account.AccountAlias, account.Source, account.EntriesInLastHour, account.ObservedAt) { Estimate = account.Estimate });
        return new(workspaceId, [.. _active.Select(row => new MatrixCharacter(row.Id, row.Name, row.Roles ?? [], row.IsDemo) { LastObservedAt = row.LastObservedAt })],
            [.. instances], [.. accounts]);
    }

    MatrixInstance Instance(WorkspaceId workspaceId, IGrouping<InstanceKey, Fact> facts)
    {
        var matching = facts.GroupBy(fact => fact.Cell.CharacterId).ToDictionary(group => group.Key, group => group.MaxBy(Rank)!);
        var anchors = matching.Values.Where(fact => fact.Cell is
                { Evidence: MatrixLockoutEvidence.Observed, State: MatrixLockoutState.Saved or MatrixLockoutState.ResettingSoon })
            .GroupBy(fact => Context(_owners[fact.Cell.CharacterId], fact.Cell.Source!))
            .ToDictionary(group => group.Key, group => group.Min(fact => fact.Cell.EvidenceAt!.Value));
        var cells = _active.Select(owner => matching.TryGetValue(owner.Id, out var match) ? match.Cell : FromSnapshot(owner, facts.Key, anchors));
        var label = matching.Values.MaxBy(Rank)!;
        var (name, kind, difficultyId, difficulty) = facts.Key;
        return new(label.Name, kind, difficultyId, label.Difficulty, [.. cells.OfType<MatrixLockoutCell>()])
        {
            EvidenceId = ObservationIdentifier.For("matrix-instance", workspaceId, name, kind.ToString(),
                difficultyId?.ToString(CultureInfo.InvariantCulture) ?? "", difficulty ?? "")
        };
    }

    // Prefer usable client evidence to a manual timer. Don't let an older, unusable import mask a newer record.
    static (bool ObservedState, DateTimeOffset? At, bool Saved, DateTimeOffset? Reset) Rank(Fact fact) => (
        fact.Cell.Evidence == MatrixLockoutEvidence.Observed && fact.Cell.State != MatrixLockoutState.Unknown,
        fact.Cell.EvidenceAt,
        fact.Cell.State is MatrixLockoutState.Saved or MatrixLockoutState.ResettingSoon,
        fact.Cell.ResetsAt);

    Fact FromImport(CharacterObservedLockouts list, ObservedLockout row)
    {
        var kind = row.Raid switch { true => TimerKind.RaidLockout, false => TimerKind.DungeonLockout, _ => TimerKind.Other };
        // Partial lists can retain rows from previous imports. Their section timestamp is not this row's age.
        var at = CompleteAt(list);
        var evidence = at is null ? MatrixLockoutEvidence.UndatedImport : MatrixLockoutEvidence.Observed;
        return new(Key(row.Name, kind, row.DifficultyId, row.Difficulty), row.Name.Trim(), Clean(row.Difficulty),
            new(list.Id, ImportedState(row, at), evidence, at, row.ResetsAt, at is null ? null : list.Source)
            { UnsavedEvidence = !row.Locked && row.Extended != true });
    }

    MatrixLockoutState ImportedState(ObservedLockout row, DateTimeOffset? at)
    {
        if (row.Locked || row.Extended == true) return SavedState(at, row.ResetsAt);
        return IsFresh(at) && (row.ResetsAt is null || row.ResetsAt > _now) ? MatrixLockoutState.Unsaved : MatrixLockoutState.Unknown;
    }

    Fact FromTimer(CharacterTimer timer) => new(
        Key(timer.Label, timer.Kind, null, null), timer.Label.Trim(), null,
        new(timer.CharacterId, SavedState(timer.RecordedAt, timer.ReadyAt), MatrixLockoutEvidence.Recorded,
            timer.RecordedAt, timer.ReadyAt, null));

    MatrixLockoutState SavedState(DateTimeOffset? at, DateTimeOffset? reset) =>
        at >= _now - TimerRules.StaleAfter && at <= _now && reset > _now
            ? reset <= _now + _soon ? MatrixLockoutState.ResettingSoon : MatrixLockoutState.Saved
            : MatrixLockoutState.Unknown;

    MatrixLockoutCell? FromSnapshot(CharacterDirectoryEntry owner, InstanceKey key,
        IReadOnlyDictionary<ObservationScope, DateTimeOffset> anchors)
    {
        if (!_lists.TryGetValue(owner.Id, out var list) || CompleteAt(list) is not { } at) return null;

        // An unqualified row of the same name could be this instance. Absence needs the name to be absent outright.
        var context = Context(owner, list.Source);
        var unsaved = IsFresh(at) && context.HasRegionAndSource && anchors.TryGetValue(context, out var anchor) && at >= anchor &&
            !list.Instances.Any(row => Normalize(row.Name) == key.Name);
        return new(owner.Id, unsaved ? MatrixLockoutState.Unsaved : MatrixLockoutState.Unknown,
            MatrixLockoutEvidence.Observed, at, null, list.Source) { UnsavedEvidence = true };
    }

    bool IsFresh(DateTimeOffset? at) => at >= _now - _unsavedFreshness;

    DateTimeOffset? CompleteAt(CharacterObservedLockouts list) =>
        list.Completeness == SectionCompleteness.Complete && list.ObservedAt <= _now ? list.ObservedAt : null;

    static ObservationScope Context(CharacterDirectoryEntry owner, SourceName source) => new(owner.Region, owner.Ruleset, owner.IsDemo, source);

    static InstanceKey Key(string name, TimerKind kind, int? id, string? difficulty) =>
        new(Normalize(name), kind, id, id is null && Clean(difficulty) is { } label ? Normalize(label) : null);

    static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    static string Normalize(string value) => value.Trim().ToUpperInvariant();

    readonly record struct InstanceKey(string Name, TimerKind Kind, int? DifficultyId, string? Difficulty);
    readonly record struct ObservationScope(GameRegion Region, GameRuleset Ruleset, bool IsDemo, SourceName Source)
    {
        public bool HasRegionAndSource => Region != GameRegion.Unknown && Source != SourceName.Unknown;
    }

    sealed record Fact(InstanceKey Key, string Name, string? Difficulty, MatrixLockoutCell Cell);
}
