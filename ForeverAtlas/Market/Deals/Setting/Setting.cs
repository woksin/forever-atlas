using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Prices;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Deals.Setting;

[Command]
public record SetDealThresholds(
    WorkspaceId WorkspaceId, BelowTypicalPercent BelowTypicalPercent, PriceEvidenceAgeHours MaxScanAgeHours, bool ShowStale, MinimumHistorySamples MinimumHistorySamples,
    PriceConfidenceClass MinimumConfidence, Copper MinimumProfitCopper, DealKind[] Kinds)
{
    public Result<DealPreferencesId, ValidationResult> Provide(WorkspaceContents? workspace) => DealPreferencesId.Active(WorkspaceId, workspace);

    public EventForEventSourceId Handle(DealPreferencesId id) => new(id, new DealThresholdsSet(new(
        BelowTypicalPercent.Value, MaxScanAgeHours.Value, ShowStale, MinimumHistorySamples.Value, MinimumConfidence.Value, MinimumProfitCopper?.Value ?? 0L,
        [.. DealKinds.Computed.Where(kind => Kinds.Any(selected => selected?.Value == kind))])));
}

public class SetDealThresholdsValidator : CommandValidator<SetDealThresholds>
{
    public SetDealThresholdsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.BelowTypicalPercent == null ? 0 : command.BelowTypicalPercent.Value).InclusiveBetween(1, 99)
            .OverridePropertyName(nameof(SetDealThresholds.BelowTypicalPercent));
        RuleFor(command => command.MaxScanAgeHours == null ? 0 : command.MaxScanAgeHours.Value).InclusiveBetween(1, 168)
            .OverridePropertyName(nameof(SetDealThresholds.MaxScanAgeHours));
        RuleFor(command => command.MinimumHistorySamples == null ? 0 : command.MinimumHistorySamples.Value)
            .InclusiveBetween(RobustStatistics.MinimumSamplesForReference, 500)
            .OverridePropertyName(nameof(SetDealThresholds.MinimumHistorySamples));
        RuleFor<PriceConfidenceClass>(command => command.MinimumConfidence).Must(value => value?.Value is ConfidenceClasses.Low or ConfidenceClasses.Medium or ConfidenceClasses.High);
        RuleFor(command => command.MinimumProfitCopper == null ? 0L : command.MinimumProfitCopper.Value)
            .InclusiveBetween(0L, 100_000_000_000L)
            .OverridePropertyName(nameof(SetDealThresholds.MinimumProfitCopper));
        RuleFor(command => command.Kinds).NotNull().Must(kinds => kinds is not null && kinds.All(kind => kind is not null && DealKinds.Computed.Contains(kind.Value)))
            .WithMessage("Choose deal kinds the finder computes.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("deal-thresholds-set")]
public record DealThresholdsSet(DealThresholds Thresholds);
