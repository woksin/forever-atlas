using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Inventory.Availability;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Notifications.AlertHistory.Recording;
using ForeverAtlas.Progression.Gear.UpgradeScales;

namespace ForeverAtlas.Workspaces.Workspace.Deletion;

[Command]
public record DeleteWorkspace(WorkspaceId WorkspaceId, string Confirmation)
{
    public async Task<Result<WorkspaceRemoval, ValidationResult>> Provide(
        WorkspaceContents? contents, WorkspaceAlertIndex? alerts, ForeverAtlasDbContext db, IReadModels rm, CancellationToken cancellationToken)
    {
        if (contents is null || contents.IsDeleted || Confirmation != "DELETE")
        {
            return ValidationResult.Error("An active workspace and the exact confirmation DELETE are required.", [nameof(Confirmation)]);
        }

        // Older imports did not append index events. Include their pre-existing read models.
        var characters = await db.CharacterDirectory.Where(character => character.WorkspaceId == WorkspaceId)
            .Select(character => character.Id).ToArrayAsync(cancellationToken);
        var batches = await db.ImportBatches.Where(batch => batch.WorkspaceId == WorkspaceId)
            .Select(batch => batch.Id).ToArrayAsync(cancellationToken);
        var recipes = await rm.Current<KnownRecipeObservation>(recipe => recipe.WorkspaceId == WorkspaceId);
        return new WorkspaceRemoval(contents.CharacterIds.Union(characters.Select(id => id.Value))
            .Union(contents.BatchIds).Union(batches.Select(id => id.Value))
            .Union(contents.ProductionPlanIds ?? [])
            .Union((contents.ItemInfo ?? []).Select(item => item.Id))
            .Union(alerts?.AlertIds ?? [])
            .Union(recipes.Select(recipe => recipe.Id))
            .Union([SellPreferencesId.For(WorkspaceId).Value])
            .Union([UpgradeScaleBookId.For(WorkspaceId).Value])
            .Append(AvailabilityPolicyId.For(WorkspaceId).Value).Distinct().ToArray());
    }

    public IEnumerable<EventForEventSourceId> Handle(WorkspaceRemoval removal) =>
    [
        new(WorkspaceId, new WorkspaceDeleted()),
        .. removal.ItemIds.Select(id => new EventForEventSourceId(new EventSourceId(id.ToString()), new WorkspaceItemRemoved()))
    ];

    public sealed record WorkspaceRemoval(Guid[] ItemIds);
}

[EventType("workspace-deleted")]
public record WorkspaceDeleted;

[EventType("workspace-item-removed")]
public record WorkspaceItemRemoved;
