using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Deals.BuyRules.Setting;

[Command]
public record SetBuyRule(WorkspaceId WorkspaceId, BuyRule Rule)
{
    public async Task<Result<EventForEventSourceId, ValidationResult>> Handle(
        WorkspaceContents? workspace, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (workspace is not { IsDeleted: false }) return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        var id = DealPreferencesId.For(WorkspaceId);
        if (!await RuleCapacityCheck.Allows(new CheckBuyRuleCapacity(id, Rule.Scope), pipeline, cancellationToken))
            return ValidationResult.Error($"At most {BuyRule.MaximumRules} buy rules can be saved.", [nameof(Rule)]);
        return new EventForEventSourceId(id, new AuctionBuyRuleSet(Rule));
    }
}

[Command, ProtocolOnly]
internal sealed record CheckBuyRuleCapacity(DealPreferencesId PreferencesSource, PostingRuleScope Scope)
{
    public bool Handle([LookUpBy(nameof(PreferencesSource))] BuyRuleSettings? settings)
    {
        RuleCapacityCheck.RequireReadProtection();
        var rules = settings?.Rules ?? [];
        return rules.Length < BuyRule.MaximumRules || rules.Any(rule => rule.Scope == Scope);
    }
}

public class SetBuyRuleValidator : CommandValidator<SetBuyRule>
{
    public SetBuyRuleValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Rule).Must(rule => rule is { IsValid: true }).WithMessage("Enter a valid scope, price ceiling and minimum quantity.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("auction-buy-rule-set")]
public record AuctionBuyRuleSet(BuyRule Rule);
