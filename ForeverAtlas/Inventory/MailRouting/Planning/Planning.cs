using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Market.Selling.Advisor;
using ForeverAtlas.Progression.Gear.GearSets;
using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.MailRouting.Planning;

/// <summary>
/// What each character holds that a routing rule sends elsewhere, computed from observed bags and bank when read.
/// It is a list to follow by hand: Atlas mails nothing. Postage is not shown because no cost is observed.
/// </summary>
/// <param name="IsDemo">Whether the characters are demo data.</param>
/// <param name="Sources">Characters with matched items, and characters whose bags or bank are unknown.</param>
/// <param name="RuleProblems">Rules that cannot be applied as entered.</param>
[ReadModel]
public record MailPlan(bool IsDemo, IEnumerable<MailPlanSource> Sources, IEnumerable<MailRuleProblem> RuleProblems)
{
    public static ISubject<IEnumerable<MailPlan>> MailPlanForWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock) =>
        Observable.CombineLatest(
                rm.Observe<MailRoutingRule>(rule => rule.WorkspaceId == workspaceId),
                rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
                rm.Observe<SavedPlan>(plan => plan.WorkspaceId == workspaceId),
                rm.Observe<CharacterGearSets>(sets => sets.WorkspaceId == workspaceId),
                (rules, characters, plans, gearSets) => (IEnumerable<MailPlan>)
                    [MailPlanRules.Compose([.. rules], [.. characters], [.. plans], [.. gearSets], clock.GetUtcNow())])
            .AsLiveQuery();
}

/// <summary>
/// One character's matched items with the age of the two observations they come from.
/// </summary>
public record MailPlanSource(
    CharacterId CharacterId,
    string CharacterName,
    ObservedSectionAge Bags,
    ObservedSectionAge Bank,
    IEnumerable<MailPlanLine> Lines);

/// <summary>
/// One item a rule matched on a character.
/// </summary>
/// <param name="Quantity">Observed in bags and bank, less what the rule keeps on the source. A lower bound when a container is partial.</param>
/// <param name="InBags">The part of the quantity observed in bags; the rest is in the bank and has to be withdrawn first.</param>
/// <param name="KeptOnSource">What the rule leaves on the source.</param>
/// <param name="Status">Only <see cref="MailLineStatus.Ready"/> is a routing.</param>
/// <param name="Reason">Why the line is not routed. Empty when it is.</param>
/// <param name="ScopeBlockers">What is different or unknown between the two characters. Empty when their observed scope matches.</param>
public record MailPlanLine(
    int ItemId,
    long Quantity,
    long InBags,
    int KeptOnSource,
    CharacterId DestinationId,
    string DestinationName,
    MailRoutingRuleId RuleId,
    string RuleName,
    MailLineStatus Status,
    string Reason,
    string ScopeBlockers);

public record MailRuleProblem(MailRoutingRuleId RuleId, string Problem);

static class MailPlanRules
{
    internal const string BindingUnknown = "Binding unknown – check in game.";

    internal static MailPlan Compose(
        MailRoutingRule[] rules, CharacterDetail[] characters, SavedPlan[] plans, CharacterGearSets[] gearSets, DateTimeOffset now)
    {
        var byId = characters.ToDictionary(character => character.Id);
        var problems = new List<MailRuleProblem>();
        var routes = Routes(rules, byId, plans, problems);
        var inGearSets = SellStock.GearSetItems(new AccountSnapshot(characters, [], [], now), gearSets);
        var sources = routes.Count == 0 ? Array.Empty<MailPlanSource>() : characters
            .OrderBy(character => character.Name.Value, StringComparer.Ordinal).ThenBy(character => character.Id.Value)
            .Select(character =>
            {
                var stock = ObservedStock.Of(character, now);
                var lines = stock.ItemIds.Select(itemId => Line(character, stock, itemId, routes, byId, inGearSets)).OfType<MailPlanLine>().ToArray();
                return (Source: new MailPlanSource(character.Id, character.Name.Value, stock.Bags.Age, stock.Bank.Age, lines), stock.IsFullyObserved);
            })
            // A character with an unobserved container stays listed: nothing matched is not the same as nothing to mail.
            .Where(row => row.Source.Lines.Any() || !row.IsFullyObserved)
            .Select(row => row.Source)
            .ToArray();
        return new(characters.Any(character => character.IsDemo), sources, problems);
    }

    // One item has one destination in the workspace: that of the highest priority rule matching it, the earliest
    // rule on a tie. A lower rule never moves the item away from that destination again.
    static Dictionary<int, MailRoutingRule> Routes(
        MailRoutingRule[] rules, Dictionary<CharacterId, CharacterDetail> characters, SavedPlan[] plans, List<MailRuleProblem> problems)
    {
        var planInputs = plans.Where(plan => !plan.IsArchived)
            .ToDictionary(plan => plan.Id, plan => plan.Snapshot.Reagents.Select(reagent => reagent.ItemId).ToArray());
        var routes = new Dictionary<int, MailRoutingRule>();
        foreach (var rule in rules.OrderByDescending(rule => rule.Priority).ThenBy(rule => rule.DefinedAt).ThenBy(rule => rule.Id.Value))
        {
            if (!characters.ContainsKey(rule.DestinationId))
            {
                problems.Add(new(rule.Id, "The destination character is not observed in this workspace. The rule routes nothing."));
                continue;
            }

            var itemIds = rule.Match == MailRoutingMatch.SavedPlanInputs ? PlanInputs(rule.PlanId, planInputs) : rule.ItemIds;
            if (itemIds is null)
            {
                problems.Add(new(rule.Id, "The saved production plan is archived or no longer exists. The rule routes nothing."));
                continue;
            }

            foreach (var itemId in itemIds) routes.TryAdd(itemId, rule);
        }

        return routes;
    }

    static int[]? PlanInputs(PlanId? planId, Dictionary<PlanId, int[]> planInputs) =>
        planId is not null && planInputs.TryGetValue(planId, out var inputs) ? inputs : null;

    static MailPlanLine? Line(
        CharacterDetail source, ObservedStock stock, int itemId, Dictionary<int, MailRoutingRule> routes,
        Dictionary<CharacterId, CharacterDetail> characters,
        Dictionary<int, (CharacterId Owner, string OwnerName, string Set)[]> inGearSets)
    {
        if (!routes.TryGetValue(itemId, out var rule) || rule.DestinationId == source.Id) return null;
        var quantity = stock.Quantity(itemId) - rule.KeepOnSource;
        if (quantity <= 0) return null;
        var destination = characters[rule.DestinationId];
        var blockers = string.Join(" ", TransferScope.Blockers(source, destination));
        var (status, reason) = Judge(source, itemId, blockers, inGearSets);
        return new(itemId, quantity, Math.Min(quantity, stock.Bags.Quantities.GetValueOrDefault(itemId)), rule.KeepOnSource,
            destination.Id, destination.Name.Value, rule.Id, rule.Name, status, reason, blockers);
    }

    static (MailLineStatus Status, string Reason) Judge(
        CharacterDetail source, int itemId, string scopeBlockers, Dictionary<int, (CharacterId Owner, string OwnerName, string Set)[]> inGearSets)
    {
        if (SellStock.GearSetOf(inGearSets, itemId, source.Id) is { } gearSet) return (MailLineStatus.KeptForGearSet, $"In gear set {gearSet}.");
        return IsBound(source, itemId) switch
        {
            null => (MailLineStatus.BindingUnknown, BindingUnknown),
            true => (MailLineStatus.Soulbound, "Soulbound."),
            false when scopeBlockers.Length > 0 => (MailLineStatus.ScopeUnconfirmed, scopeBlockers),
            false => (MailLineStatus.Ready, string.Empty)
        };
    }

    // No inventory source records binding today: an observed item is an id, a location and a quantity, and the item
    // catalog has no bind type. Every line is therefore unknown, and nothing is guessed from the item (ADR 0126).
#pragma warning disable IDE0060, RCS1163 // The arguments are what a source that records binding will be asked about.
    static bool? IsBound(CharacterDetail holder, int itemId) => null;
#pragma warning restore IDE0060, RCS1163
}
