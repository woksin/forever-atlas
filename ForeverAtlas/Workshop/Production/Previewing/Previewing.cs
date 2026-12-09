using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workshop.Production.Previewing;

[ReadModel]
public record PlanPreview(PlanSnapshot Snapshot, string Fingerprint)
{
    internal PlanStepInput[] StepInputs { get; init; } = [];

    public static async Task<IEnumerable<PlanPreview>> PreviewProductionPlan(
        WorkspaceId workspaceId, int recipeId, int quantity, string marketKey, CharacterId? crafterId,
        IReadModels rm, TimeProvider clock, IEnumerable<IItemPriceLookup> prices)
    {
        var inputs = new PlanInputs(recipeId, quantity, marketKey, crafterId);
        if (!inputs.IsValid || workspaceId is null || await rm.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false } workspace ||
            (crafterId is not null && !WorkspaceContents.OwnsCharacter(workspace, crafterId)))
        {
            return [];
        }

        return [await Create(workspaceId, inputs, rm, clock, prices)];
    }

    public static async Task<IEnumerable<PlanPreview>> PreviewSavedPlan(
        WorkspaceId workspaceId, PlanId planId, Guid revision, IReadModels rm, TimeProvider clock, IEnumerable<IItemPriceLookup> prices)
    {
        var plan = await SavedPlan.FindInWorkspace(workspaceId, planId, rm);
        return plan is not { IsArchived: false } || plan.Revision != revision ? [] : [await Create(workspaceId, plan.Snapshot.Inputs, rm, clock, prices)];
    }

    internal static async Task<PlanPreview> Create(WorkspaceId workspaceId, PlanInputs inputs, IReadModels rm, TimeProvider clock, IEnumerable<IItemPriceLookup> prices)
    {
        var (snapshot, stepInputs) = await PlanSnapshot.Compute(workspaceId, inputs, rm, clock, prices);
        return new(snapshot, snapshot.Fingerprint(stepInputs)) { StepInputs = stepInputs };
    }
}
