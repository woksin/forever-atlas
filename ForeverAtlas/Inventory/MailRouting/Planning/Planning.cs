using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Inventory.Reservations.Listing;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Templates;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Market.Selling.Advisor;
using ForeverAtlas.Professions.Catalog;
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
/// <param name="ItemNames">Names for routed items the observed item catalog may lack: restock target names, and the synthetic catalog in a demo workspace.</param>
[ReadModel]
public record MailPlan(bool IsDemo, IEnumerable<MailPlanSource> Sources, IEnumerable<MailRuleProblem> RuleProblems, IEnumerable<MailItemName> ItemNames)
{
    /// <summary>Storage evidence and estimated slot demand for each destination of otherwise mailable lines.</summary>
    public MailDestinationCapacity[] DestinationCapacity { get; init; } = [];

    public static ISubject<IEnumerable<MailPlan>> MailPlanForWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock) =>
        Observable.CombineLatest(
                MailPlanInputs.Observe(workspaceId, rm),
                rm.Observe<CharacterStorageCapacity>(capacity => capacity.WorkspaceId == workspaceId),
                ItemInfo.ItemInfoInWorkspace(workspaceId, rm),
                Observable.Timer(TimeSpan.Zero, TimeSpan.FromHours(1)),
                (inputs, capacities, items, _) =>
                {
                    var now = clock.GetUtcNow();
                    var plan = MailPlanRules.Compose(inputs, now);
                    return (IEnumerable<MailPlan>)[MailCapacity.Assess(plan, capacities, items, now)];
                })
            .AsLiveQuery();
}

/// <summary>
/// Everything the mail plan is computed from, as currently stored for one workspace.
/// </summary>
sealed record MailPlanInputs(
    MailRoutingRule[] Rules,
    CharacterDetail[] Characters,
    SavedPlan[] Plans,
    CharacterGearSets[] GearSets,
    ItemReserve[] Reserves,
    RestockProfile[] RestockProfiles,
    CharacterOutgoingMail[] Outgoing)
{
    internal static IObservable<MailPlanInputs> Observe(WorkspaceId workspace, IReadModels models) => Observable.CombineLatest(
        models.Observe<MailRoutingRule>(rule => rule.WorkspaceId == workspace),
        models.Observe<CharacterDetail>(character => character.WorkspaceId == workspace),
        models.Observe<SavedPlan>(plan => plan.WorkspaceId == workspace),
        models.Observe<CharacterGearSets>(sets => sets.WorkspaceId == workspace),
        models.Observe<ItemReserve>(reserve => reserve.WorkspaceId == workspace),
        models.Observe<RestockProfile>(profile => profile.WorkspaceId == workspace),
        RestockTemplateBook.Observe(workspace, models),
        models.Observe<CharacterOutgoingMail>(mail => mail.WorkspaceId == workspace),
        (rules, characters, plans, gearSets, reserves, restock, templates, outgoing) =>
            new MailPlanInputs([.. rules], [.. characters], [.. plans], [.. gearSets], [.. reserves],
                EffectiveRestock.Apply(templates, characters, restock), [.. outgoing]));

    internal static async Task<MailPlanInputs> Load(WorkspaceId workspace, IReadModels models)
    {
        var characters = await models.Current<CharacterDetail>(character => character.WorkspaceId == workspace);
        var restock = await models.Current<RestockProfile>(profile => profile.WorkspaceId == workspace);
        return new(
            [.. await models.Current<MailRoutingRule>(rule => rule.WorkspaceId == workspace)],
            [.. characters],
            [.. await models.Current<SavedPlan>(plan => plan.WorkspaceId == workspace)],
            [.. await models.Current<CharacterGearSets>(sets => sets.WorkspaceId == workspace)],
            [.. await models.Current<ItemReserve>(reserve => reserve.WorkspaceId == workspace)],
            EffectiveRestock.Apply(await RestockTemplateBook.Load(workspace, models), characters, restock),
            [.. await models.Current<CharacterOutgoingMail>(mail => mail.WorkspaceId == workspace)]);
    }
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
/// One item a rule matched on a character, for the stacks of one observed binding: an item held both bound and
/// unbound, or partly from a source that does not record binding, gives one line for each.
/// </summary>
/// <param name="Quantity">Observed in bags and bank, less what the source keeps, and for a plan rule at most what the plan still needs. A lower bound when a container is partial.</param>
/// <param name="InBags">The part of the quantity observed in bags; the rest is in the bank and has to be withdrawn first.</param>
/// <param name="KeptOnSource">What the source keeps, across all lines of the item: the largest of the rule's keep amount, the source's share of the workspace reserve and the source's restock target. Bound stacks are kept first.</param>
/// <param name="Status">Only <see cref="MailLineStatus.Ready"/> is a routing.</param>
/// <param name="Reason">Why the line is not routed. Empty when it is.</param>
/// <param name="ScopeBlockers">What is different or unknown between the two characters. Empty when their observed scope matches.</param>
/// <param name="KeepReason">Which keep amount decided <paramref name="KeptOnSource"/>.</param>
/// <param name="KeepNote">The workspace reserve earmark, on the reserve line or when the reserve decided the keep amount. Otherwise empty.</param>
/// <param name="PlanName">The saved production plan a plan rule follows. Empty for other rules.</param>
/// <param name="NeededByPlan">What the plan still needs of the item at the destination: its reagent quantity less what the destination's observed bags and bank hold. Null for other rules.</param>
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
    string ScopeBlockers,
    MailKeepReason KeepReason,
    string KeepNote,
    string PlanName,
    long? NeededByPlan)
{
    /// <summary>Whether the cap uses full reagent totals because the saved plan predates step inputs.</summary>
    public bool UsesFullPlanNeed { get; init; }
}

public record MailRuleProblem(MailRoutingRuleId RuleId, string Problem);

public record MailItemName(int ItemId, string Name);

/// <summary>Slot demand compared with the recipient's general-purpose bags and bank. Unknown evidence is not zero.</summary>
public record MailDestinationCapacity(CharacterId DestinationId, string DestinationName, long? EstimatedSlots,
    MailCapacitySpace Bags, MailCapacitySpace Bank, MailCapacityStatus Status);

/// <summary>Free slots from one observation, independent of the items last seen in the container.</summary>
public record MailCapacitySpace(int? FreeSlots, DateTimeOffset? ObservedAt, string Knowledge, int? MainBankFreeSlots = null);

static class MailPlanRules
{
    internal const string BindingUnknown = "Binding unknown – check in game.";
    internal const string Bound = "Bound – cannot mail.";

    static readonly bool?[] _keptFirst = [true, null, false];

    internal static MailPlan Compose(MailPlanInputs inputs, DateTimeOffset now, CharacterId? sourceId = null)
    {
        // A retired entry retains historical observations, but is neither a source nor a destination.
        var characters = inputs.Characters.Where(character => character.RetiredAt is null).ToArray();
        var outgoingById = inputs.Outgoing.ToDictionary(mail => mail.Id);
        var byId = characters.ToDictionary(character => character.Id);
        var stock = characters.ToDictionary(character => character.Id, character => ObservedStock.Of(character, now, outgoingById.GetValueOrDefault(character.Id)));
        var problems = new List<MailRuleProblem>();
        var routes = Routes(inputs.Rules, stock, inputs.Plans, problems);
        var context = new Context(routes, byId,
            SellStock.GearSetItems(new AccountSnapshot(characters, [], [], now), inputs.GearSets),
            inputs.Reserves.GroupBy(reserve => reserve.ItemId).ToDictionary(group => group.Key, group => new Reserve(group.MaxBy(reserve => reserve.Quantity)!)),
            inputs.RestockProfiles.SelectMany(profile => profile.Items.Select(item => (Key: (profile.CharacterId, item.ItemId), item.TargetQuantity)))
                .GroupBy(target => target.Key).ToDictionary(group => group.Key, group => group.Max(target => target.TargetQuantity)));
        var isDemo = inputs.Characters.Any(character => character.IsDemo);

        // Evaluate every character in the same order for both reserve and plan need, even when only one source is requested.
        var sources = routes.Count == 0 ? Array.Empty<MailPlanSource>() : characters
            .OrderBy(character => character.Name.Value, StringComparer.Ordinal).ThenBy(character => character.Id.Value)
            .Select(character =>
            {
                var held = stock[character.Id];
                var lines = held.ItemIds.SelectMany(itemId => Lines(character, held, itemId, context)).ToArray();
                return (Source: new MailPlanSource(character.Id, character.Name.Value, held.Bags.Age, held.Bank.Age, lines), held.IsFullyObserved);
            })
            // A character with an unobserved container stays listed: nothing matched is not the same as nothing to mail.
            .Where(row => row.Source.Lines.Any() || !row.IsFullyObserved)
            .Select(row => row.Source)
            .Where(source => sourceId is null || source.CharacterId == sourceId)
            .ToArray();
        return new(isDemo, sources, problems, Names(routes.Keys, inputs.RestockProfiles, isDemo));
    }

    // One item has one destination in the workspace: that of the highest priority rule matching it, the earliest
    // rule on a tie. A lower rule never moves the item away from that destination again.
    static Dictionary<int, Route> Routes(
        MailRoutingRule[] rules, Dictionary<CharacterId, ObservedStock> stock, SavedPlan[] plans, List<MailRuleProblem> problems)
    {
        var openPlans = plans.Where(plan => !plan.IsArchived).ToDictionary(plan => plan.Id);
        var routes = new Dictionary<int, Route>();
        foreach (var rule in rules.OrderByDescending(rule => rule.Priority).ThenBy(rule => rule.DefinedAt).ThenBy(rule => rule.Id.Value))
        {
            if (!stock.TryGetValue(rule.DestinationId, out var destination))
            {
                problems.Add(new(rule.Id, "The destination character is not observed in this workspace. The rule routes nothing."));
                continue;
            }

            if (rule.Match != MailRoutingMatch.SavedPlanInputs)
            {
                foreach (var itemId in rule.ItemIds) routes.TryAdd(itemId, new(rule));
            }
            else if (PlanProblem(rule, openPlans) is { } problem)
            {
                problems.Add(new(rule.Id, problem));
            }
            else
            {
                // What the destination already holds counts towards the plan, so only the rest is asked of the others.
                var plan = openPlans[rule.PlanId!];
                var (reagents, usesFullPlanNeed) = PlanNeeds.ReagentsNeeded(plan);
                foreach (var (itemId, needed) in reagents.OrderBy(reagent => reagent.Key))
                    routes.TryAdd(itemId, new(rule, plan.Name?.Value ?? string.Empty, Math.Max(0, needed - destination.Quantity(itemId)), usesFullPlanNeed));
            }
        }

        return routes;
    }

    static string? PlanProblem(MailRoutingRule rule, Dictionary<PlanId, SavedPlan> openPlans)
    {
        if (rule.PlanId is null || !openPlans.TryGetValue(rule.PlanId, out var plan))
            return "The saved production plan is archived or no longer exists. The rule routes nothing.";
        return PlanNeeds.IsUnfinished(plan)
            ? null
            : "Every step of the saved production plan is ticked off, so it needs nothing more. The rule routes nothing.";
    }

    // A restock target name is the player's own; the synthetic catalog names only its own demo items.
    static MailItemName[] Names(IEnumerable<int> itemIds, RestockProfile[] restock, bool isDemo)
    {
        var entered = restock.SelectMany(profile => profile.Items)
            .Where(item => !string.IsNullOrWhiteSpace(item.ItemName) && item.ItemName != $"Item #{item.ItemId}")
            .GroupBy(item => item.ItemId).ToDictionary(group => group.Key, group => group.First().ItemName);
        return [.. itemIds.Order()
            .Select(itemId => (itemId, Name: entered.GetValueOrDefault(itemId) ?? (isDemo ? SyntheticCatalog.ItemName(itemId) : null)))
            .Where(row => row.Name is not null)
            .Select(row => new MailItemName(row.itemId, row.Name!))];
    }

    // One item gives up to three lines, one per observed binding of its stacks. What the source keeps is taken from
    // the bound stacks first, then from those of unknown binding, so that what can be mailed is kept last.
    // An item kept for a gear set is one line whatever its binding: it is not routed either way.
    static IEnumerable<MailPlanLine> Lines(CharacterDetail source, ObservedStock stock, int itemId, Context context)
    {
        if (!context.Routes.TryGetValue(itemId, out var route) || route.Rule.DestinationId == source.Id) yield break;
        var rule = route.Rule;
        var destination = context.Characters[rule.DestinationId];
        var blockers = string.Join(" ", TransferScope.Blockers(source, destination));
        var reserve = context.Reserves.GetValueOrDefault(itemId);
        var reserved = reserve?.Take(stock.Quantity(itemId)) ?? 0;
        var earmark = reserve?.Earmark ?? string.Empty;
        var kept = Keep.Of(rule, reserved, earmark, context.RestockTargets.GetValueOrDefault((source.Id, itemId)));
        MailPlanLine? LineOf(long inBags, long quantity, MailLineStatus status, string reason) =>
            quantity > 0
                ? new(itemId, quantity, Math.Min(quantity, inBags), kept.Quantity,
                    destination.Id, destination.Name.Value, rule.Id, rule.Name, status, reason, blockers,
                    kept.Reason, status == MailLineStatus.KeptForReserve ? earmark : kept.Note, route.PlanName, route.Needed) { UsesFullPlanNeed = route.UsesFullPlanNeed }
                : null;

        if (LineOf(BagsOfKeep(stock, itemId, reserved), reserved, MailLineStatus.KeptForReserve, string.Empty) is { } reservedLine)
            yield return reservedLine;

        if (SellStock.GearSetOf(context.InGearSets, itemId, source.Id) is { } gearSet)
        {
            if (LineOf(stock.Bags.Quantities.GetValueOrDefault(itemId), stock.Quantity(itemId) - kept.Quantity,
                    MailLineStatus.KeptForGearSet, $"In gear set {gearSet}.") is { } inSet) yield return inSet;
            yield break;
        }

        long keep = kept.Quantity;
        foreach (var bound in _keptFirst)
        {
            var inBags = stock.Bags.Quantity(itemId, bound);
            var held = inBags + stock.Bank.Quantity(itemId, bound);
            var (status, reason) = Judge(bound, blockers);
            if (LineOf(inBags, route.Take(held - keep, status), status, reason) is { } line) yield return line;
            keep = Math.Max(0, keep - held);
        }
    }

    static long BagsOfKeep(ObservedStock stock, int itemId, long keep)
    {
        long bags = 0;
        foreach (var bound in _keptFirst)
        {
            if (keep <= 0) break;
            var inBags = stock.Bags.Quantity(itemId, bound);
            bags += Math.Min(keep, inBags);
            keep -= inBags + stock.Bank.Quantity(itemId, bound);
        }

        return bags;
    }

    static (MailLineStatus Status, string Reason) Judge(bool? bound, string scopeBlockers) => bound switch
    {
        null => (MailLineStatus.BindingUnknown, BindingUnknown),
        true => (MailLineStatus.Soulbound, Bound),
        false when scopeBlockers.Length > 0 => (MailLineStatus.ScopeUnconfirmed, scopeBlockers),
        false => (MailLineStatus.Ready, string.Empty)
    };

    sealed record Context(
        Dictionary<int, Route> Routes,
        Dictionary<CharacterId, CharacterDetail> Characters,
        Dictionary<int, (CharacterId Owner, string OwnerName, string Set)[]> InGearSets,
        Dictionary<int, Reserve> Reserves,
        Dictionary<(CharacterId CharacterId, int ItemId), int> RestockTargets);

    sealed class Reserve(ItemReserve reserve)
    {
        int _remaining = reserve.Quantity;

        internal string Earmark => reserve.Earmark;

        internal int Take(long held)
        {
            var taken = (int)Math.Min(held, _remaining);
            _remaining -= taken;
            return taken;
        }
    }

    /// <summary>
    /// Where one item goes. For a plan rule it also holds what the plan still needs, which shrinks as sources are
    /// evaluated: only a quantity that is ready to mail uses it up, so a line the player still has to check in game
    /// does not hide what another character could send.
    /// </summary>
    sealed class Route(MailRoutingRule rule, string planName = "", long? needed = null, bool usesFullPlanNeed = false)
    {
        long _remaining = needed ?? 0;

        internal MailRoutingRule Rule => rule;

        internal string PlanName => planName;

        internal long? Needed => needed;

        internal bool UsesFullPlanNeed => usesFullPlanNeed;

        internal long Take(long quantity, MailLineStatus status)
        {
            // A bound stack cannot be mailed at all, so it is listed in full.
            if (needed is null || status == MailLineStatus.Soulbound) return quantity;
            var taken = Math.Clamp(quantity, 0, _remaining);
            if (status == MailLineStatus.Ready) _remaining -= taken;
            return taken;
        }
    }

    readonly record struct Keep(int Quantity, MailKeepReason Reason, string Note)
    {
        // The largest amount is kept. MaxBy returns the first of equal amounts, which gives the documented tie order.
        internal static Keep Of(MailRoutingRule rule, int reserved, string earmark, int restockTarget)
        {
            var kept = new Keep[]
            {
                new(rule.KeepOnSource, MailKeepReason.Rule, string.Empty),
                new(reserved, MailKeepReason.Reserve, earmark),
                new(restockTarget, MailKeepReason.RestockTarget, string.Empty)
            }.MaxBy(candidate => candidate.Quantity);
            return kept.Quantity > 0 ? kept : new(0, MailKeepReason.None, string.Empty);
        }
    }
}
