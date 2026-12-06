using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Selling.PostingRules.Setting;

[Command]
public record SetPostingRule(WorkspaceId WorkspaceId, PostingRule Rule)
{
    public async Task<Result<SellPreferencesId, ValidationResult>> Provide(WorkspaceContents? workspace, IDecisionReads reads)
    {
        if (workspace is not { IsDeleted: false }) return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        var id = SellPreferencesId.For(WorkspaceId);
        var rules = (await reads.Get<SellPreferences>(id.Value)).Instance?.PostingRules ?? [];
        if (rules.Length >= PostingRule.MaximumRules && !rules.Any(rule => rule.Scope == Rule.Scope))
            return ValidationResult.Error($"At most {PostingRule.MaximumRules} posting rules can be saved.", [nameof(Rule)]);
        return id;
    }

    public EventForEventSourceId Handle(SellPreferencesId id) => new(id, new AuctionPostingRuleSet(Rule));
}

public class SetPostingRuleValidator : CommandValidator<SetPostingRule>
{
    public SetPostingRuleValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Rule).Must(rule => rule is { IsValid: true }).WithMessage("Enter a valid scope, undercut, floor, price and posting limits.");
    }
}

[EventType("auction-posting-rule-set")]
public record AuctionPostingRuleSet(PostingRule Rule);
