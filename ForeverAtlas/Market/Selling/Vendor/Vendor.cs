using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Selling.Vendor;

[Command]
public record SetObservedVendorPrice(WorkspaceId WorkspaceId, MarketKey Market, ItemKey ItemId, Copper? UnitCopper, VendorPriceEvidenceSource Source)
{
    public Result<SellPreferencesId, ValidationResult> Provide(WorkspaceContents? workspace) => SellPreferencesId.Active(WorkspaceId, workspace);

    public EventForEventSourceId Handle(SellPreferencesId id) => new(id, new SellVendorPriceChanged(Market.Value, ItemId?.Value ?? 0, UnitCopper?.Value, Source.Value.Trim()));
}

public class SetObservedVendorPriceValidator : CommandValidator<SetObservedVendorPrice>
{
    public SetObservedVendorPriceValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Market == null ? null : command.Market.Value)
            .NotEmpty().MaximumLength(120)
            .OverridePropertyName(nameof(SetObservedVendorPrice.Market));
        RuleFor(command => command.ItemId == null ? 0 : command.ItemId.Value)
            .GreaterThan(0)
            .OverridePropertyName(nameof(SetObservedVendorPrice.ItemId));
        RuleFor(command => command.UnitCopper == null ? (long?)null : command.UnitCopper.Value)
            .InclusiveBetween(1L, 100_000_000_000L)
            .OverridePropertyName(nameof(SetObservedVendorPrice.UnitCopper));
        RuleFor(command => command.Source == null ? null : command.Source.Value).NotNull().MaximumLength(120)
            .OverridePropertyName(nameof(SetObservedVendorPrice.Source));
        RuleFor(command => command.Source == null ? null : command.Source.Value).NotEmpty().When(command => command.UnitCopper is not null)
            .OverridePropertyName(nameof(SetObservedVendorPrice.Source));
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("sell-vendor-price-changed")]
public record SellVendorPriceChanged(string Market, int ItemId, long? UnitCopper, string Source);
