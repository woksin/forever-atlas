using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Lockouts.Observing;
using ForeverAtlas.Agenda.Timers.Removing;
using ForeverAtlas.Agenda.Timers.Setting;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Professions.Matrix.Records;
using ForeverAtlas.Staleness;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.Timers.Listing;

/// <summary>
/// The last recorded state of one character timer. Whether it is ready depends on the clock and is decided
/// when it is read.
/// </summary>
[ReadModel]
public record CharacterTimer(
    TimerId Id,
    WorkspaceId WorkspaceId,
    CharacterId CharacterId,
    TimerKind Kind,
    string Label,
    string? SharedGroup,
    DateTimeOffset? ReadyAt,
    TimerSource Source,
    DateTimeOffset RecordedAt,
    bool IsRemoved = false)
{
    public static CharacterTimer? Reduce(WorkspaceItemRemoved removed, CharacterTimer? current) => null;
    public static CharacterTimer? Reduce(TimerRemovedWithWorkspace removed, CharacterTimer? current) => null;

    public static CharacterTimer Reduce(CharacterTimerSet set, CharacterTimer? current, EventContext context) => new(
        current?.Id ?? new TimerId(Guid.Parse(context.EventSourceId.Value)),
        set.WorkspaceId,
        set.CharacterId,
        set.Kind,
        set.Label,
        set.SharedGroup,
        set.ReadyAt,
        set.Source,
        set.RestoredRecordedAt ?? context.Occurred);

    // Kept and flagged rather than deleted, so setting the same timer again brings it back.
    public static CharacterTimer? Reduce(CharacterTimerRemoved removed, CharacterTimer? current) =>
        current is null ? null : current with { IsRemoved = true };
}

/// <summary>
/// A timer as the agenda shows it: the recorded facts plus the status at the moment of reading.
/// </summary>
[ReadModel]
public record AgendaTimer(
    TimerId Id,
    WorkspaceId WorkspaceId,
    CharacterId CharacterId,
    TimerKind Kind,
    string Label,
    string? SharedGroup,
    DateTimeOffset? ReadyAt,
    DateTimeOffset? EffectiveReadyAt,
    bool HeldBySharedGroup,
    TimerSource Source,
    DateTimeOffset RecordedAt,
    TimerStatus Status)
{
    // Statuses change as time passes without any new fact, so the list is re-evaluated on this interval.
    static readonly TimeSpan _reevaluateEvery = TimeSpan.FromMinutes(1);

    /// <summary>Recorded by hand in Professions rather than set in Agenda; there is no Agenda timer to remove.</summary>
    public bool IsProfessionRecord { get; init; }

    /// <summary>Where an observed lockout was read, such as the addon and its version; null for manual timers.</summary>
    public string? Provenance { get; init; }

    /// <summary>Difficulty name and id of an observed lockout when the client gave them.</summary>
    public string? Difficulty { get; init; }

    public int? DifficultyId { get; init; }

    /// <summary>
    /// A manual lockout whose ready time is only inferred, stale or unknown while an import has observed the same
    /// instance. The manual record is kept, never deleted; the observed row is the one to trust.
    /// </summary>
    public bool SupersededByObserved { get; init; }

    public static ISubject<IEnumerable<AgendaTimer>> TimersInWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock) =>
        Observable.CombineLatest(
                rm.Observe<CharacterTimer>(timer => timer.WorkspaceId == workspaceId),
                rm.Observe<CharacterProfessionRecords>(record => record.WorkspaceId == workspaceId),
                rm.Observe<CharacterDirectoryEntry>(character => character.WorkspaceId == workspaceId),
                CharacterObservedLockouts.ObservedLockoutsInWorkspace(workspaceId, rm),
                Observable.Timer(TimeSpan.Zero, _reevaluateEvery),
                (timers, records, characters, observed, _) => ComposeTimeline(timers, records, characters, observed, clock.GetUtcNow()))
            .AsLiveQuery();

    internal static IEnumerable<AgendaTimer> ComposeTimeline(
        IEnumerable<CharacterTimer> timers,
        IEnumerable<CharacterProfessionRecords> records,
        IEnumerable<CharacterDirectoryEntry> characters,
        IEnumerable<CharacterObservedLockouts> observedLockouts,
        DateTimeOffset now)
    {
        // Profession records can outlive removed characters. Only show records for the current workspace roster.
        var directory = characters.ToArray();
        var retired = directory.Where(character => character.RetiredAt is not null).Select(character => (character.WorkspaceId, character.Id)).ToHashSet();
        var roster = directory.Where(character => character.RetiredAt is null).Select(character => (character.WorkspaceId, character.Id)).ToHashSet();
        var professionTimers = records.Where(record => roster.Contains((record.WorkspaceId, record.Id)))
            .SelectMany(record => record.Cooldowns.Select(cooldown => FromProfessionRecord(record, cooldown, now)))
            .ToArray();
        var recordedGroups = professionTimers.Select(timer => (timer.WorkspaceId, timer.CharacterId, timer.SharedGroup)).ToHashSet();
        var agendaTimers = TimerRules.ToAgenda(timers.Where(timer => !timer.IsRemoved && !retired.Contains((timer.WorkspaceId, timer.CharacterId))), now);

        var observed = observedLockouts.Where(lockouts => roster.Contains((lockouts.WorkspaceId, lockouts.Id)))
            .SelectMany(lockouts => lockouts.Instances.Where(instance => instance.Locked || instance.Extended == true)
                .Select(instance => FromObservedLockout(lockouts, instance, now)))
            .OfType<AgendaTimer>()
            .ToArray();
        var observedLabels = observed.Select(timer => (timer.CharacterId, InstanceName: timer.Label.Trim().ToUpperInvariant())).ToHashSet();

        // A label is not a group identity. Only an explicit shared group can link a manual profession timer.
        return
        [
            .. agendaTimers.Select(timer => IsInferredManualLockout(timer) && observedLabels.Contains((timer.CharacterId, timer.Label.Trim().ToUpperInvariant()))
                ? timer with { SupersededByObserved = true }
                : timer).Where(timer => timer.Kind != TimerKind.ProfessionCooldown || timer.Source != TimerSource.Manual ||
                string.IsNullOrWhiteSpace(timer.SharedGroup) ||
                !recordedGroups.Contains((timer.WorkspaceId, timer.CharacterId, ProfessionKeys.Normalize(timer.SharedGroup)))),
            .. professionTimers,
            .. observed
        ];
    }

    static bool IsInferredManualLockout(AgendaTimer timer) =>
        timer is { Source: TimerSource.Manual, Kind: TimerKind.RaidLockout or TimerKind.DungeonLockout, Status: TimerStatus.InferredReady or TimerStatus.Stale or TimerStatus.Unknown };

    // A row without an observation time cannot be dated, so it is not shown rather than guessed.
    static AgendaTimer? FromObservedLockout(CharacterObservedLockouts lockouts, ObservedLockout instance, DateTimeOffset now) =>
        lockouts.ObservedAt is not { } observedAt ? null : new AgendaTimer(
            new TimerId(ObservationIdentifier.For("agenda-observed-lockout", lockouts.WorkspaceId, lockouts.Id.Value.ToString("N"),
                instance.Name.Trim().ToUpperInvariant(), instance.DifficultyId?.ToString() ?? string.Empty)),
            lockouts.WorkspaceId,
            lockouts.Id,
            instance.Raid switch { true => TimerKind.RaidLockout, false => TimerKind.DungeonLockout, _ => TimerKind.Other },
            instance.Name.Trim(),
            null,
            instance.ResetsAt,
            instance.ResetsAt,
            false,
            TimerSource.Observed,
            observedAt,
            TimerRules.Classify(instance.ResetsAt, observedAt, now))
        {
            Provenance = lockouts.Source.Value,
            Difficulty = string.IsNullOrWhiteSpace(instance.Difficulty) ? null : instance.Difficulty.Trim(),
            DifficultyId = instance.DifficultyId
        };

    static AgendaTimer FromProfessionRecord(CharacterProfessionRecords record, RecordedCooldown cooldown, DateTimeOffset now) => new(
        new TimerId(ObservationIdentifier.For("agenda-profession-cooldown", record.WorkspaceId, record.Id.Value.ToString("N"), cooldown.CooldownGroup)),
        record.WorkspaceId,
        record.Id,
        TimerKind.ProfessionCooldown,
        cooldown.RecipeName ?? cooldown.CooldownGroup,
        cooldown.CooldownGroup,
        cooldown.ReadyAt,
        cooldown.ReadyAt,
        false,
        cooldown.Source == RecordedCooldown.Addon ? TimerSource.Observed : TimerSource.Manual,
        cooldown.RecordedAt,
        TimerRules.Classify(cooldown.ReadyAt, cooldown.RecordedAt, now))
    {
        IsProfessionRecord = true,
        Provenance = cooldown.Source
    };
}

/// <summary>
/// Decides what a recorded timer means at a given moment.
/// </summary>
public static class TimerRules
{
    // After this long without a new record, a passed ready time no longer says the timer is still unused.
    public static readonly TimeSpan StaleAfter = StalenessLimits.RecordedTimer;

    public static TimerStatus Classify(DateTimeOffset? readyAt, DateTimeOffset recordedAt, DateTimeOffset now)
    {
        if (readyAt is not { } ready)
        {
            return TimerStatus.Unknown;
        }

        if (ready > now)
        {
            return TimerStatus.NotReady;
        }

        if (now - (ready > recordedAt ? ready : recordedAt) > StaleAfter)
        {
            return TimerStatus.Stale;
        }

        return ready <= recordedAt ? TimerStatus.Ready : TimerStatus.InferredReady;
    }

    public static IEnumerable<AgendaTimer> ToAgenda(IEnumerable<CharacterTimer> timers, DateTimeOffset now)
    {
        var all = timers.ToArray();
        return [.. all.Select(timer => ToAgenda(timer, Governing(timer, all), now))];
    }

    // Timers of one character in one shared group cool down together: the latest known ready time holds all of them.
    static CharacterTimer Governing(CharacterTimer timer, CharacterTimer[] all) => timer.SharedGroup is null
        ? timer
        : all.Where(other => other.CharacterId == timer.CharacterId && other.ReadyAt is not null &&
                string.Equals(other.SharedGroup, timer.SharedGroup, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(other => other.ReadyAt)
            .FirstOrDefault() ?? timer;

    static AgendaTimer ToAgenda(CharacterTimer timer, CharacterTimer governing, DateTimeOffset now) => new(
        timer.Id,
        timer.WorkspaceId,
        timer.CharacterId,
        timer.Kind,
        timer.Label,
        timer.SharedGroup,
        timer.ReadyAt,
        governing.ReadyAt,
        governing.Id != timer.Id,
        timer.Source,
        timer.RecordedAt,
        Classify(governing.ReadyAt, governing.RecordedAt, now));
}
