using ForeverAtlas.Groups.LootRules.Listing;

namespace ForeverAtlas.Groups.LootRules.Decisions.Classifying;

public enum AwardMismatch { NotEligible, NoRulesInForce, RuleNotInVersion, ItemNotOnPriorityList }

public sealed record MismatchedAward(LootDecisionId Id, AwardMismatch Reason);

public sealed record AwardClassification(LootDecisionId[] Fitting, MismatchedAward[] Mismatched)
{
    internal static bool ValidSelection(LootDecisionId[]? ids) => ids is { Length: >= 1 and <= LootRulesInput.MaxDecisions } &&
        ids.All(id => id is not null && id.Value != Guid.Empty) && ids.Distinct().Count() == ids.Length;

    internal static bool ValidClause(LootClause clause) => Enum.IsDefined(clause) && clause != LootClause.Unspecified;

    internal static bool ValidChange(LootClause current, LootClause clause) => Enum.IsDefined(current) && current != clause;

    internal static AwardClassification Resolve(LootRulesBook? book, LootDecisionId[] ids, LootClause current, LootClause clause)
    {
        var decisions = (book?.Decisions ?? []).ToDictionary(decision => decision.Id);
        var checkedAwards = ids.Select(id => (Id: id, Mismatch: Check(book, decisions.GetValueOrDefault(id), current, clause))).ToArray();
        return new([.. checkedAwards.Where(award => award.Mismatch is null).Select(award => award.Id)],
            [.. checkedAwards.Where(award => award.Mismatch is not null).Select(award => new MismatchedAward(award.Id, award.Mismatch!.Value))]);
    }

    static AwardMismatch? Check(LootRulesBook? book, LootDecision? decision, LootClause current, LootClause clause)
    {
        if (decision is not { Source: not null } || decision.Award.Clause != current) return AwardMismatch.NotEligible;
        if (book?.InForce(decision.Award.Date)?.Terms is not { } terms) return AwardMismatch.NoRulesInForce;
        if (terms.Applies(decision.Award.ItemId, clause)) return null;
        return terms.Template == LootTemplate.PriorityList && clause == LootClause.Priority
            ? AwardMismatch.ItemNotOnPriorityList : AwardMismatch.RuleNotInVersion;
    }
}
