namespace ForeverAtlas.Workshop.Production.Listing;

/// <summary>
/// What a saved production plan still needs, shared by Sell protection and the mail plan cap (ADR 0126).
/// </summary>
internal static class PlanNeeds
{
    internal static bool IsUnfinished(SavedPlan plan) => !plan.IsArchived && plan.CompletedSteps.Distinct().Count() < plan.Snapshot.StepCount;

    /// <summary>Units consumed by open crafts, or the full snapshot totals when the plan predates step inputs.</summary>
    internal static (IReadOnlyDictionary<int, long> Reagents, bool UsesFullPlanNeed) ReagentsNeeded(SavedPlan plan)
    {
        if (!IsUnfinished(plan))
        {
            return (new Dictionary<int, long>(), false);
        }

        if (plan.StepInputs is not { } stepInputs)
        {
            return (plan.Snapshot.Reagents.GroupBy(reagent => reagent.ItemId)
                .ToDictionary(group => group.Key, group => group.Sum(reagent => reagent.Quantity)), true);
        }

        var completed = plan.CompletedSteps.ToHashSet();
        return (stepInputs.Where(input => !completed.Contains(input.StepIndex)).GroupBy(input => input.ItemId)
            .ToDictionary(group => group.Key, group => group.Sum(input => input.Quantity)), false);
    }
}
