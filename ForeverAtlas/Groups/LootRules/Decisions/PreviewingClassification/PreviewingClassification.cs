using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Groups.LootRules.Decisions.Classifying;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Groups.LootRules.Decisions.PreviewingClassification;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public sealed record PreviewLootAwardClassification(WorkspaceId WorkspaceId, LootDecisionId[] DecisionIds, LootClause CurrentClause, LootClause Clause)
    : ICanProvideEventSourceId, ILootRulesCommand
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;
    public override string ToString() => nameof(PreviewLootAwardClassification);

    public Result<AwardClassification, ValidationResult> Handle(WorkspaceContents? workspace, LootRulesBook? book) =>
        LootRulesInput.Active(workspace, WorkspaceId) ? AwardClassification.Resolve(book, DecisionIds, CurrentClause, Clause) : LootRulesInput.Inactive();
}

public sealed class PreviewLootAwardClassificationValidator : CommandValidator<PreviewLootAwardClassification>
{
    public PreviewLootAwardClassificationValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.DecisionIds).Must(AwardClassification.ValidSelection).WithMessage("Choose one or more different awards.");
        RuleFor(command => command.Clause).Must(AwardClassification.ValidClause).WithMessage("Choose a loot rule.");
        RuleFor(command => command.CurrentClause).Must((command, current) => AwardClassification.ValidChange(current, command.Clause))
            .WithMessage("Choose a different loot rule from the one the awards have now.");
    }
}
