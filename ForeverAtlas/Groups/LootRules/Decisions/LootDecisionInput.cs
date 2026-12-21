using Cratis.Arc.Validation;
using ForeverAtlas.Groups.LootRules.Listing;

namespace ForeverAtlas.Groups.LootRules.Decisions;

internal static class LootDecisionInput
{
    internal static bool ValidAward(LootAward? award) => award is not null && award.Valid();
    internal static bool ValidRaidLabel(string? label) => !string.IsNullOrWhiteSpace(label) && LootRulesInput.Plain(label, LootRulesInput.MaxRaidLabel);
    internal static bool ValidReason(string? reason) => LootRulesInput.Plain(reason, LootRulesInput.MaxReason);

    internal static ValidationResult? Check(LootRulesBook? book, LootAward award, TimeProvider clock, out LootRulesVersion? rules)
    {
        rules = book?.InForce(award.Date);
        if (award.Date > clock.GetUtcNow() || rules is null)
            return ValidationResult.Error("Choose a past award date when a loot rules version was in force.", ["Award"]);
        return rules.Terms.Applies(award.ItemId, award.Clause) ? null :
            ValidationResult.Error("Choose a clause from the rules in force on the award date.", ["Award"]);
    }
}
