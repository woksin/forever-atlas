using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Deals.BuyRules.Removing;

[Command]
public record RemoveBuyRule(WorkspaceId WorkspaceId, PostingRuleScope Scope)
{
    public Result<DealPreferencesId, ValidationResult> Provide(WorkspaceContents? workspace) => DealPreferencesId.Active(WorkspaceId, workspace);

    public EventForEventSourceId Handle(DealPreferencesId id) => new(id, new AuctionBuyRuleRemoved(Scope));
}

public class RemoveBuyRuleValidator : CommandValidator<RemoveBuyRule>
{
    public RemoveBuyRuleValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Scope).Must(scope => scope is { IsValid: true }).WithMessage("Choose a valid rule scope.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("auction-buy-rule-removed")]
public record AuctionBuyRuleRemoved(PostingRuleScope Scope);
