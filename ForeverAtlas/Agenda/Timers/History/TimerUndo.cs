using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Agenda.Timers.Setting;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Agenda.Timers.History;

static class TimerUndo
{
    /// <summary>
    /// The event that sets a timer back as it was before a reconciliation change, or the reason the undo is refused:
    /// only a hand-set timer that was not removed is put back, and only while the timer is still as the history left it
    /// and its character is active in the workspace.
    /// </summary>
    /// <param name="before">The timer before the change.</param>
    /// <param name="recorded">The timer as the history's entries left it.</param>
    /// <param name="current">The timer now.</param>
    /// <param name="workspaceId">The workspace of the command.</param>
    /// <param name="workspace">What the workspace holds.</param>
    /// <param name="character">A character as the command leaves it.</param>
    /// <returns>The compensating event, or the refusal.</returns>
    internal static async Task<(object? Compensation, UndoProblem? Problem)> Decide(
        CharacterTimer? before, CharacterTimer? recorded, CharacterTimer? current, WorkspaceId workspaceId, WorkspaceContents workspace,
        Func<Guid, Task<CharacterDetail?>> character)
    {
        if (before is not { Source: TimerSource.Manual, IsRemoved: false } || current is null || current != recorded ||
            current.WorkspaceId != workspaceId || !workspace.CharacterIds.Contains(before.CharacterId.Value) ||
            await character(before.CharacterId.Value) is not { RetiredAt: null })
        {
            return (null, UndoProblem.StateChanged);
        }

        return (new CharacterTimerSet(before.WorkspaceId, before.CharacterId, before.Kind, before.Label, before.SharedGroup,
            before.ReadyAt, before.Source, before.RecordedAt), null);
    }
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history and the state of one timer's stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoTimerHistory(TimerId ChangeSource)
{
    public UndoSnapshot<TimerHistory> Handle([LookUpBy(nameof(ChangeSource))] TimerHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoTimerState(TimerId ChangeSource)
{
    public UndoSnapshot<CharacterTimer> Handle([LookUpBy(nameof(ChangeSource))] CharacterTimer? timer) => UndoReadProtection.Snapshot(timer);
}
