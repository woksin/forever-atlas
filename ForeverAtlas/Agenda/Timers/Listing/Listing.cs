using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Timers.Removing;
using ForeverAtlas.Agenda.Timers.Setting;
using ForeverAtlas.Workspaces;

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
    public static CharacterTimer Reduce(CharacterTimerSet set, CharacterTimer? current, EventContext context) => new(
        current?.Id ?? new TimerId(Guid.Parse(context.EventSourceId.Value)),
        set.WorkspaceId,
        set.CharacterId,
        set.Kind,
        set.Label,
        set.SharedGroup,
        set.ReadyAt,
        set.Source,
        context.Occurred);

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

    public static ISubject<IEnumerable<AgendaTimer>> TimersInWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock) =>
        rm.Observe<CharacterTimer>(timer => timer.WorkspaceId == workspaceId)
            .CombineLatest(Observable.Timer(TimeSpan.Zero, _reevaluateEvery), (timers, _) => TimerRules.ToAgenda(timers.Where(timer => !timer.IsRemoved), clock.GetUtcNow()))
            .AsLiveQuery();
}

/// <summary>
/// Decides what a recorded timer means at a given moment.
/// </summary>
public static class TimerRules
{
    // After this long without a new record, a passed ready time no longer says the timer is still unused.
    public static readonly TimeSpan StaleAfter = TimeSpan.FromDays(7);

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
