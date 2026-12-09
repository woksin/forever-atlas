using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Gear.UpgradeScales.Saving;

[Command]
public record SaveUpgradeScale(WorkspaceId WorkspaceId, UpgradeScaleId ScaleId, UpgradeScaleName Name, UpgradeStatWeight[] Weights) : ICanProvideEventSourceId
{
    const decimal MaximumWeight = 1000m;

    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : UpgradeScaleBookId.For(WorkspaceId);

    public Result<UpgradeScaleSaved, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, UpgradeScaleBook? book)
    {
        if (workspace is not { IsDeleted: false })
        {
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        }
        if (ScaleId is null || ScaleId.Value == Guid.Empty)
        {
            return ValidationResult.Error("An upgrade scale ID is required.", [nameof(ScaleId)]);
        }
        var name = Name?.Value;
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 80 || name.Any(char.IsControl))
        {
            return ValidationResult.Error("Give the scale a plain-text name of 1 to 80 characters.", [nameof(Name)]);
        }
        if (!ValidWeights(Weights))
        {
            return ValidationResult.Error("Use up to 32 distinct stat tokens and weights between -1000 and 1000.", [nameof(Weights)]);
        }
        if (book is { Scales.Length: >= UpgradeScaleBook.MaximumScales } && !book.Scales.Any(scale => scale.Id == ScaleId))
        {
            return ValidationResult.Error("This workspace already has 32 upgrade scales.", [nameof(ScaleId)]);
        }

        return new UpgradeScaleSaved(WorkspaceId, new(ScaleId, name.Trim(), Weights));
    }

    static bool ValidWeights(UpgradeStatWeight[]? weights) => weights is { Length: <= ObservedItemStat.MaximumCount } &&
        weights.All(weight => weight is not null && ObservedItemStat.IsToken(weight.Token) && weight.Weight is >= -MaximumWeight and <= MaximumWeight) &&
        weights.Select(weight => weight.Token).Distinct(StringComparer.Ordinal).Count() == weights.Length;
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("upgrade-scale-saved")]
public record UpgradeScaleSaved(WorkspaceId WorkspaceId, UpgradeScale Scale);
