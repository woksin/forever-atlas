using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Selling.Assumptions;

/// <summary>A workspace scenario, not evidence of fees charged by the game.</summary>
public record AuctionFeeAssumptions(int CutBasisPoints, string DepositModel, int DepositBasisPoints, long FlatDepositCopper)
{
    internal const string VendorValue = "vendor-value";
    internal const string Flat = "flat";
    internal const string None = "none";
    internal const int BasisPointScale = 10_000;
    internal const long MaximumFlatDeposit = 100_000_000_000L;

    // Classic-era faction AH scenario. Neither the deposit rate nor a listing duration is verified on Forever.
    internal static readonly AuctionFeeAssumptions Default = new(500, VendorValue, 1_500, 0);

    internal long? DepositFor(long units, long? vendorUnitCopper) => DepositModel switch
    {
        None => 0,
        Flat => FlatDepositCopper,
        VendorValue when DepositBasisPoints == 0 => 0,
        VendorValue when vendorUnitCopper is >= 0 and <= VendorFloorQuote.MaxSafeCopper && units is > 0 and <= int.MaxValue => VendorDeposit(units, vendorUnitCopper.Value),
        _ => null
    };

    long? VendorDeposit(long units, long unitCopper)
    {
        var amount = (Int128)units * unitCopper * DepositBasisPoints / BasisPointScale;
        return amount <= VendorFloorQuote.MaxSafeCopper ? (long)amount : null;
    }

    internal static long AfterCut(long gross, int cutBasisPoints) =>
        (long)((Int128)gross * (BasisPointScale - cutBasisPoints) / BasisPointScale);
}

[Command]
public record SetAuctionFeeAssumptions(WorkspaceId WorkspaceId, AuctionBasisPoints CutBasisPoints, AuctionDepositModel DepositModel, AuctionBasisPoints DepositBasisPoints, Copper FlatDepositCopper)
{
    public Result<SellPreferencesId, ValidationResult> Provide(WorkspaceContents? workspace) => SellPreferencesId.Active(WorkspaceId, workspace);

    public EventForEventSourceId Handle(SellPreferencesId id) => new(id,
        new AuctionFeeAssumptionsSet(new(CutBasisPoints?.Value ?? 0, DepositModel.Value, DepositBasisPoints?.Value ?? 0, FlatDepositCopper?.Value ?? 0L)));
}

public class SetAuctionFeeAssumptionsValidator : CommandValidator<SetAuctionFeeAssumptions>
{
    public SetAuctionFeeAssumptionsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CutBasisPoints == null ? 0 : command.CutBasisPoints.Value)
            .InclusiveBetween(0, AuctionFeeAssumptions.BasisPointScale)
            .OverridePropertyName(nameof(SetAuctionFeeAssumptions.CutBasisPoints));
        RuleFor<AuctionDepositModel>(command => command.DepositModel).Must(model => model?.Value is AuctionFeeAssumptions.VendorValue or AuctionFeeAssumptions.Flat or AuctionFeeAssumptions.None);
        RuleFor(command => command.DepositBasisPoints == null ? 0 : command.DepositBasisPoints.Value)
            .InclusiveBetween(0, AuctionFeeAssumptions.BasisPointScale)
            .OverridePropertyName(nameof(SetAuctionFeeAssumptions.DepositBasisPoints));
        RuleFor(command => command.FlatDepositCopper == null ? 0L : command.FlatDepositCopper.Value)
            .InclusiveBetween(0L, AuctionFeeAssumptions.MaximumFlatDeposit)
            .OverridePropertyName(nameof(SetAuctionFeeAssumptions.FlatDepositCopper));
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("auction-fee-assumptions-set")]
public record AuctionFeeAssumptionsSet(AuctionFeeAssumptions Assumptions);

/// <summary>Undo removed the workspace's first custom assumptions, leaving the defaults in effect.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("auction-fee-assumptions-cleared")]
public record AuctionFeeAssumptionsCleared;
