namespace ForeverAtlas.Workshop.Production.Listing;

/// <summary>
/// What a saved production plan still needs. One rule for the Sell advisor's plan protection and the mail plan's
/// cap (ADR 0126): a plan needs the reagents of its snapshot until every step is ticked off, then nothing.
/// The snapshot does not say which step consumes which reagent, so a partly ticked plan still needs all of them.
/// </summary>
internal static class PlanNeeds
{
    internal static bool IsUnfinished(SavedPlan plan) => plan.CompletedSteps.Distinct().Count() < plan.Snapshot.StepCount;

    /// <summary>Units per reagent the plan's craft steps consume, or nothing when the plan is finished.</summary>
    internal static IReadOnlyDictionary<int, long> ReagentsNeeded(SavedPlan plan) => IsUnfinished(plan)
        ? plan.Snapshot.Reagents.GroupBy(reagent => reagent.ItemId).ToDictionary(group => group.Key, group => group.Sum(reagent => reagent.Quantity))
        : new Dictionary<int, long>();
}
