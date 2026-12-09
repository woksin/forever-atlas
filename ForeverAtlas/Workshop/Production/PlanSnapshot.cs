using System.Security.Cryptography;
using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Workshop.Production.Plan;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Workshop.Production;

/// <summary>The requested settings, including whether to pick a producer automatically.</summary>
public record PlanInputs(int RecipeId, int Quantity, string MarketKey, CharacterId? CrafterId)
{
    internal bool IsValid => RecipeId > 0 && Quantity is >= 1 and <= ProductionPlan.MaxQuantity && MarketKey is { Length: > 0 and <= 128 };
}

/// <summary>The planned work and its evidence, independent of subsequent catalog or inventory changes.</summary>
public record PlanSnapshot(
    PlanInputs Inputs,
    int? OutputItemId,
    string OutputName,
    long? OutputQuantity,
    string CatalogVersion,
    ProductionPlan Plan,
    PlanReagent[] Reagents)
{
    internal int StepCount => Plan.Shopping.Count() + Plan.Transfers.Count() + Plan.CraftSteps.Count();

    // Hash the snapshot and the allocation to its steps. A server-side recompute must still match the preview.
    internal string Fingerprint(PlanStepInput[] stepInputs) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { Snapshot = this, StepInputs = stepInputs })));

    internal static async Task<(PlanSnapshot Snapshot, PlanStepInput[] StepInputs)> Compute(
        WorkspaceId workspaceId,
        PlanInputs inputs,
        IReadModels readModels,
        TimeProvider clock,
        IEnumerable<IItemPriceLookup> prices)
    {
        var (plan, stepInputs) = await ProductionPlan.Compute(workspaceId, inputs.RecipeId, inputs.Quantity, inputs.MarketKey, inputs.CrafterId, readModels, clock, prices);
        var crafts = plan.CraftSteps.ToArray();
        plan = plan with
        {
            CraftSteps = crafts,
            Transfers = [.. plan.Transfers],
            Shopping = [.. plan.Shopping],
            Assumptions = [.. plan.Assumptions],
            Blockers = [.. plan.Blockers]
        };
        var output = SyntheticCatalog.Recipe(inputs.RecipeId)?.Output;
        var reagents = stepInputs.GroupBy(reagent => reagent.ItemId)
            .OrderBy(group => group.Key)
            .Select(group => new PlanReagent(group.Key, SyntheticCatalog.ItemLabel(group.Key), group.Sum(reagent => reagent.Quantity)))
            .ToArray();
        return (new(inputs, output?.ItemId, output is null ? string.Empty : SyntheticCatalog.ItemLabel(output.ItemId),
            output is null || crafts.Length == 0 ? null : (long)output.Quantity * plan.Quantity,
            SyntheticCatalog.Version, plan, reagents), stepInputs);
    }
}

public record PlanReagent(int ItemId, string Name, long Quantity);
