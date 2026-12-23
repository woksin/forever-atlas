using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.LootRules.Decisions.Classifying;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public sealed record ClassifyLootAwards(WorkspaceId WorkspaceId, LootDecisionId[] DecisionIds, LootClause CurrentClause, LootClause Clause)
    : ICanProvideEventSourceId, ILootRulesCommand
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;
    public override string ToString() => nameof(ClassifyLootAwards);

    public Result<LootAwardsClassified, ValidationResult> Handle(WorkspaceContents? workspace, LootRulesBook? book)
    {
        if (!LootRulesInput.Active(workspace, WorkspaceId)) return LootRulesInput.Inactive();
        if (AwardClassification.Resolve(book, DecisionIds, CurrentClause, Clause).Mismatched.Length > 0)
            return ValidationResult.Error("The loot rule does not fit every selected award. Check the awards again.", ["DecisionIds"]);
        return new LootAwardsClassified(WorkspaceId, DecisionIds, Clause);
    }
}

public sealed class ClassifyLootAwardsValidator : CommandValidator<ClassifyLootAwards>
{
    public ClassifyLootAwardsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.DecisionIds).Must(AwardClassification.ValidSelection).WithMessage("Choose one or more different awards.");
        RuleFor(command => command.Clause).Must(AwardClassification.ValidClause).WithMessage("Choose a loot rule.");
        RuleFor(command => command.CurrentClause).Must((command, current) => AwardClassification.ValidChange(current, command.Clause))
            .WithMessage("Choose a different loot rule from the one the awards have now.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("loot-awards-classified")]
public sealed record LootAwardsClassified(WorkspaceId WorkspaceId, LootDecisionId[] DecisionIds, LootClause Clause);
