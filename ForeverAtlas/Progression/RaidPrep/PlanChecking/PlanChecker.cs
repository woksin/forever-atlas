using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Progression.Gear.GearSets;

namespace ForeverAtlas.Progression.RaidPrep.PlanChecking;

internal sealed record PlanRequirement(int ItemId, string ItemName, long PerRun, IReadOnlyList<int> StockItemIds);

internal sealed record PlanCheckInput(int PlannedRuns, IReadOnlyList<PlanRequirement> Items, IReadOnlyList<GearSetSlot> GearSlots);

internal sealed record PlanCheckCharacter(CharacterId Id, string? Class);

internal sealed record PlanStock(long FreshQuantity, bool IsComplete);

internal static class PlanChecker
{
    internal static PlanCheckProblem[] Check(
        PlanCheckInput plan, PlanCheckCharacter character, IReadOnlyDictionary<int, PlanStock> holdings,
        IReadOnlyDictionary<int, ItemInfoObservation> catalog) =>
        [.. plan.Items.Select(requirement => CheckSupply(requirement, plan.PlannedRuns, character.Id, holdings, catalog)).OfType<PlanCheckProblem>(),
         .. plan.GearSlots.Where(slot => slot.ItemId.HasValue).Select(slot => CheckGear(slot.ItemId!.Value, character, catalog))];

    static PlanCheckProblem? CheckSupply(PlanRequirement requirement, int runs, CharacterId characterId,
        IReadOnlyDictionary<int, PlanStock> holdings, IReadOnlyDictionary<int, ItemInfoObservation> catalog)
    {
        var needed = requirement.PerRun * runs;
        var evidence = requirement.StockItemIds.Select(id => holdings.GetValueOrDefault(id)).ToArray();
        var fresh = evidence.Sum(stock => stock?.FreshQuantity ?? 0);
        var complete = evidence.All(stock => stock?.IsComplete == true);
        long? held = fresh > 0 || complete ? fresh : null;
        var market = ActionForItem(requirement.ItemId);
        // A fresh positive count is a lower bound, so it can cover a need even in a partial snapshot.
        if (fresh >= needed) return null;
        // Held stock proves coverage on its own; an unobserved catalog item only blocks a shortage verdict.
        var unobservedItem = requirement.StockItemIds.FirstOrDefault(id => !catalog.ContainsKey(id));
        if (unobservedItem > 0)
            return new(PlanCheckKind.CannotCheck, requirement.ItemId, requirement.ItemName, needed, held,
                ActionForItem(unobservedItem), PlanCheckReason.ItemNotObserved);
        if (!complete)
            return new(PlanCheckKind.CannotCheck, requirement.ItemId, requirement.ItemName, needed, held,
                new(PlanCheckActionCode.ReviewInventory, characterId.Value.ToString()), PlanCheckReason.StockNotConfirmed);
        return new(fresh == 0 ? PlanCheckKind.Missing : PlanCheckKind.Short, requirement.ItemId, requirement.ItemName, needed, held, market);
    }

    static PlanCheckProblem CheckGear(int itemId, PlanCheckCharacter character, IReadOnlyDictionary<int, ItemInfoObservation> catalog)
    {
        var item = catalog.GetValueOrDefault(itemId);
        // The observed item type and slot do not prove class equipment restrictions for the character's ruleset.
        var reason = (item, item?.EquipSlot, character.Class) switch
        {
            (null, _, _) => PlanCheckReason.ItemNotObserved,
            (_, null or "", _) => PlanCheckReason.SlotNotObserved,
            (_, _, null or "") => PlanCheckReason.ClassNotObserved,
            _ => PlanCheckReason.ClassEligibilityUnavailable,
        };
        return new(PlanCheckKind.CannotCheck, itemId, item?.Name, 1, null, ActionForItem(itemId), reason);
    }

    static PlanCheckAction ActionForItem(int itemId) => new(PlanCheckActionCode.OpenMarketItem, itemId.ToString(CultureInfo.InvariantCulture));
}
