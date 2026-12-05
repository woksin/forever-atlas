using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Sessions.Journal;

namespace ForeverAtlas.Farming.Sessions.RecordingSale;

[Command]
public record RecordFarmLootSale(FarmSessionId SessionId, int ItemId, int Quantity, Copper NetProceeds, FarmSaleChannel Channel)
{
    public Result<FarmLootSold, ValidationResult> Handle(FarmSession? session)
    {
        if (session is null)
        {
            return ValidationResult.Error("The farm session does not exist.", [nameof(SessionId)]);
        }

        var line = session.Loot.FirstOrDefault(loot => loot.ItemId == ItemId);
        if (line is null)
        {
            return ValidationResult.Error("That item is not part of this session's loot.", [nameof(ItemId)]);
        }

        return Quantity > line.Quantity - line.SoldQuantity
            ? ValidationResult.Error("The session does not hold that many unsold units.", [nameof(Quantity)])
            : new FarmLootSold(ItemId, Quantity, NetProceeds, Channel);
    }
}

public class RecordFarmLootSaleValidator : CommandValidator<RecordFarmLootSale>
{
    public RecordFarmLootSaleValidator()
    {
        RuleFor(command => command.Quantity).InclusiveBetween(1, SessionLimits.MaxQuantityPerEntry);
        RuleFor(command => command.Channel).IsInEnum();
        RuleFor<Copper>(command => command.NetProceeds).NotNull()
            .Must(amount => amount is { Value: >= 0 and <= SessionLimits.MaxCopperPerEntry })
            .WithMessage("Enter the proceeds after fees.");
    }
}

/// <summary>
/// Session loot was actually sold. Proceeds are net of fees and are realized cash.
/// </summary>
[EventType("farm-loot-sold")]
public record FarmLootSold(int ItemId, int Quantity, Copper NetProceeds, FarmSaleChannel Channel);
