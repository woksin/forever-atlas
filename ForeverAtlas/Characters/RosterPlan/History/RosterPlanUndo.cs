using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.RosterPlan.Plans;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Characters.RosterPlan.History;

static class RosterPlanUndo
{
    /// <summary>
    /// Decides the undo of a roster plan change: the plan before it is written back when the character can still be
    /// edited and its plan is the one the history left.
    /// </summary>
    /// <param name="workspace">The workspace of the command.</param>
    /// <param name="history">The history the change is in.</param>
    /// <param name="change">The change to undo.</param>
    /// <param name="character">The character as the command leaves it.</param>
    /// <param name="contents">What the workspace holds.</param>
    /// <param name="current">The character's plan now.</param>
    /// <returns>The compensating event, or the reason the undo is refused.</returns>
    internal static (object? Compensation, UndoProblem? Problem) Decide(
        WorkspaceId workspace, RosterPlanHistory history, RosterPlanEntry change,
        CharacterDetail? character, WorkspaceContents? contents, CharacterRosterPlan? current)
    {
        if (!RosterPlan.CanEdit(workspace, history.Id, character, contents))
            return (null, new(RosterPlan.CharacterUnavailable));
        if (current is null || current.WorkspaceId != workspace || !current.Plan.SameAs(history.Plan))
            return (null, UndoProblem.StateChanged);
        return (new RosterPlanRestored(workspace, change.Before ?? RosterPlan.Empty), null);
    }
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history and the plan of a character's stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoRosterPlanHistory(Guid CharacterSource)
{
    public UndoSnapshot<RosterPlanHistory> Handle([LookUpBy(nameof(CharacterSource))] RosterPlanHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoCurrentRosterPlan(Guid CharacterSource)
{
    public UndoSnapshot<CharacterRosterPlan> Handle([LookUpBy(nameof(CharacterSource))] CharacterRosterPlan? plan) => UndoReadProtection.Snapshot(plan);
}
