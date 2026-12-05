using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Prices;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Deals.Setting;

[Command]
public record SetDealThresholds(
    WorkspaceId WorkspaceId, int BelowTypicalPercent, int MaxScanAgeHours, bool ShowStale, int MinimumHistorySamples,
    string MinimumConfidence, long MinimumProfitCopper, string[] Kinds)
{
    public Result<DealPreferencesId, ValidationResult> Provide(WorkspaceContents? workspace) => DealPreferencesId.Active(WorkspaceId, workspace);

    public EventForEventSourceId Handle(DealPreferencesId id) => new(id, new DealThresholdsSet(new(
        BelowTypicalPercent, MaxScanAgeHours, ShowStale, MinimumHistorySamples, MinimumConfidence, MinimumProfitCopper,
        [.. DealKinds.Computed.Where(kind => Kinds.Contains(kind))])));
}

public class SetDealThresholdsValidator : CommandValidator<SetDealThresholds>
{
    public SetDealThresholdsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.BelowTypicalPercent).InclusiveBetween(1, 99);
        RuleFor(command => command.MaxScanAgeHours).InclusiveBetween(1, 168);
        RuleFor(command => command.MinimumHistorySamples).InclusiveBetween(RobustStatistics.MinimumSamplesForReference, 500);
        RuleFor(command => command.MinimumConfidence).Must(value => value is ConfidenceClasses.Low or ConfidenceClasses.Medium or ConfidenceClasses.High);
        RuleFor(command => command.MinimumProfitCopper).InclusiveBetween(0L, 100_000_000_000L);
        RuleFor(command => command.Kinds).NotNull().Must(kinds => kinds is not null && kinds.All(kind => DealKinds.Computed.Contains(kind)))
            .WithMessage("Choose deal kinds the finder computes.");
    }
}

[EventType("deal-thresholds-set")]
public record DealThresholdsSet(DealThresholds Thresholds);
