using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Selling.Keeping;

[Command]
public record SetSellKeepItem(WorkspaceId WorkspaceId, ItemKey ItemId, bool Keep)
{
    public Result<SellPreferencesId, ValidationResult> Provide(WorkspaceContents? workspace) => SellPreferencesId.Active(WorkspaceId, workspace);

    public EventForEventSourceId Handle(SellPreferencesId id) => new(id, new SellKeepItemChanged(ItemId?.Value ?? 0, Keep));
}

public class SetSellKeepItemValidator : CommandValidator<SetSellKeepItem>
{
    public SetSellKeepItemValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ItemId == null ? 0 : command.ItemId.Value)
            .GreaterThan(0)
            .OverridePropertyName(nameof(SetSellKeepItem.ItemId));
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("sell-keep-item-changed")]
public record SellKeepItemChanged(int ItemId, bool Keep);
