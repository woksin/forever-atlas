// Frozen legacy oracle (D5, D25): no new members.
using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;

namespace ForeverAtlas.Workspaces.Changes.Journal;

// Frozen legacy reader: no new members (Unit 6). Leveling's own history (Progression/Leveling/History) now serves these rows
// and their undo; this reducer stays as stored so its definition, its entries and the cap of the other workspace-stream kinds are unchanged.
internal partial record StreamChanges
{
    public LevelingTargetBook? LevelingTargets { get; init; }

    internal static StreamChanges Reduce(LevelingTargetSet set, StreamChanges? current, EventContext context) =>
        TargetChanged(Start(current, context, set.WorkspaceId), context, set.Target.CharacterId,
            LevelingTargetBook.Reduce(set, current?.LevelingTargets), RecentChangeKind.LevelingTargetSet);

    internal static StreamChanges Reduce(LevelingTargetCleared cleared, StreamChanges? current, EventContext context) =>
        TargetChanged(Start(current, context, cleared.WorkspaceId), context, cleared.CharacterId,
            LevelingTargetBook.Reduce(cleared, current?.LevelingTargets), RecentChangeKind.LevelingTargetCleared);

    static StreamChanges TargetChanged(StreamChanges current, EventContext context, CharacterId id, LevelingTargetBook? book, RecentChangeKind kind) =>
        (current with { LevelingTargets = book }).Record(context, kind, $"leveling-target:{id.Value}", current.State,
            null, id, null, levelingTarget: new(id, Stored(current.LevelingTargets, id), Stored(book, id)));

    static StoredLevelingTarget? Stored(LevelingTargetBook? source, CharacterId id) =>
        source?.Find(id) is { } target ? StoredLevelingTarget.From(target) : null;
}
