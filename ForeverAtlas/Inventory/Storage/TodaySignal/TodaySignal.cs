using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Storage.Advising;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.Storage.TodaySignal;

[ReadModel]
public record StorageTodayOverview(bool IsDemo, StorageBagPressure[] NearFullBags, StorageAdviceCounts Counts)
{
    const int NearFullFreeSlots = 5;

    public static ISubject<IEnumerable<StorageTodayOverview>> StorageSignalForWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        StorageOverview.StorageForWorkspace(workspaceId, models, clock)
            .Select(overviews => overviews.Select(Summarize))
            .AsLiveQuery();

    static StorageTodayOverview Summarize(StorageOverview overview) => new(overview.IsDemo,
        [.. overview.Characters.Select(NearFull).OfType<StorageBagPressure>()],
        new(overview.Characters.Sum(character => character.VendorItems.Count(item => item.IsCandidate)),
            overview.Consolidation.Count(item => item.PartialStacks.Length > 0),
            overview.Consolidation.Count(item => item.Surplus > 0)));

    static StorageBagPressure? NearFull(StorageCharacter character) =>
        character.Bags.GeneralPurpose is { TotalSlots: int total, FreeSlots: int free, Age.Knowledge: Knowledge.Known }
            && total > 0 && free <= NearFullFreeSlots
            ? new(character.CharacterId, character.Name, free, total) : null;
}

public record StorageBagPressure(CharacterId CharacterId, string Name, int FreeSlots, int TotalSlots);

public record StorageAdviceCounts(int VendorCandidates, int PartialStackItems, int SurplusItems);
