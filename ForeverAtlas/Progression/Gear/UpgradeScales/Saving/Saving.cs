using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Gear.UpgradeScales.Saving;

[Command]
public record SaveUpgradeScale(WorkspaceId WorkspaceId, UpgradeScaleId ScaleId, UpgradeScaleName Name, UpgradeStatWeight[] Weights) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : UpgradeScaleBookId.For(WorkspaceId);

    public Result<UpgradeScaleSaved, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, UpgradeScaleBook? book)
    {
        if (workspace is not { IsDeleted: false })
        {
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        }
        if (book is { Scales.Length: >= UpgradeScaleBook.MaximumScales } && !book.Scales.Any(scale => scale.Id == ScaleId))
        {
            return ValidationResult.Error("This workspace already has 32 upgrade scales.", [nameof(ScaleId)]);
        }

        return new UpgradeScaleSaved(WorkspaceId, new(ScaleId, Name.Value.Trim(), Weights));
    }
}

public class SaveUpgradeScaleValidator : CommandValidator<SaveUpgradeScale>
{
    const decimal MaximumWeight = 1000m;

    public SaveUpgradeScaleValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleFor<UpgradeScaleId>(command => command.ScaleId).Must(id => id is not null && id.Value != Guid.Empty)
            .WithMessage("An upgrade scale ID is required.");
        RuleFor(command => command.Name).Must(name =>
            !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 80 && !name.Any(char.IsControl))
            .WithMessage("Give the scale a plain-text name of 1 to 80 characters.");
        RuleFor(command => command.Weights).Must(ValidWeights)
            .WithMessage("Use up to 32 distinct stat tokens and weights between -1000 and 1000.");
    }

    static bool ValidWeights(UpgradeStatWeight[]? weights) => weights is { Length: <= ObservedItemStat.MaximumCount } &&
        weights.All(weight => weight is not null && ObservedItemStat.IsToken(weight.Token) && weight.Weight is >= -MaximumWeight and <= MaximumWeight) &&
        weights.Select(weight => weight.Token).Distinct(StringComparer.Ordinal).Count() == weights.Length;
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("upgrade-scale-saved")]
public record UpgradeScaleSaved(WorkspaceId WorkspaceId, UpgradeScale Scale);
