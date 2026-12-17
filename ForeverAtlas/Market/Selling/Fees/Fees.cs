using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Selling.Fees;

[Command]
public record SetSellMarketFees(WorkspaceId WorkspaceId, MarketKey Market, AuctionBasisPoints? CutBasisPoints, Copper? DepositCopper, FeeEvidenceSource Source)
{
    public Result<SellPreferencesId, ValidationResult> Provide(WorkspaceContents? workspace) => SellPreferencesId.Active(WorkspaceId, workspace);

    public EventForEventSourceId Handle(SellPreferencesId id) => new(id, new SellMarketFeesChanged(Market.Value, CutBasisPoints?.Value, DepositCopper?.Value, Source.Value.Trim()));
}

public class SetSellMarketFeesValidator : CommandValidator<SetSellMarketFees>
{
    public SetSellMarketFeesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Market == null ? null : command.Market.Value)
            .NotEmpty().MaximumLength(120)
            .OverridePropertyName(nameof(SetSellMarketFees.Market));
        RuleFor(command => command.CutBasisPoints == null ? (int?)null : command.CutBasisPoints.Value).InclusiveBetween(0, 10_000)
            .OverridePropertyName(nameof(SetSellMarketFees.CutBasisPoints));
        RuleFor(command => command.DepositCopper == null ? (long?)null : command.DepositCopper.Value)
            .InclusiveBetween(0L, 100_000_000_000L)
            .OverridePropertyName(nameof(SetSellMarketFees.DepositCopper));
        RuleFor(command => command.Source == null ? null : command.Source.Value).NotNull().MaximumLength(120)
            .OverridePropertyName(nameof(SetSellMarketFees.Source));
        RuleFor(command => command.Source == null ? null : command.Source.Value).NotEmpty().When(command => command.CutBasisPoints != null)
            .OverridePropertyName(nameof(SetSellMarketFees.Source));
        RuleFor<Copper?>(command => command.DepositCopper).Null().When(command => command.CutBasisPoints == null);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("sell-market-fees-changed")]
public record SellMarketFeesChanged(string Market, int? CutBasisPoints, long? DepositCopper, string Source);
