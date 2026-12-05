using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Selling.Fees;

[Command]
public record SetSellMarketFees(WorkspaceId WorkspaceId, string Market, int? CutBasisPoints, long? DepositCopper, string Source)
{
    public Result<SellPreferencesId, ValidationResult> Provide(WorkspaceContents? workspace) => SellPreferencesId.Active(WorkspaceId, workspace);

    public EventForEventSourceId Handle(SellPreferencesId id) => new(id, new SellMarketFeesChanged(Market, CutBasisPoints, DepositCopper, Source.Trim()));
}

public class SetSellMarketFeesValidator : CommandValidator<SetSellMarketFees>
{
    public SetSellMarketFeesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Market).NotEmpty().MaximumLength(120);
        RuleFor(command => command.CutBasisPoints).InclusiveBetween(0, 10_000);
        RuleFor(command => command.DepositCopper).InclusiveBetween(0L, 100_000_000_000L);
        RuleFor(command => command.Source).NotNull().MaximumLength(120);
        RuleFor(command => command.Source).NotEmpty().When(command => command.CutBasisPoints.HasValue);
        RuleFor(command => command.DepositCopper).Null().When(command => !command.CutBasisPoints.HasValue);
    }
}

[EventType("sell-market-fees-changed")]
public record SellMarketFeesChanged(string Market, int? CutBasisPoints, long? DepositCopper, string Source);
