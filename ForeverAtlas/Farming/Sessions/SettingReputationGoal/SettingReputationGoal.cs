using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Reputation.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.Sessions.SettingReputationGoal;

/// <summary>Assigns a finished farm session to one reputation goal, or clears its assignment.</summary>
[Command]
public record SetFarmSessionReputationGoal(WorkspaceId WorkspaceId, FarmSessionId SessionId, CharacterId CharacterId, FactionKey? Faction)
    : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => SessionId is not null ? SessionId : EventSourceId.Unspecified;

    public IEnumerable<FarmSessionReputationGoalSet> Handle(FarmSession? session) =>
        session is not null && session.ReputationGoalFaction != Faction ? [new(Faction)] : [];
}

public class SetFarmSessionReputationGoalValidator : CommandValidator<SetFarmSessionReputationGoal>
{
    public SetFarmSessionReputationGoalValidator(
        [LookUpBy(nameof(SetFarmSessionReputationGoal.WorkspaceId))] WorkspaceContents? workspace,
        [LookUpBy(nameof(SetFarmSessionReputationGoal.SessionId))] FarmSession? session,
        [LookUpBy(nameof(SetFarmSessionReputationGoal.CharacterId))] CharacterDetail? character,
        [LookUpBy(nameof(SetFarmSessionReputationGoal.CharacterId))] ReputationState? reputation)
    {
        RuleFor<WorkspaceId>(command => command.WorkspaceId)
            .Must(id => workspace is { IsDeleted: false, IsDemo: false } && workspace.Id == id)
            .WithMessage("Choose an existing non-demo workspace.");
        RuleFor(command => command.CharacterId)
            .Must((command, _) => IsActiveCharacter(command, character))
            .WithMessage("Choose an active character in this workspace.");
        RuleFor(command => command.SessionId)
            .Must((command, _) => IsEligibleSession(command, session))
            .WithMessage("Choose a finished, non-sample farm session for this character in this workspace.");
        RuleFor<FactionKey?>(command => command.Faction)
            .Must(faction => faction is null || (faction.Value > 0 && reputation?.Goals.Any(goal => goal.Faction == faction) == true))
            .WithMessage("Choose an open reputation goal for this character.");
    }

    static bool IsActiveCharacter(SetFarmSessionReputationGoal command, CharacterDetail? character) =>
        character is { RetiredAt: null, IsDemo: false } && character.Id == command.CharacterId && character.WorkspaceId == command.WorkspaceId;

    static bool IsEligibleSession(SetFarmSessionReputationGoal command, FarmSession? session) =>
        session is not null && session.Id == command.SessionId && session.CharacterId == command.CharacterId &&
        session.WorkspaceId == command.WorkspaceId && FarmSessionMath.CanLinkToReputationGoal(session);
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("farm-session-reputation-goal-set")]
public record FarmSessionReputationGoalSet(FactionKey? Faction);
