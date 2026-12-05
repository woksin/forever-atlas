using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Selling.Keeping;

[Command]
public record SetSellKeepItem(WorkspaceId WorkspaceId, int ItemId, bool Keep)
{
    public Result<SellPreferencesId, ValidationResult> Provide(WorkspaceContents? workspace) => SellPreferencesId.Active(WorkspaceId, workspace);

    public EventForEventSourceId Handle(SellPreferencesId id) => new(id, new SellKeepItemChanged(ItemId, Keep));
}

public class SetSellKeepItemValidator : CommandValidator<SetSellKeepItem>
{
    public SetSellKeepItemValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ItemId).GreaterThan(0);
    }
}

[EventType("sell-keep-item-changed")]
public record SellKeepItemChanged(int ItemId, bool Keep);
