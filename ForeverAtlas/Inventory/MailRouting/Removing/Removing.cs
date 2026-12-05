using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Inventory.MailRouting.Listing;

namespace ForeverAtlas.Inventory.MailRouting.Removing;

[Command]
public record RemoveMailRoutingRule(MailRoutingRuleId RuleId)
{
    public Result<MailRoutingRuleRemoved, ValidationResult> Handle(MailRoutingRule? rule) =>
        rule is null
            ? ValidationResult.Error("The routing rule does not exist.", [nameof(RuleId)])
            : new MailRoutingRuleRemoved();
}

[EventType("mail-routing-rule-removed")]
public record MailRoutingRuleRemoved;
