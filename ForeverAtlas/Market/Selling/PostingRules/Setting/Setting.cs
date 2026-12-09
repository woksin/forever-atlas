using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Selling.PostingRules.Setting;

[Command]
public record SetPostingRule(WorkspaceId WorkspaceId, PostingRule Rule)
{
    public async Task<Result<EventForEventSourceId, ValidationResult>> Handle(
        WorkspaceContents? workspace, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (workspace is not { IsDeleted: false }) return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        var id = SellPreferencesId.For(WorkspaceId);
        if (!await RuleCapacityCheck.Allows(new CheckPostingRuleCapacity(id, Rule.Scope), pipeline, cancellationToken))
            return ValidationResult.Error($"At most {PostingRule.MaximumRules} posting rules can be saved.", [nameof(Rule)]);
        return new EventForEventSourceId(id, new AuctionPostingRuleSet(Rule));
    }
}

[Command, ProtocolOnly]
internal sealed record CheckPostingRuleCapacity(SellPreferencesId PreferencesSource, PostingRuleScope Scope)
{
    public bool Handle([LookUpBy(nameof(PreferencesSource))] SellPreferences? preferences)
    {
        RuleCapacityCheck.RequireReadProtection();
        var rules = preferences?.PostingRules ?? [];
        return rules.Length < PostingRule.MaximumRules || rules.Any(rule => rule.Scope == Scope);
    }
}

public class SetPostingRuleValidator : CommandValidator<SetPostingRule>
{
    public SetPostingRuleValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Rule).Must(rule => rule is { IsValid: true }).WithMessage("Enter a valid scope, undercut, floor, price and posting limits.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("auction-posting-rule-set")]
public record AuctionPostingRuleSet(PostingRule Rule);
