using ForeverAtlas.Collections.Goals.Progress;

namespace ForeverAtlas.Goals.Opportunities.Planning;

public static class OpportunityPlanner
{
    // Each attainable minute total holds the most claims served in exactly that time.
    // Descending updates keep a shared block indivisible and charge for it once.
    public static IEnumerable<PlannedBlock> Plan(ICollectionBlockSource source, IEnumerable<CollectionTarget> targets, int budgetMinutes)
    {
        if (budgetMinutes is < 1 or > 480) return [];
        var best = new Selection?[budgetMinutes + 1];
        best[0] = new(0, null, null);
        foreach (var block in source.Blocks(targets).Where(block => block.Minutes > 0 && block.Claims.Length > 0)
            .OrderBy(block => block.Claims[0].Kind).ThenBy(block => block.Claims[0].CollectibleId.Value))
        {
            for (var minutes = budgetMinutes; minutes >= block.Minutes; minutes--)
            {
                if (best[minutes - block.Minutes] is not { } previous) continue;
                var served = previous.Served + block.Claims.Length;
                if (served > (best[minutes]?.Served ?? 0)) best[minutes] = new(served, block, previous);
            }
        }

        var selection = best.OfType<Selection>().MaxBy(option => option.Served);
        var blocks = new Stack<PlannedBlock>();
        while (selection?.Block is { } chosen)
        {
            blocks.Push(chosen);
            selection = selection.Previous;
        }
        return blocks;
    }

    sealed record Selection(int Served, PlannedBlock? Block, Selection? Previous);
}
