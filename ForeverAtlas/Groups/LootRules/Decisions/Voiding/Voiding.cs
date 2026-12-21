using Cratis.Chronicle.Events;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.LootRules.Decisions.Voiding;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record VoidLootDecision(WorkspaceId WorkspaceId, LootDecisionId DecisionId) : ICanProvideEventSourceId, ILootRulesCommand
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<LootDecisionVoided, ValidationResult> Handle(WorkspaceContents? workspace, LootRulesBook? book)
    {
        if (!LootRulesInput.Active(workspace, WorkspaceId)) return LootRulesInput.Inactive();
        if (book?.Decisions.Any(decision => decision.Id == DecisionId) is not true) return LootRulesInput.MissingDecision();
        return new LootDecisionVoided(WorkspaceId, DecisionId);
    }
}

public class VoidLootDecisionValidator : CommandValidator<VoidLootDecision>
{
    public VoidLootDecisionValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.DecisionId).NotNull().NotEqual(new LootDecisionId(Guid.Empty));
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("loot-decision-voided")]
public record LootDecisionVoided(WorkspaceId WorkspaceId, LootDecisionId DecisionId);
