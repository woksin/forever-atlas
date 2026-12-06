using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Workspaces.Changes.Journal;

public record LevelingTargetChange(CharacterId CharacterId, LevelingTarget? Before, LevelingTarget? After);

public partial record StreamChanges
{
    public LevelingTargetBook? LevelingTargets { get; init; }

    public static StreamChanges Reduce(LevelingTargetSet set, StreamChanges? current, EventContext context) =>
        TargetChanged(Start(current, context, set.WorkspaceId), context, set.Target.CharacterId,
            LevelingTargetBook.Reduce(set, current?.LevelingTargets), RecentChangeKind.LevelingTargetSet);

    public static StreamChanges Reduce(LevelingTargetCleared cleared, StreamChanges? current, EventContext context) =>
        TargetChanged(Start(current, context, cleared.WorkspaceId), context, cleared.CharacterId,
            LevelingTargetBook.Reduce(cleared, current?.LevelingTargets), RecentChangeKind.LevelingTargetCleared);

    static StreamChanges TargetChanged(StreamChanges current, EventContext context, CharacterId id, LevelingTargetBook? book, RecentChangeKind kind) =>
        (current with { LevelingTargets = book }).Record(context, kind, $"leveling-target:{id.Value}", current.State,
            null, id, null, levelingTarget: new(id, current.LevelingTargets?.Find(id), book?.Find(id)));
}

internal static class LevelingTargetUndo
{
    internal static async Task<(object? Compensation, UndoProblem? Problem)> Decide(Guid streamId, LevelingTargetChange change, UndoReads reads)
    {
        if (streamId != reads.WorkspaceId.Value ||
            await reads.Character(change.CharacterId.Value) is not { RetiredAt: null } character || character.WorkspaceId != reads.WorkspaceId)
            return (null, UndoProblem.StateChanged);
        var book = await reads.LevelingTargets();
        if (book?.Find(change.CharacterId) != change.After ||
            (change.After is null && change.Before is not null && book?.Entries.Length >= LevelingTarget.MaximumTargets))
            return (null, UndoProblem.StateChanged);
        return (change.Before is { } before ? new LevelingTargetSet(reads.WorkspaceId, before)
            : new LevelingTargetCleared(reads.WorkspaceId, change.CharacterId), null);
    }
}
