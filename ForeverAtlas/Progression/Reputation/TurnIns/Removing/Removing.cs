using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Reputation.TurnIns.Planning;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Reputation.TurnIns.Removing;

[Command]
public record RemoveReputationTurnIn(WorkspaceId WorkspaceId, FactionKey FactionId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<ReputationTurnInRemoved[], ValidationResult> Handle(WorkspaceContents? workspace, TurnInRecipeBook? book)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || workspace.Id != WorkspaceId)
            return ValidationResult.Error("Choose an active, non-demo workspace.", [nameof(WorkspaceId)]);
        return book?.Find(FactionId.Value) is null ? Array.Empty<ReputationTurnInRemoved>() : new[] { new ReputationTurnInRemoved(WorkspaceId, FactionId.Value) };
    }
}

public class RemoveReputationTurnInValidator : CommandValidator<RemoveReputationTurnIn>
{
    public RemoveReputationTurnInValidator()
    {
        RuleFor(command => command.FactionId).GreaterThan(0).WithMessage("Choose a faction.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("reputation-turn-in-removed")]
public record ReputationTurnInRemoved(WorkspaceId WorkspaceId, int FactionId);
