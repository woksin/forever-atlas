using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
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

    public Result<FarmSessionReputationGoalSet[], (ValidationResult?, ValidationResult?, ValidationResult?, ValidationResult?)> Handle(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace,
        [LookUpBy(nameof(SessionId))] FarmSession? session,
        [LookUpBy(nameof(CharacterId))] CharacterDetail? character,
        [LookUpBy(nameof(CharacterId))] ReputationState? reputation)
    {
        var workspaceError = workspace is { IsDeleted: false, IsDemo: false } && workspace.Id == WorkspaceId
            ? null : ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        var characterError = character is { RetiredAt: null, IsDemo: false } && character.Id == CharacterId && character.WorkspaceId == WorkspaceId
            ? null : ValidationResult.Error("Choose an active character in this workspace.", [nameof(CharacterId)]);
        var sessionError = session is not null && session.Id == SessionId && session.CharacterId == CharacterId &&
            session.WorkspaceId == WorkspaceId && FarmSessionMath.CanLinkToReputationGoal(session)
            ? null : ValidationResult.Error("Choose a finished, non-sample farm session for this character in this workspace.", [nameof(SessionId)]);
        var factionError = Faction is null || reputation?.Goals.Any(goal => goal.Faction == Faction) == true
            ? null : ValidationResult.Error("Choose an open reputation goal for this character.", [nameof(Faction)]);
        if (workspaceError is not null || characterError is not null || sessionError is not null || factionError is not null)
            return (workspaceError, characterError, sessionError, factionError);

        return session!.ReputationGoalFaction != Faction ? new[] { new FarmSessionReputationGoalSet(Faction) } : Array.Empty<FarmSessionReputationGoalSet>();
    }
}

public class SetFarmSessionReputationGoalValidator : CommandValidator<SetFarmSessionReputationGoal>
{
    public SetFarmSessionReputationGoalValidator()
    {
        RuleFor<FactionKey?>(command => command.Faction).Must(faction => faction is null || faction.Value > 0)
            .WithMessage("Choose an open reputation goal for this character.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("farm-session-reputation-goal-set")]
public record FarmSessionReputationGoalSet(FactionKey? Faction);
