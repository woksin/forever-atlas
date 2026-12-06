using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Deals.BuyRules.Setting;

[Command]
public record SetBuyRule(WorkspaceId WorkspaceId, BuyRule Rule)
{
    public async Task<Result<DealPreferencesId, ValidationResult>> Provide(WorkspaceContents? workspace, IDecisionReads reads)
    {
        if (workspace is not { IsDeleted: false }) return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        var id = DealPreferencesId.For(WorkspaceId);
        var rules = (await reads.Get<BuyRuleSettings>(id.Value)).Instance?.Rules ?? [];
        if (rules.Length >= BuyRule.MaximumRules && !rules.Any(rule => rule.Scope == Rule.Scope))
            return ValidationResult.Error($"At most {BuyRule.MaximumRules} buy rules can be saved.", [nameof(Rule)]);
        return id;
    }

    public EventForEventSourceId Handle(DealPreferencesId id) => new(id, new AuctionBuyRuleSet(Rule));
}

public class SetBuyRuleValidator : CommandValidator<SetBuyRule>
{
    public SetBuyRuleValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Rule).Must(rule => rule is { IsValid: true }).WithMessage("Enter a valid scope, price ceiling and minimum quantity.");
    }
}

[EventType("auction-buy-rule-set")]
public record AuctionBuyRuleSet(BuyRule Rule);
