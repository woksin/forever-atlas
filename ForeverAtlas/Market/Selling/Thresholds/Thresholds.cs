using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Prices;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Selling.Thresholds;

[Command]
public record SetSellThresholds(WorkspaceId WorkspaceId, PriceEvidenceAgeHours MaxAgeHours, PriceConfidenceClass MinimumConfidence, bool IncludeFixture)
{
    public Result<SellPreferencesId, ValidationResult> Provide(WorkspaceContents? workspace) => SellPreferencesId.Active(WorkspaceId, workspace);

    public EventForEventSourceId Handle(SellPreferencesId id) => new(id, new SellThresholdsSet(new(MaxAgeHours.Value, MinimumConfidence.Value, IncludeFixture)));
}

public class SetSellThresholdsValidator : CommandValidator<SetSellThresholds>
{
    public SetSellThresholdsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.MaxAgeHours == null ? 0 : command.MaxAgeHours.Value).InclusiveBetween(1, 168)
            .OverridePropertyName(nameof(SetSellThresholds.MaxAgeHours));
        RuleFor<PriceConfidenceClass>(command => command.MinimumConfidence).Must(value => value?.Value is ConfidenceClasses.Low or ConfidenceClasses.Medium or ConfidenceClasses.High);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("sell-thresholds-set")]
public record SellThresholdsSet(SellThreshold Threshold);
