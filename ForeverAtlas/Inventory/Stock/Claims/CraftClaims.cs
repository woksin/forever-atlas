using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workshop.Production.Listing;

namespace ForeverAtlas.Inventory.Stock.Claims;

internal static class CraftClaims
{
    internal static IEnumerable<(int ItemId, StockClaim Claim)> ForPlan(SavedPlan plan, IReadOnlyDictionary<CharacterId, string> owners)
    {
        if (!PlanNeeds.IsUnfinished(plan)) return [];

        var snapshot = plan.Snapshot;
        var firstCraft = snapshot.Plan.Shopping.Count() + snapshot.Plan.Transfers.Count();
        var completed = plan.CompletedSteps.ToHashSet();
        var steps = snapshot.Plan.CraftSteps.Select((craft, index) =>
            (Index: firstCraft + index, Owner: craft.CrafterId ?? snapshot.Inputs.CrafterId)).ToArray();
        var open = steps.Where(step => !completed.Contains(step.Index) && (step.Owner is null || owners.ContainsKey(step.Owner)))
            .ToDictionary(step => step.Index, step => step.Owner);
        if (open.Count == 0) return [];

        if (plan.StepInputs is not { } inputs)
        {
            var includesInactive = steps.Any(step => step.Owner is not null && !owners.ContainsKey(step.Owner));
            return LegacyClaims(plan, OwnerNames(open.Values, owners), includesInactive);
        }

        return inputs.Where(input => input.Quantity > 0 && open.ContainsKey(input.StepIndex)).GroupBy(input => input.ItemId)
            .OrderBy(group => group.Key).Select(group => (group.Key,
                Claim(plan, OwnerNames(group.Select(input => open[input.StepIndex]), owners), group.Sum(input => input.Quantity))));
    }

    // Legacy totals cannot be split. Don't carry a retired crafter's demand into the active total.
    static IEnumerable<(int ItemId, StockClaim Claim)> LegacyClaims(SavedPlan plan, string[] owners, bool includesInactive) =>
        PlanNeeds.ReagentsNeeded(plan).Reagents.Where(row => row.Value > 0).OrderBy(row => row.Key)
            .Select(row => (row.Key, Claim(plan, owners, includesInactive ? null : row.Value)));

    static string[] OwnerNames(IEnumerable<CharacterId?> ids, IReadOnlyDictionary<CharacterId, string> owners) =>
        [.. ids.OfType<CharacterId>().Distinct().Select(id => owners[id]).Order(StringComparer.Ordinal)];

    static StockClaim Claim(SavedPlan plan, string[] owners, long? quantity) => new("craft", plan.Name?.Value ?? string.Empty, owners, quantity, quantity ?? 0);
}
