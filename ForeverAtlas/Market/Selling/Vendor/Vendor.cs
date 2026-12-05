using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Selling.Vendor;

[Command]
public record SetObservedVendorPrice(WorkspaceId WorkspaceId, string Market, int ItemId, long? UnitCopper, string Source)
{
    public Result<SellPreferencesId, ValidationResult> Provide(WorkspaceContents? workspace) => SellPreferencesId.Active(WorkspaceId, workspace);

    public EventForEventSourceId Handle(SellPreferencesId id) => new(id, new SellVendorPriceChanged(Market, ItemId, UnitCopper, Source.Trim()));
}

public class SetObservedVendorPriceValidator : CommandValidator<SetObservedVendorPrice>
{
    public SetObservedVendorPriceValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Market).NotEmpty().MaximumLength(120);
        RuleFor(command => command.ItemId).GreaterThan(0);
        RuleFor(command => command.UnitCopper).InclusiveBetween(1L, 100_000_000_000L);
        RuleFor(command => command.Source).NotNull().MaximumLength(120);
        RuleFor(command => command.Source).NotEmpty().When(command => command.UnitCopper.HasValue);
    }
}

[EventType("sell-vendor-price-changed")]
public record SellVendorPriceChanged(string Market, int ItemId, long? UnitCopper, string Source);
