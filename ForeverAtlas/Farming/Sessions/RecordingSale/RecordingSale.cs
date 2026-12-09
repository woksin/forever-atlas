using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.Sessions.RecordingSale;

[Command]
public record RecordFarmLootSale(FarmSessionId SessionId, ItemKey? ItemId, FarmLootQuantity Quantity, Copper NetProceeds, FarmSaleChannel Channel)
{
    public Result<FarmLootSold, ValidationResult> Handle(FarmSession? session)
    {
        if (session is null)
        {
            return ValidationResult.Error("The farm session does not exist.", [nameof(SessionId)]);
        }

        var itemId = ItemId?.Value ?? 0;
        var line = session.Loot.FirstOrDefault(loot => loot.ItemId == itemId);
        if (line is null)
        {
            return ValidationResult.Error("That item is not part of this session's loot.", [nameof(ItemId)]);
        }

        return Quantity.Value > line.Quantity - line.SoldQuantity
            ? ValidationResult.Error("The session does not hold that many unsold units.", [nameof(Quantity)])
            : new FarmLootSold(itemId, Quantity.Value, NetProceeds, Channel);
    }
}

public class RecordFarmLootSaleValidator : CommandValidator<RecordFarmLootSale>
{
    public RecordFarmLootSaleValidator()
    {
        RuleFor(command => command.Quantity == null ? 0 : command.Quantity.Value)
            .InclusiveBetween(1, SessionLimits.MaxQuantityPerEntry)
            .OverridePropertyName(nameof(RecordFarmLootSale.Quantity));
        RuleFor(command => command.Channel).IsInEnum();
        RuleFor<Copper>(command => command.NetProceeds).NotNull()
            .Must(amount => amount is { Value: >= 0 and <= SessionLimits.MaxCopperPerEntry })
            .WithMessage("Enter the proceeds after fees.");
    }
}

/// <summary>
/// Session loot was actually sold. Proceeds are net of fees and are realized cash.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("farm-loot-sold")]
public record FarmLootSold(int ItemId, int Quantity, Copper NetProceeds, FarmSaleChannel Channel);
