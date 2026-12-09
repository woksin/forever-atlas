using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Selling.PostingRules.Removing;

[Command]
public record RemovePostingRule(WorkspaceId WorkspaceId, PostingRuleScope Scope)
{
    public Result<SellPreferencesId, ValidationResult> Provide(WorkspaceContents? workspace) => SellPreferencesId.Active(WorkspaceId, workspace);

    public EventForEventSourceId Handle(SellPreferencesId id) => new(id, new AuctionPostingRuleRemoved(Scope));
}

public class RemovePostingRuleValidator : CommandValidator<RemovePostingRule>
{
    public RemovePostingRuleValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Scope).Must(scope => scope is { IsValid: true }).WithMessage("Choose a valid rule scope.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("auction-posting-rule-removed")]
public record AuctionPostingRuleRemoved(PostingRuleScope Scope);
