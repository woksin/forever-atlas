using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Progression.Leveling.History;

static class LevelingTargetUndo
{
    internal static async Task<(object? Compensation, UndoProblem? Problem)> Decide(
        Guid streamId, WorkspaceId workspace, LevelingTargetChange change,
        Func<Guid, Task<CharacterDetail?>> character, Func<Task<LevelingTargetBook?>> targets)
    {
        if (streamId != workspace.Value ||
            await character(change.CharacterId.Value) is not { RetiredAt: null } found || found.WorkspaceId != workspace)
            return (null, UndoProblem.StateChanged);
        return Decide(workspace, change, await targets());
    }

    internal static (object? Compensation, UndoProblem? Problem) Decide(WorkspaceId workspace, LevelingTargetChange change, LevelingTargetBook? book)
    {
        if (book?.Find(change.CharacterId) != change.After?.ToTarget() ||
            (change.After is null && change.Before is not null && book?.Entries.Length >= LevelingTarget.MaximumTargets))
            return (null, UndoProblem.StateChanged);
        return (change.Before is { } before ? new LevelingTargetSet(workspace, before)
            : new LevelingTargetCleared(workspace, change.CharacterId), null);
    }
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history and the target state of the workspace stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoLevelingHistory(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<LevelingTargetHistory> Handle([LookUpBy(nameof(WorkspaceSource))] LevelingTargetHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoLevelingTargets(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<LevelingTargetState> Handle([LookUpBy(nameof(WorkspaceSource))] LevelingTargetState? targets) => UndoReadProtection.Snapshot(targets);
}
