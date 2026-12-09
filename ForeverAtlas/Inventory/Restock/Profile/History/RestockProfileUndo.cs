using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Restock.Undoing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.Restock.Profile.History;

static class RestockProfileUndo
{
    internal const string CannotBeUndone = "That change cannot be undone.";
    internal const string CharacterGone = "The character of this restock profile is no longer in this workspace.";

    /// <summary>
    /// Decides the undo of a profile save against the profile the history holds: the earlier targets come back with
    /// their own save time, or the profile is removed when the character had none.
    /// </summary>
    /// <param name="workspaceId">The workspace of the command.</param>
    /// <param name="workspace">What the workspace holds.</param>
    /// <param name="before">The profile before the save.</param>
    /// <param name="current">The profile as the history's entries left it.</param>
    /// <param name="character">A character as the command leaves it.</param>
    /// <returns>The compensating event, or the reason the undo is refused.</returns>
    internal static async Task<(RestockProfileSaveUndone? Compensation, string? Problem)> Decide(
        WorkspaceId workspaceId, WorkspaceContents workspace, SavedRestockProfile? before, SavedRestockProfile? current,
        Func<Guid, Task<CharacterDetail?>> character)
    {
        if (current is null) return (null, CannotBeUndone);

        var owner = current.CharacterId;
        if (!workspace.CharacterIds.Contains(owner.Value) || await character(owner.Value) is null) return (null, CharacterGone);

        return (new RestockProfileSaveUndone(workspaceId, owner, before?.Items ?? [], before?.SavedAt), null);
    }
}

// Protocol-only protected read of the undo plan, like those in UndoDependencies: the history of one profile's stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoRestockProfileHistory(RestockProfileId ChangeSource)
{
    public UndoSnapshot<RestockProfileHistory> Handle([LookUpBy(nameof(ChangeSource))] RestockProfileHistory? history) => UndoReadProtection.Snapshot(history);
}
