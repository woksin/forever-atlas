using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Storage.Advising;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    async Task<FigureExplanation> ExplainStorage(WorkspaceToolScope scope, FigureId figure, DateTimeOffset asOf, CancellationToken token)
    {
        var id = figure.Value;
        var overview = (await First(StorageOverview.StorageForWorkspace(scope.WorkspaceId, _models, _clock), token)).SingleOrDefault();
        if (overview is null) return UnknownFigure(id, asOf, NoFigure);
        if (figure.Kind == FigureKind.StorageConsolidation) return ExplainConsolidation(id, figure.ItemId, overview, asOf);

        var character = overview.Characters.SingleOrDefault(row => row.CharacterId.Value == figure.EntityId);
        if (character is null) return UnknownFigure(id, asOf, NoFigure);
        return figure.Kind == FigureKind.StorageSpace
            ? ExplainSpace(id, figure.Location!, character, overview.IsDemo, asOf)
            : ExplainVendor(id, figure, character, overview.IsDemo, asOf);
    }

    static FigureExplanation ExplainSpace(string id, string location, StorageCharacter character, bool isDemo, DateTimeOffset asOf)
    {
        var space = location == InventoryLocation.Bank ? character.Bank : character.Bags;
        var generalOnly = location == "general-bags";
        var general = space.GeneralPurpose;
        var age = generalOnly ? general?.Age ?? space.CapacityAge : space.CapacityAge;
        var capacity = generalOnly ? general?.TotalSlots : space.Capacity;
        var free = generalOnly ? general?.FreeSlots : space.FreeSlots;
        return new(id, free.HasValue ? age.Knowledge : Knowledge.Unknown, free.HasValue ? null : "The per-container observations do not establish a free-slot total.", asOf, isDemo,
            new { Capacity = capacity, FreeSlots = free, space.MainBankFreeSlots, CapacityCoverage = age, ItemCoverage = space.Age,
                SpecialContainerCount = space.SpecialContainers.Length, SpecialContainers = space.SpecialContainers.Take(MaximumStorageLocations).ToArray() },
            [SourceAge(space.CapacitySource?.Value ?? "Storage capacity observation", asOf, age.ObservedAt), SourceAge("Inventory observation", asOf, space.Age.ObservedAt)],
            ["Slot counts sum reported containers only with adequate coverage. An unknown count is not an empty container.",
                "General-purpose bags exclude specialty bags and the keyring. Specialty container details are capped at 20."]);
    }

    static FigureExplanation ExplainVendor(string id, FigureId figure, StorageCharacter character, bool isDemo, DateTimeOffset asOf)
    {
        if (figure.Kind == FigureKind.StorageVendorTotal)
        {
            var candidates = character.VendorItems.Where(item => item.IsCandidate).ToArray();
            return VendorExplanation(id, character, isDemo, asOf, character.VendorTotalCopper,
                new { character.VendorTotalCopper, Candidates = candidates.Length }, candidates.Select(row => row.CatalogObservedAt));
        }

        if (character.VendorItems.SingleOrDefault(row => row.ItemId == figure.ItemId) is not { } item) return UnknownFigure(id, asOf, NoFigure);
        return VendorExplanation(id, character, isDemo, asOf, item.ValueCopper,
            new { item.IsCandidate, item.Quality, item.Quantity, item.UnitCopper, item.ValueCopper }, [item.CatalogObservedAt]);
    }

    static FigureExplanation VendorExplanation(string id, StorageCharacter character, bool isDemo, DateTimeOffset asOf,
        long? copper, object inputs, IEnumerable<DateTimeOffset?> catalogTimes) =>
        new(id, copper.HasValue ? Knowledge.Known : Knowledge.Unknown, copper.HasValue ? null : "No supported vendor value.", asOf, isDemo, inputs,
            [SourceAge("Bag items", asOf, character.Bags.Age.ObservedAt), SourceAge("Bank items", asOf, character.Bank.Age.ObservedAt),
                SourceAge("Workspace item catalog (observed vendor values)", asOf, catalogTimes)],
            ["Observed unprotected poor-quality units times observed vendor value per unit; total sums the qualifying items.",
                "An entirely unobserved inventory is not empty. Candidate value is not a sale or an auction quote."]);

    static FigureExplanation ExplainConsolidation(string id, int itemId, StorageOverview overview, DateTimeOffset asOf)
    {
        if (overview.Consolidation.SingleOrDefault(row => row.ItemId == itemId) is not { } item) return UnknownFigure(id, asOf, NoFigure);
        var observation = Consolidation(item);
        var itemTimes = overview.Characters.SelectMany(character => new[] { character.Bags.Age.ObservedAt, character.Bank.Age.ObservedAt });
        return new(id, Knowledge.Known, null, asOf, overview.IsDemo,
            new { item.Held, item.PlanNeed, item.RestockNeed, item.Surplus, item.StackSize,
                observation.PartialStackLocationCount, PartialStackCounts = observation.PartialStackLocations.Select(stack => new { stack.CharacterId, stack.Location, stack.Count }).ToArray() },
            [SourceAge("Workspace inventory coverage (bags and bank)", asOf, itemTimes),
                SourceAge("Workspace commitments and item catalog (no timestamp in this row)", asOf, (DateTimeOffset?)null)],
            ["Surplus is observed holdings less plan and restock needs, floored at zero. It is not a sell recommendation.",
                "Partial stacks use the observed stack size. Location details are capped at 20."]);
    }
}
