using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.Stock.Claims;

public record StockClaim(string Source, string? Name, string[] Owners, long? Quantity, long CountedQuantity);

public record StockObservation(
    CharacterId CharacterId, string CharacterName, string Location, long? Quantity, DateTimeOffset? ObservedAt,
    SectionCompleteness Completeness, string Knowledge, bool CountsTowardsStock);

/// <summary>
/// Free quantities are clamped for display, with a separate deficit against the observations. For incomplete
/// coverage the upper endpoint is unknown. With stale complete sections it is a last-seen estimate, not a ceiling.
/// </summary>
public record StockPosition(
    long? ObservedHeld, long CountedClaims, long? FreeMinimum, long? FreeMaximum, long? ObservedDeficit, long? FreshDeficit, bool IsEstimate,
    bool HasClaims, bool IsKeepListed);

[ReadModel]
public record ItemStock(WorkspaceId WorkspaceId, int ItemId, bool IsDemo, StockPosition Position, StockObservation[] Holdings, StockClaim[] Claims)
{
    public static async Task<ItemStock?> StockForItem(WorkspaceId workspaceId, int itemId, IReadModels models, TimeProvider clock)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet || itemId <= 0 ||
            await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false } workspace) return null;

        var snapshot = await AccountSnapshot.Load(workspaceId, models, clock);
        return (await StockBalances.Load(workspace, snapshot, models)).ForItem(workspaceId, itemId, workspace.IsDemo);
    }
}

