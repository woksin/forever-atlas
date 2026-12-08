using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.Reminders.Reassigning;
using ForeverAtlas.Agenda.Reminders.Undoing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Agenda.Reminders.History;

static class ReminderUndo
{
    internal const string CannotBeUndone = "That change cannot be undone.";
    internal const string OwnerNotActive = "The earlier character is not active in this workspace.";

    /// <summary>
    /// The event that writes a reminder back as it was before a change, or the reason the undo is refused. The decision
    /// is the one the stream journal made for the same change: against the reminder as the history's entries left it.
    /// </summary>
    /// <param name="change">The kind of change to undo.</param>
    /// <param name="before">The reminder before the change.</param>
    /// <param name="current">The reminder now.</param>
    /// <param name="workspaceId">The workspace of the command.</param>
    /// <param name="workspace">What the workspace holds.</param>
    /// <param name="character">A character as the command leaves it.</param>
    /// <returns>The compensating event, or the refusal.</returns>
    internal static async Task<(object? Compensation, string? Problem)> Decide(
        RecentChangeKey change, Reminder? before, Reminder? current, WorkspaceId workspaceId, WorkspaceContents workspace,
        Func<Guid, Task<CharacterDetail?>> character)
    {
        if (change == ReminderChangeSource.CharacterChanged && before is not null && current is { CompletedAt: null })
            return await RestoreOwner(before.CharacterId, workspaceId, workspace, character);
        if (change == ReminderChangeSource.Created && current is not null) return (new ReminderCreationUndone(), null);
        if ((change == ReminderChangeSource.Snoozed || change == ReminderChangeSource.Completed || change == ReminderChangeSource.Advanced) &&
            before is { CompletedAt: null } && current is not null)
        {
            return (new ReminderChangeUndone(before.DueAt, before.SnoozedUntil), null);
        }

        return (null, CannotBeUndone);
    }

    static async Task<(object? Compensation, string? Problem)> RestoreOwner(
        CharacterId? owner, WorkspaceId workspaceId, WorkspaceContents workspace, Func<Guid, Task<CharacterDetail?>> character) =>
        owner is null || (workspace.CharacterIds.Contains(owner.Value) &&
            await character(owner.Value) is { RetiredAt: null } member && member.WorkspaceId == workspaceId)
            ? (new ReminderCharacterChanged(owner), null)
            : (null, OwnerNotActive);
}

// Protocol-only protected read of the undo plan, like those in UndoDependencies: the history of one reminder's stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoReminderHistory(ReminderId ChangeSource)
{
    public UndoSnapshot<ReminderHistory> Handle([LookUpBy(nameof(ChangeSource))] ReminderHistory? history) => UndoReadProtection.Snapshot(history);
}
