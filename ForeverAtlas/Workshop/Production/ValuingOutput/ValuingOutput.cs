using System.Reactive.Linq;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.ItemCatalog.VendorFloor;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workshop.Production.ValuingOutput;

/// <summary>A current vendor floor for the planned quantity, separate from plan costs and any saved snapshot.</summary>
[ReadModel]
public record PlannedOutputVendorFloor(VendorFloorQuote? Quote, long? TotalCopper)
{
    public static ISubject<PlannedOutputVendorFloor> VendorFloorForPlannedOutput(
        WorkspaceId workspaceId, int itemId, long quantity, IReadModels models)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet || itemId <= 0 || quantity <= 0)
        {
            return Observable.Return(new PlannedOutputVendorFloor(null, null)).AsLiveQuery();
        }

        return models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId)
            .CombineLatest(ObservedVendorFloor.ObserveItem(workspaceId, itemId, models), (workspaces, observations) =>
            {
                var quote = workspaces.FirstOrDefault() switch
                {
                    { IsDeleted: false, IsDemo: true } => WorkshopVendorFloors.FixtureFor(itemId),
                    { IsDeleted: false } => observations.FirstOrDefault()?.Quote,
                    _ => null
                };
                return new PlannedOutputVendorFloor(quote, quote?.TotalFor(quantity));
            })
            .AsLiveQuery();
    }
}
