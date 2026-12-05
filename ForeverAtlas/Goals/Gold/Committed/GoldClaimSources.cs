using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.MailRouting.Planning;

namespace ForeverAtlas.Goals.Gold.Committed;

internal static class GoldClaimSources
{
    internal static IEnumerable<GoldClaim> Postage(MailPlanInputs inputs, IReadOnlyDictionary<CharacterId, CharacterDetail> roster, DateTimeOffset now)
    {
        var rules = inputs.Rules.ToDictionary(rule => rule.Id);
        var plans = inputs.Plans.ToDictionary(plan => plan.Id);
        foreach (var source in MailPlanRules.Compose(inputs, now).Sources)
        {
            var routes = source.Lines.Where(line => line.Status == MailLineStatus.Ready).DistinctBy(line => (line.RuleId, line.ItemId));
            foreach (var line in routes)
            {
                var rule = rules[line.RuleId];
                var evidence = new List<GoldClaimEvidence> { new("ruleDefined", rule.DefinedAt), new("bags", source.Bags.ObservedAt), new("bank", source.Bank.ObservedAt) };
                if (rule.PlanId is { } planId && plans.TryGetValue(planId, out var plan))
                {
                    var recipient = roster[line.DestinationId];
                    evidence.AddRange([new("planSaved", plan.SnapshotAt), new("recipientBags", recipient.Bags?.ObservedAt), new("recipientBank", recipient.Bank?.ObservedAt)]);
                }
                // There is no observed route postage or known attachment count. Do not invent a per-item fee.
                yield return new($"postage:{source.CharacterId.Value}:{line.RuleId.Value}:{line.ItemId}", "postage", line.RuleName,
                    source.CharacterId, line.ItemId, null, null, [.. evidence]);
            }
        }
    }
}
