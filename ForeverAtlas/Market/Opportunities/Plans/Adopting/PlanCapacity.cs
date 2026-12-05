// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Arc.Validation;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Stock.Claims;
using ForeverAtlas.Market.Opportunities.Personal;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Opportunities.Plans.Adopting;

internal static class PlanCapacity
{
    internal static async Task<ValidationResult?> Validate(WorkspaceContents workspace, MarketKey market, OpportunityItemClaim[] claims,
        long budget, IReadModels models, IItemPriceLookup prices, TimeProvider clock)
    {
        var ownedClaims = claims.Where(claim => claim.CharacterId is not null).ToArray();
        if (budget > 0 || ownedClaims.Length > 0)
        {
            var player = await PlayerContext.LoadContext(workspace.Id, market, models, prices, clock);
            var refusal = ValidateMarketCapacity(player, ownedClaims, budget);
            if (refusal is not null) return refusal;
        }

        if (claims.Length == 0) return null;
        var snapshot = await AccountSnapshot.Load(workspace.Id, models, clock);
        var balances = await StockBalances.Load(workspace, snapshot, models);
        foreach (var item in claims.GroupBy(claim => claim.ItemId))
        {
            var stock = balances.ForItem(workspace.Id, item.Key, workspace.IsDemo);
            if (!HasFreeStock(stock, item.Sum(claim => (long)claim.Quantity)))
                return ValidationResult.Error("An item claim exceeds the known free stock in this workspace.", [nameof(AdoptOpportunityPlan.ItemClaims)]);
        }
        return null;
    }

    static ValidationResult? ValidateMarketCapacity(PlayerContext? player, OpportunityItemClaim[] ownedClaims, long budget)
    {
        if (budget > 0 && (player?.MarketGold.SpendableCopper ?? 0) < budget)
            return ValidationResult.Error("The gold budget exceeds the known spendable gold in this market.", [nameof(AdoptOpportunityPlan.GoldBudgetCopper)]);
        if (ownedClaims.Any(claim => (player?.StockFor(claim.CharacterId!, claim.ItemId).FreeUnits ?? 0) < claim.Quantity))
            return ValidationResult.Error("An item claim exceeds the known free stock for a character in this market.", [nameof(AdoptOpportunityPlan.ItemClaims)]);
        return null;
    }

    static bool HasFreeStock(ItemStock stock, long quantity) =>
        stock.Position is { IsKeepListed: false, IsEstimate: false, FreeMinimum: { } free } && free >= quantity &&
        !stock.Claims.Any(claim => claim.Quantity is null && claim.Source != "wanted");
}
