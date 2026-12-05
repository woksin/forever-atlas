using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.Lockouts.Matrix;

public record MatrixCharacter(CharacterId Id, CharacterName Name, CharacterRole[] Roles, bool IsDemo)
{
    internal DateTimeOffset? LastObservedAt { get; init; }
}

public record MatrixLockoutCell(
    CharacterId CharacterId, MatrixLockoutState State, MatrixLockoutEvidence Evidence,
    DateTimeOffset? EvidenceAt, DateTimeOffset? ResetsAt, SourceName? Source)
{
    public bool UnsavedEvidence { get; init; }
}

public record MatrixInstance(
    string Name, TimerKind Kind, int? DifficultyId, string? Difficulty, MatrixLockoutCell[] Cells)
{
    internal Guid EvidenceId { get; init; }
}

public record MatrixAccountEntries(AccountAlias AccountAlias, SourceName Source, int ObservedInLastHour, DateTimeOffset? ObservedAt)
{
    public InstanceCapEstimate? Estimate { get; init; }
}

/// <summary>The existing roster and lockout evidence, evaluated at the current time without storing derived facts.</summary>
[ReadModel]
public record WeeklyLockoutMatrix(WorkspaceId WorkspaceId, MatrixCharacter[] Characters, MatrixInstance[] Instances, MatrixAccountEntries[] AccountEntries)
{
    public static ISubject<WeeklyLockoutMatrix> WeeklyLockoutsInWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock) =>
        MatrixEvidence.Observe(workspaceId, rm, clock).AsLiveQuery();
}
