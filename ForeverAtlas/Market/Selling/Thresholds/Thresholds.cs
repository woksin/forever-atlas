using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Prices;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Selling.Thresholds;

[Command]
public record SetSellThresholds(WorkspaceId WorkspaceId, int MaxAgeHours, string MinimumConfidence, bool IncludeFixture)
{
    public Result<SellPreferencesId, ValidationResult> Provide(WorkspaceContents? workspace) => SellPreferencesId.Active(WorkspaceId, workspace);

    public EventForEventSourceId Handle(SellPreferencesId id) => new(id, new SellThresholdsSet(new(MaxAgeHours, MinimumConfidence, IncludeFixture)));
}

public class SetSellThresholdsValidator : CommandValidator<SetSellThresholds>
{
    public SetSellThresholdsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.MaxAgeHours).InclusiveBetween(1, 168);
        RuleFor(command => command.MinimumConfidence).Must(value => value is ConfidenceClasses.Low or ConfidenceClasses.Medium or ConfidenceClasses.High);
    }
}

[EventType("sell-thresholds-set")]
public record SellThresholdsSet(SellThreshold Threshold);
