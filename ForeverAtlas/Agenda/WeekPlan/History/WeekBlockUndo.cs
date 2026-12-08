using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Agenda.WeekPlan.Listing;
using ForeverAtlas.Agenda.WeekPlan.Moving;
using ForeverAtlas.Agenda.WeekPlan.Removing;
using ForeverAtlas.Agenda.WeekPlan.Restoring;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Agenda.WeekPlan.History;

static class WeekBlockUndo
{
    internal const string CannotBeUndone = "That change cannot be undone.";
    internal const string OwnerGone = "The character this block was planned for is no longer in this workspace. Place the block again instead.";

    /// <summary>
    /// The event that writes a week block back as it was before a change, or the reason the undo is refused. The
    /// decision is the one the stream journal made for the same change: against the block as the history's entries left it.
    /// </summary>
    /// <param name="change">The kind of change to undo.</param>
    /// <param name="before">The block before the change.</param>
    /// <param name="current">The block now.</param>
    /// <param name="workspace">What the workspace holds.</param>
    /// <returns>The compensating event, or the refusal.</returns>
    internal static (object? Compensation, string? Problem) Decide(RecentChangeKey change, WeekBlock? before, WeekBlock? current, WorkspaceContents workspace)
    {
        if (change == WeekBlockChangeSource.Placed && current is not null) return (new WeekBlockRemoved(), null);
        if (change == WeekBlockChangeSource.Moved && before is not null && current is not null)
            return (new WeekBlockMoved(before.Day, before.StartMinute, before.Minutes), null);
        if (change == WeekBlockChangeSource.Removed && before is not null && current is null)
        {
            // As when placing: a block for a character outside the roster could not be exported and imported again.
            return before.CharacterId is { } owner && !workspace.CharacterIds.Contains(owner.Value)
                ? (null, OwnerGone)
                : (new WeekBlockRestored(before.WorkspaceId, before.CharacterId, before.Kind, before.Title, before.Day, before.StartMinute,
                    before.Minutes, before.Source, before.SourceId, before.PlacedAt), null);
        }

        return (null, CannotBeUndone);
    }
}

// Protocol-only protected read of the undo plan, like those in UndoDependencies: the history of one block's stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoWeekBlockHistory(WeekBlockId ChangeSource)
{
    public UndoSnapshot<WeekBlockHistory> Handle([LookUpBy(nameof(ChangeSource))] WeekBlockHistory? history) => UndoReadProtection.Snapshot(history);
}
