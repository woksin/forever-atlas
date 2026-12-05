using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances.Observing;
using ForeverAtlas.Agenda.Lockouts.Observing;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.Lockouts.Matrix;

public record MatrixCharacter(CharacterId Id, CharacterName Name, CharacterRole[] Roles, bool IsDemo)
{
    internal DateTimeOffset? LastObservedAt { get; init; }
}

public record MatrixLockoutCell(
    CharacterId CharacterId, MatrixLockoutState State, MatrixLockoutEvidence Evidence,
    DateTimeOffset? EvidenceAt, DateTimeOffset? ResetsAt, SourceName? Source);

public record MatrixInstance(
    string Name, TimerKind Kind, int? DifficultyId, string? Difficulty, MatrixLockoutCell[] Cells)
{
    internal Guid EvidenceId { get; init; }
}

public record MatrixAccountEntries(AccountAlias AccountAlias, SourceName Source, int ObservedInLastHour, DateTimeOffset? ObservedAt);

/// <summary>The existing roster and lockout evidence, evaluated at the current time without storing derived facts.</summary>
[ReadModel]
public record WeeklyLockoutMatrix(WorkspaceId WorkspaceId, MatrixCharacter[] Characters, MatrixInstance[] Instances, MatrixAccountEntries[] AccountEntries)
{
    public static ISubject<WeeklyLockoutMatrix> WeeklyLockoutsInWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock) =>
        Observable.CombineLatest(
            PinnedSections.Observe(workspaceId, rm),
            rm.Observe<CharacterObservedLockouts>(row => row.WorkspaceId == workspaceId),
            rm.Observe<CharacterTimer>(timer => timer.WorkspaceId == workspaceId && !timer.IsRemoved && timer.Source == TimerSource.Manual &&
                (timer.Kind == TimerKind.RaidLockout || timer.Kind == TimerKind.DungeonLockout)),
            rm.Observe<CharacterInstanceEntries>(entries => entries.WorkspaceId == workspaceId),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (roster, snapshots, timers, log, _) => new MatrixEvidence(roster, snapshots, clock.GetUtcNow()).Compose(workspaceId, timers, log))
            .AsLiveQuery();
}
