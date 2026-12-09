using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Pvp.Observing;

[ReadModel]
public record CharacterPvpProgress(CharacterId Id, WorkspaceId WorkspaceId, SourceName Source, ExportedPvpProgress Evidence)
{
    public static CharacterPvpProgress? Reduce(WorkspaceItemRemoved removed, CharacterPvpProgress? current) => null;
    public static CharacterPvpProgress? Reduce(CharacterRemovedWithWorkspace removed, CharacterPvpProgress? current) => null;

    // Keep the latest capture intact. Combining points with a cap or rank from another capture could imply a false distance.
    public static CharacterPvpProgress Reduce(PvpProgressObserved observed, CharacterPvpProgress? current, EventContext context) =>
        current is not null && current.Evidence.ObservedAt >= observed.Progress.ObservedAt ? current
            : new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.Source, observed.Progress);
}
