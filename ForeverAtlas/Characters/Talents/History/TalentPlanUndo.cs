using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Talents.Plans;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Characters.Talents.History;

static class TalentPlanUndo
{
    /// <summary>
    /// Decides the undo of a talent plan change: the build and the target before it are written back when the character
    /// is still active and both are where the change left them.
    /// </summary>
    /// <param name="workspace">The workspace of the command.</param>
    /// <param name="id">The character whose plans changed.</param>
    /// <param name="change">The change to undo.</param>
    /// <param name="character">The character as the command leaves it.</param>
    /// <param name="contents">What the workspace holds.</param>
    /// <param name="plans">The character's plans now.</param>
    /// <returns>The compensating event, or the reason the undo is refused.</returns>
    internal static (object? Compensation, UndoProblem? Problem) Decide(
        WorkspaceId workspace, CharacterId id, TalentPlanEntry change,
        CharacterDetail? character, WorkspaceContents? contents, CharacterTalentPlans? plans)
    {
        if (!TalentBuildCharacter.IsActive(workspace, id, character, contents))
            return (null, new(TalentBuildCharacter.NotAvailable));
        if (plans is null || plans.TargetBuildId != change.NextTarget || !TalentBuild.Same(plans.Find(change.BuildId), change.After))
            return (null, UndoProblem.StateChanged);
        return (new TalentPlanChangeRestored(workspace, change.BuildId, change.Before, change.PriorTarget), null);
    }
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history and the plans of a character's stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoTalentPlanHistory(Guid CharacterSource)
{
    public UndoSnapshot<TalentPlanHistory> Handle([LookUpBy(nameof(CharacterSource))] TalentPlanHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoCurrentTalentPlans(Guid CharacterSource)
{
    public UndoSnapshot<CharacterTalentPlans> Handle([LookUpBy(nameof(CharacterSource))] CharacterTalentPlans? plans) => UndoReadProtection.Snapshot(plans);
}
